# PnP Device Viewer

A Windows application for monitoring and enumerating Plug-and-Play devices in real-time. Built as a demonstration for two companion libraries, but fully functional as a standalone development and troubleshooting tool.

![PnP Device Viewer Screenshot](../../docs/images/screenshot_main.png)

## Overview

PnP Device Viewer provides insight into Windows device management, offering both real-time monitoring and enumeration capabilities. Whether debugging USB device issues, tracking device arrival/removal events, or exploring the Windows device tree, this tool provides access to the relevant device information.

## Key Features

### Device Monitoring & Enumeration
- **Real-time Watch Mode**: Monitor device arrival and removal events as they happen
- **Flexible Enumeration**: Query currently present devices or all devices ever installed on the system
- **Device Interface Class Filtering**: Focus on specific device types (USB, HID, storage, network, etc.)
- **Path Filtering**: Filter devices by instance path for precise targeting
- **Customizable Class List**: Add, remove, or edit the device interface classes to enumerate or monitor

### Rich Device Information
- **Comprehensive Details**: View many device properties including:
  - Device Path (symbolic link), Instance ID
  - Description, Friendly Name, Manufacturer
  - Device Interface Class
  - COM/LPT port label (i.e. "COM1")
  - USB-specific data (VID, PID, Location)
  - Parent and Bus Address information
- **Device Tree View**: Visualize the hierarchical parent-child relationships between devices
- **USB Descriptor Viewer**: Read USB device descriptors
  - Device, Configuration, Interface, and Endpoint descriptors
  - String descriptors with language ID support
  - Raw descriptor data for class-specific descriptors

### Data Export & Management
- **Export Capabilities**: Save device lists to CSV or text format
- **Column Customization**: Show/hide columns to focus on relevant data
- **Auto-clear Option**: Automatically clear results before new enumerations
- **Diagnostic Log**: Track errors and diagnostic messages (optional)

### User Experience
- **Persistent Settings**: All settings persist between sessions
- **Window Position Memory**: Remembers window size and position
- **Configurable UI**: Enable/disable tree view and diagnostic log as needed
- **No Installation Required**: Fully portable application, single exe file

## Demonstrated Libraries

This application showcases two custom .NET libraries:

1. **Anp.PnpDeviceDiscovery** - Plug-and-Play device enumeration and monitoring [library](../PnpDeviceDiscovery)

2. **Anp.UsbDeviceDescriptors** - USB device descriptor reading [library](../UsbDeviceDescriptors)

While built as a demo, the application is feature-complete and can be used for everyday development and troubleshooting tasks.

## System Requirements

- **Operating System**: Windows 8 or later
- **.NET Framework**: 4.8 or later (comes with Windows)
- **Privileges**: Standard user (admin rights not required)

## Getting Started

### Basic Usage

1. **Launch the application** - no installation required
2. **Select Device Classes** - Check the device classes to monitor (or select "All")
3. **Operate**:
   - **Watch**: Enable the watcher for real-time monitoring
   - **Enumerate**: Click "Enumerate" to query devices matching filters

### Filtering Devices

- **Device Presence**: Choose "Present" for currently connected devices or "All" for everything ever installed
- **Path Filter**: Enter text to match against device instance paths (e.g., "USB\VID_046D" for Logitech USB devices)

### Viewing Device Details

- **Double-click** any device in the list to view full properties
- Switch to the **Tree tab** to see device hierarchy
- For USB devices, use **Device → Show USB Descriptors** for detailed USB information

### Exporting Data

- **File → Save As...** to export the current device list
- Choose between CSV (for spreadsheets) or TXT (human-readable) format

## Settings & Configuration

All settings automatically persist between sessions, including:
- Window size and position
- Selected device interface classes and their enabled states
- Watch/enumerate preferences
- Column visibility
- Tree and log panel states

Use **File → Open Settings Files Location** to access the settings directory.

## Advanced Features

### Custom Device Interface Classes

1. **Edit → DI Classes → Edit List** to open the editor
2. Add GUID(s) for device classes not present in the default list or remove unused ones (Add New button creates a placeholder in the list, edit it there)
3. Changes take effect immediately

### Getting All Available Classes

**Tools → Get All DI Classes** enumerates every device interface class GUID present on the system - useful for discovering new device types.

### Diagnostic Logging

Enable the diagnostic log (**Options → Enable Log**) to troubleshoot issues with device enumeration or monitoring. Log should be empty in normal operation.

## USB Descriptor Viewer

For USB devices, the descriptor viewer provides low-level details:

### Features
- Hierarchical view of all descriptors
- Configuration and interface details
- Endpoint information
- String descriptor retrieval
- Language ID enumeration
- Export descriptor data to text file

## Tips & Tricks

- **Device Interface Class discovery**: for removable devices with unknown Device Interface Class, enable "All" classes and plug/unplug the device ("All" classes is a Windows API option that removes all class filtering from the monitor. Monitor may become noisy, use for discovery only). Read **Interface Class GUID** in device properties.
- **Quick Filter**: Use the path filter with vendor/product IDs for USB devices (e.g., "VID_046D&PID_C52B")
- **Tree Navigation**: The tree view syncs with the list - select items in either view
- **Column Reordering**: Drag column headers in the data grid to customize layout

## Known Limitations

- **Supported OS**: Windows 8 or later, Unified Device Property Model API limitation
- **PnP Device Properties**: some may not be available (reported empty) - best effort is used for reading
- **Tree View**: Limited to parent-child relationships reported by Windows and applied filtering (some devices may not appear in the tree if parent info is unavailable, some parent nodes lack detailed info)
- **USB Descriptors**: Devices in low-power states may not report all descriptors

## Building from Source

### Prerequisites
- Visual Studio 2022 or later
- .NET Framework 4.8 SDK
- C# 7.3 language support

### Dependencies
- **MvvmHelpers** - MVVM base classes and commands
- **Microsoft.Xaml.Behaviors.Wpf** - WPF behaviors support
- **RestoreWindowPlace** - Window position persistence
- **Denxorz.ObservableCollectionWithAddRange** - Extended observable collections
- **Costura-Fody** - single executable packer

### Build Steps
1. Clone the repository
2. Restore NuGet packages
3. Build solution in Release configuration
4. Output: `bin\Release\PnpDeviceViewer.exe` (standalone executable)

## Architecture Highlights

### MVVM Pattern
- Clean separation between UI (Views), business logic (ViewModels), and services

### Dependency Injection
- Manual composition root in `App.xaml.cs` with interface-based services

### Proper Disposal
- Comprehensive cleanup of native handles, event subscriptions, and settings persistence

## License

MIT
