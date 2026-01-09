using System;


namespace Anp.PnpDeviceDiscovery.Parsing
{
    /// <summary>
    /// String helper extensions that safely extract substrings without throwing.
    /// </summary>
    internal static class StringExtensions
    {
        /// <summary>
        /// Returns the substring of <paramref name="source"/> that starts immediately after
        /// the chosen occurrence of <paramref name="startKey"/> and spans <paramref name="count"/> characters.
        /// Set <paramref name="startFromEnd"/> to true to select the LAST occurrence of startKey (via LastIndexOf).
        /// Returns null if inputs are invalid, the key isn't found, or the range exceeds the string bounds.
        /// </summary>
        internal static string SubstringOrNull(
            this string source,
            string startKey,
            int count,
            bool startFromEnd = false,
            StringComparison comparison = StringComparison.OrdinalIgnoreCase)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(startKey) || count < 0)
                return null;

            int keyIndex = startFromEnd
                ? source.LastIndexOf(startKey, comparison)
                : source.IndexOf(startKey, comparison);

            if (keyIndex < 0)
                return null;

            int start = keyIndex + startKey.Length;
            if (start < 0 || start > source.Length)
                return null;
            if (start + count > source.Length)
                return null;

            return source.Substring(start, count);
        }

        /// <summary>
        /// Returns the substring of <paramref name="source"/> that starts immediately after the chosen 
        /// occurrence of <paramref name="startKey"/> and the next occurrence of <paramref name="endKey"/>.
        /// Set <paramref name="startFromEnd"/> to true to select the LAST occurrence of startKey (via LastIndexOf).
        /// Returns null if source/startKey/endKey is null or empty, or if either key isn't found.
        /// </summary>
        internal static string SubstringOrNull(
            this string source,
            string startKey,
            string endKey,
            bool startFromEnd = false,
            StringComparison comparison = StringComparison.OrdinalIgnoreCase)
        {
            if (string.IsNullOrEmpty(source) || string.IsNullOrEmpty(startKey) || string.IsNullOrEmpty(endKey))
                return null;

            int startKeyIndex = startFromEnd
                ? source.LastIndexOf(startKey, comparison)
                : source.IndexOf(startKey, comparison);

            if (startKeyIndex < 0)
                return null;

            int start = startKeyIndex + startKey.Length;
            if (start < 0 || start > source.Length)
                return null;

            int endIndex = source.IndexOf(endKey, start, comparison);
            if (endIndex < 0 || endIndex < start)
                return null;

            return source.Substring(start, endIndex - start);
        }
    }
}
