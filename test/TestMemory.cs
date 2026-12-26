using System;
using System.Collections.Generic;
using System.Linq;
using System.Text;
using System.Threading.Tasks;
using System.Runtime.CompilerServices;
using DataProcessor.source.API.NonGenericsSeries;
using DataProcessor.source.Core.ValueStorage;
namespace test
{
    // GC.GetTotalMemory measures the whole process, so these tests must not run alongside other test classes.
    [CollectionDefinition(nameof(TestMemory), DisableParallelization = true)]
    public class MemoryTestCollection { }

    [Collection(nameof(TestMemory))]
    public class TestMemory
    {
        [Fact]
        public void Series_ShouldNot_Leak_Memory()
        {
            long before = GC.GetTotalMemory(true);

            void CreateAndDispose()
            {
                var data = Enumerable.Range(0, 100_000).Select(x => (long?)x).ToArray();

                using var storage = new Int64ValuesStorage(data); // <= quan trọng

                // Nếu bạn không dùng `using`, thì cần gọi `.Dispose()` bằng tay
            }

            CreateAndDispose();

            GC.Collect();
            GC.WaitForPendingFinalizers();
            GC.Collect(); // vòng 2 để chắc

            long after = GC.GetTotalMemory(true);

            Assert.True(after - before < 2* 1024*1024);
        }

        public static TheoryData<string> PinnedStorageKinds => new() { "int", "long", "double", "decimal", "char", "datetime" };

        // Builds a storage over a caller-owned array (copy: false) and returns only a weak reference to that array,
        // so the array can be collected only if the storage releases its pinned handle.
        [MethodImpl(MethodImplOptions.NoInlining)]
        private static WeakReference CreateUndisposedStorage(string kind)
        {
            Array buffer;
            AbstractValueStorage storage;
            switch (kind)
            {
                case "int": { var a = new int[1024]; buffer = a; storage = new Int32ValuesStorage(a, copy: false); break; }
                case "long": { var a = new long[1024]; buffer = a; storage = new Int64ValuesStorage(a, copy: false); break; }
                case "double": { var a = new double[1024]; buffer = a; storage = new DoubleValueStorage(a, copy: false); break; }
                case "decimal": { var a = new decimal[1024]; buffer = a; storage = new DecimalStorage(a, copy: false); break; }
                case "char": { var a = new char[1024]; buffer = a; storage = new CharStorage(a, copy: false); break; }
                case "datetime": { var a = new long[1024]; buffer = a; storage = new DateTimeStorage(a, Enumerable.Repeat(DateTimeKind.Utc, a.Length).ToList(), copy: false); break; }
                default: throw new ArgumentOutOfRangeException(nameof(kind));
            }
            Assert.NotEqual(nint.Zero, storage.GetNativeBufferPointer());
            return new WeakReference(buffer);
        }

        [Theory]
        [MemberData(nameof(PinnedStorageKinds))]
        public void PinnedBuffer_IsReleased_WhenStorageIsCollectedWithoutDispose(string kind)
        {
            var bufferRef = CreateUndisposedStorage(kind);

            // First collection finalizes the PinnedBuffer (freeing the handle), second one collects the array.
            for (int i = 0; i < 3 && bufferRef.IsAlive; i++)
            {
                GC.Collect();
                GC.WaitForPendingFinalizers();
            }

            Assert.False(bufferRef.IsAlive);
        }

        [Fact]
        public void Dispose_IsIdempotent_AndInvalidatesNativePointer()
        {
            var storage = new DoubleValueStorage(new double[] { 1, 2, 3 });

            storage.Dispose();
            storage.Dispose();

            Assert.Throws<ObjectDisposedException>(() => storage.GetNativeBufferPointer());
        }

    }
}
