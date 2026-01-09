# PnP Device Toolkit

A toolkit for Windows Plug-and-Play device discovery, monitoring, and USB descriptor inspection.

## Projects

### 📚 Libraries

#### PnpDeviceDiscovery
.NET [library](src/PnpDeviceDiscovery) for enumerating and monitoring Windows Plug-and-Play devices using the CfgMgr32 API.

#### UsbDeviceDescriptors
.NET [library](src/UsbDeviceDescriptors) for reading USB device descriptors directly via DeviceIoControl.

### 🖥️ Application

#### PnpDeviceViewer
Full-featured WPF [application](src/PnpDeviceViewer) demonstrating the libraries' capabilities.

![Screenshot](docs/images/screenshot_main.png)

## Requirements

- Windows 8 or later
- .NET Framework 4.8+
- Visual Studio 2022+ (for building)

## Project Structure
```
src/
├── PnpDeviceDiscovery/      # Core P/Invoke library
├── UsbDeviceDescriptors/    # USB descriptor library  
└── PnpDeviceViewer/         # Demo WPF application
```

## License

MIT — see `LICENSE`.