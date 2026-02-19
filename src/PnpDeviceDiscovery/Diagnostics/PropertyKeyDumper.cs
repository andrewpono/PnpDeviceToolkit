using System.Collections.Generic;
using System.Diagnostics;
using static Anp.PnpDeviceDiscovery.Interop.NativeMethods;


namespace Anp.PnpDeviceDiscovery.Diagnostics
{
    internal static class PropertyKeyDumper
    {
        [Conditional("DEBUG")]
        internal static void PrintInterfacePropertyKeys(string interfacePath)
        {
            Debug.WriteLine($"Interface Property Keys for {interfacePath}:");
            PrintKeys(CmPropertyKeysReader.EnumerateInterfacePropertyKeys(interfacePath));
        }

        [Conditional("DEBUG")]
        internal static void PrintDevNodePropertyKeys(uint devInst)
        {
            Debug.WriteLine($"DevNode Property Keys for {devInst}:");
            PrintKeys(CmPropertyKeysReader.EnumerateDevNodePropertyKeys(devInst));
        }

        private static void PrintKeys(IReadOnlyList<DEVPROPKEY> keys)
        {
            for (int i = 0; i < keys.Count; i++)
            {
                Debug.WriteLine($"  Property {i}: {keys[i]}");
            }
        }
    }
}
