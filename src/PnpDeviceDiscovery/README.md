
# PnpDeviceDiscovery

Windows Plug‑and‑Play (PnP) **device discovery and monitoring** library built on the modern **Configuration Manager (CfgMgr32)** API. Enumerates device interfaces and raises **arrival/removal** events without the use of SetupDi API, WMI, registry traversal, or hidden windows.

> **OS support:** Windows **8+**.

---

## Features

- **Self‑contained and lightweight**; no external dependencies.  
- **.NET Framework 4.8, .NET Standard 2.0, .NET 8.0**, C# 7.3.  
- **CfgMgr32 path only** (Unified Device Property Model): no SetupDi, WMI, registry crawling, or hidden windows.  
- **Enumeration** via `PnpDeviceEnumerator` and **watching** via `PnpDeviceWatcher` (events fire on a thread‑pool thread).  
- **Device info**: Device path (symbolic link), display/friendly name, description, manufacturer, `VID`/`PID` (when parseable), `COM`/`LPT` port label (when applicable), presence, power state, parent info, and more.

> This library focuses on device discovery only. For device communication, use the **device path** (symbolic link) with:
>- Windows API: `CreateFile` or `CreateFile2`
>- .NET: `FileStream`, `SerialPort` etc.
>- Third-party libraries: Pass as device identifier

> The COM port name, paired with other **Device info**, permits communication with USB CDC (USB Serial) devices via the .NET `SerialPort` class without the need for a COM port selection dialog.

---
  
## Install [NuGet](https://www.nuget.org/packages/Anp.PnpDeviceDiscovery)

---

## Quick start

### Enumerate devices (known interface class GUID)

```csharp
using System;
using Anp.PnpDeviceDiscovery;

class Program
{
    static void Main()
    {
        // USB devices
        var interfaceClass = new Guid("{A5DCBF10-6530-11D2-901F-00C04FB951ED}");
        foreach (var d in PnpDeviceEnumerator.EnumerateDevices(
                     interfaceClass, DevicePresenceFilter.Present, devicePathFilter: "VID_1234"))
        {
            Console.WriteLine(d.DisplayName ?? d.Description);
            Console.WriteLine($"  Path: {d.DevicePath}");
            Console.WriteLine($"  VID: {d.VendorId?.ToString("X4")}  PID: {d.ProductId?.ToString("X4")}");
            Console.WriteLine($"  Port: {d.PortName}");
            Console.WriteLine($"  Present: {d.IsPresent}  Power: {d.PowerState}");
            Console.WriteLine();
        }
    }
}
```

### Discover the interface class GUID (when unknown)

**Option A — [Microsoft Learn](https://learn.microsoft.com/en-us/windows-hardware/drivers/install/guid-devinterface-hid)**

**Option B — watch all classes temporarily:**

```csharp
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
```

**Option C — enumerate all, then filter:**

```csharp
foreach (var d in PnpDeviceEnumerator.EnumerateDevices()) // default → all classes
{
    if (!string.IsNullOrEmpty(d.DevicePath) &&
        d.DevicePath.IndexOf("VID_1234", StringComparison.OrdinalIgnoreCase) >= 0)
    {
        Console.WriteLine($"Found class GUID: {d.InterfaceClassGuid}");
        break;
    }
}
```

### Watch a targeted class for arrival/removal

```csharp
using System;
using Anp.PnpDeviceDiscovery;

class Program
{
    static void Main()
    {
        // USB devices
        var interfaceClass = new Guid("{A5DCBF10-6530-11D2-901F-00C04FB951ED}");
        using (var watcher = new PnpDeviceWatcher())
        {
            watcher.DevicePathFilter = "VID_1234"; // optional

            watcher.DeviceArrived += (s, info) =>
            {
                Console.WriteLine($"ARRIVED: {info.DisplayName ?? info.Description}");
                Console.WriteLine($"  Path: {info.DevicePath}");
                Console.WriteLine($"  Port: {info.PortName}  Present: {info.IsPresent}");
            };

            watcher.DeviceRemoved += (s, info) =>
                Console.WriteLine($"REMOVED: {info.DisplayName ?? info.Description}");

            watcher.StartWatching(interfaceClass);
            Console.WriteLine("Watching targeted class. Press <Enter> to exit.");
            Console.ReadLine();
        }
    }
}
```

Notes:
- Events fire on a **thread‑pool** thread; UI frameworks should marshal accordingly.
- `DevicePathFilter` optionally reduces noise by applying a case‑insensitive substring filter.
- **Lifetime:** The watcher keeps itself alive automatically while a native registration is active.
  Callers still should `Dispose()` the instance when done to release system resources promptly.

---

## Thread safety

- **PnpDeviceEnumerator**: All methods are thread-safe for concurrent enumeration
- **PnpDeviceWatcher**: Thread-safe for concurrent `StartWatching`/`StopWatching` calls
- **PnpDeviceInfo**: Immutable after creation, safe to share across threads
- **Event Handlers**: Called on thread pool threads - marshal to UI thread if needed

## Object model

```csharp
public static class PnpDeviceEnumerator
{
    // Enumerate by interface class; optional presence and substring filters.
    public static IEnumerable<PnpDeviceInfo> PnpDeviceEnumerator.EnumerateDevices(
        Guid interfaceClassGuid = default,
        DevicePresenceFilter presenceFilter = DevicePresenceFilter.Present,
        string devicePathFilter = default); // may throw Win32Exception
	
    // Enumerate all interface class GUIDs registered on the system.
    public static IEnumerable<Guid> EnumerateInterfaceClasses();
}
```

```csharp
public sealed class PnpDeviceWatcher : IDisposable
{
    public string DevicePathFilter { get; set; }
    public event EventHandler<PnpDeviceInfo> DeviceArrived;
    public event EventHandler<PnpDeviceInfo> DeviceRemoved;

    public void StartWatching(Guid interfaceClassGuid = default); // Guid.Empty → all
    public void StopWatching(Guid interfaceClassGuid = default);  // Guid.Empty → stop all
}
```

`PnpDeviceInfo` (selected properties): `DisplayName`, `FriendlyName`, `Description`, `Manufacturer`, `VendorId`, `ProductId`, `PortName`, `SetupClassName`, `EnumeratorName`, `ServiceName`, `Location`, `BusAddress`, `DevicePath`, `InstanceId`, `InterfaceClassGuid`, `PowerState`, `ParentInstanceId`, `ParentDisplayName`.

---

## Diagnostics

Subscribe to `PnpDiag.Error` to receive error notifications; errors also emit to the Debug stream in `DEBUG` builds.

```csharp
Anp.PnpDeviceDiscovery.Diagnostics.PnpDiag.Error += (s, e) =>
    System.Diagnostics.Debug.WriteLine($"[{e.Timestamp}] {e.Source}: {e.Message}");
```

---

## Build & support

- Targets: **.NET Framework 4.8, .NET Standard 2.0, .NET 8.0**  
- Language: **C# 7.3**  
- Interop: **CfgMgr32** P/Invoke (Unified Device Property Model)

---

## License

MIT — see `LICENSE`.
