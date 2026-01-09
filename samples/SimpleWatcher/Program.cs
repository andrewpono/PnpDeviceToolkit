using System;
using Anp.PnpDeviceDiscovery;

class Program
{
    static void Main()
    {
        using (var watcher = new PnpDeviceWatcher())
        {
            watcher.DevicePathFilter = "VID_1234"; // optional substring filter

            watcher.DeviceArrived += (s, info) =>
            {
                Console.WriteLine($"ARRIVED: {info.DevicePath}");
                Console.WriteLine($"Class GUID: {info.InterfaceClassGuid}");
            };

            watcher.DeviceRemoved += (s, info) =>
                Console.WriteLine($"REMOVED: {info.DevicePath}");

            watcher.StartWatching(Guid.Empty); // Guid.Empty → all classes
            Console.WriteLine("Watching all classes. Press <Enter> to stop.");
            Console.ReadLine();
        }
    }
}