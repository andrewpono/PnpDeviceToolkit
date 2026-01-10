using System;
using System.Linq;
using Anp.UsbDeviceDescriptors;

class Program
{
    static void Main()
    {
        // Inputs:
        string parentNodeId = @"USB\ROOT_HUB30\4&17AA0D8F&0"; // example (PnP Device Instance ID of a USB hub)
        uint portIndex = 3; // 1-based port number on that hub

        // Read full tree (device + configurations + strings, default langId = 0x0409 English)
        UsbDescriptorSet set = UsbDescriptorReader.GetDescriptorSet(
            parentNodeId, portIndex, ReadOptions.All /*, langId: 0x0409*/);

        Console.WriteLine(set);

        Console.WriteLine($"VID:PID = 0x{set.DeviceDescriptor.IdVendor:X4}:0x{set.DeviceDescriptor.IdProduct:X4}");
        Console.WriteLine($"Product: {set.DeviceDescriptor.ProductName}");

        foreach (var ep in set.EndpointDescriptors)
        {
            Console.WriteLine($"EP 0x{ep.EndpointAddress:X2} ({ep.TransferType}), wMaxPacketSize={ep.MaxPacketSize}");
        }
    }
}