using System.Runtime.InteropServices;

namespace DataProcessor.source.Core.ValueStorage
{
    /// <summary>
    /// Owns a pinned <see cref="GCHandle"/> for a storage buffer and guarantees it is released,
    /// either explicitly through <see cref="Dispose"/> or by the finalizer once the owner becomes unreachable.
    /// </summary>
    /// <remarks>
    /// The handle lives in a dedicated object rather than on the storage itself so that only pinned storages
    /// pay the finalization cost. The pinned handle roots the buffer, not this object, so the finalizer runs
    /// as soon as the owning storage is collected.
    /// The handle field must not be <c>readonly</c>: <see cref="GCHandle.Free"/> mutates the struct, and
    /// calling it on a readonly field only frees a defensive copy, leaving <see cref="GCHandle.IsAllocated"/> true.
    /// </remarks>
    internal sealed class PinnedBuffer : IDisposable
    {
        private GCHandle _handle;

        /// <summary>
        /// Pins the specified buffer in memory.
        /// </summary>
        /// <param name="buffer">The array to pin. Its element type must be blittable.</param>
        internal PinnedBuffer(Array buffer)
        {
            ArgumentNullException.ThrowIfNull(buffer);
            _handle = GCHandle.Alloc(buffer, GCHandleType.Pinned);
        }

        /// <summary>
        /// Gets a value indicating whether the pinned handle has been released.
        /// </summary>
        internal bool IsDisposed => !_handle.IsAllocated;

        /// <summary>
        /// Gets the address of the first element of the pinned buffer.
        /// </summary>
        /// <exception cref="ObjectDisposedException">Thrown if the buffer has already been released.</exception>
        internal nint Address
        {
            get
            {
                ObjectDisposedException.ThrowIf(IsDisposed, this);
                return _handle.AddrOfPinnedObject();
            }
        }

        /// <summary>
        /// Releases the pinned handle so the buffer can be moved or collected by the GC.
        /// </summary>
        public void Dispose()
        {
            Release();
            GC.SuppressFinalize(this);
        }

        ~PinnedBuffer() => Release();

        private void Release()
        {
            if (_handle.IsAllocated)
                _handle.Free();
        }
    }
}
