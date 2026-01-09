using System;
using Anp.PnpDeviceDiscovery;

namespace BasicEnumeration
{
    class Program
    {
        static void Main()
        {
            // USB Device Interface GUID
            var usbGuid = new Guid(0xa5dcbf10, 0x6530, 0x11d2, 
                0x90, 0x1f, 0x00, 0xc0, 0x4f, 0xb9, 0x51, 0xed);

            Console.WriteLine("Enumerating USB devices...\n");

            var devices = PnpDeviceEnumerator.EnumerateDevices(
                usbGuid, 
                DevicePresenceFilter.Present);

            foreach (var device in devices)
            {
                Console.WriteLine($"Description: {device.Description}");
                Console.WriteLine($"Instance ID: {device.InstanceId}");
                Console.WriteLine($"Manufacturer: {device.Manufacturer}");
                Console.WriteLine();
            }

            Console.WriteLine("Press any key to exit...");
            Console.ReadKey();
        }
    }
}