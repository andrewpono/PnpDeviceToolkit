using System.Collections.Generic;


namespace Anp.UsbDeviceDescriptors.Descriptors
{
    /// <summary>
    /// Provides name/value pairs for pretty-printing without string round-trips.
    /// </summary>
    internal interface INameValueProvider
    {
        IEnumerable<KeyValuePair<string, string>> GetNameValuePairs();
    }
}
