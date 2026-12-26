namespace DataProcessor.source.EngineWrapper.QueryEngine
{
    internal class TypeCompatibility
    {
        public static bool IsCompatible(Type expected, Type actual)
        {
            if (expected == null || actual == null)
            {
                throw new ArgumentNullException("Type used to compare must not be null");
            }

            if (expected == actual)
                return true;

            var expectedUnderlying = Nullable.GetUnderlyingType(expected);
            var actualUnderlying = Nullable.GetUnderlyingType(actual);

            // int <- int?
            if (actualUnderlying == expected)
                return true;

            // int? <- int
            if (expectedUnderlying == actual)
                return true;

            // reference covariance
            if (expected.IsAssignableFrom(actual))
                return true;

            return false;

        }
    }
}
