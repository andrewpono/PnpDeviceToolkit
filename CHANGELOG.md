# Changelog

All notable changes to this project will be documented in this file.

The format is based on [Keep a Changelog](https://keepachangelog.com/en/1.0.0/),
and this project adheres to [Semantic Versioning](https://semver.org/spec/v2.0.0.html).

## [Unreleased]

## [1.0.1] - 2026-02-20

### Changed — UsbDeviceDescriptors

- **`StringDescriptor`**: Added `HasLengthMismatch` and `DiagnosticNote` properties. A device-reported
  `bLength` that does not match the actual UTF-16 encoded byte count is now surfaced as a non-fatal
  anomaly instead of silently discarded. `GetNameValuePairs` conditionally emits `DiagnosticNote` when
  a mismatch is present.
- **`UsbDiag` / `UsbError`**: Added `UsbDiag.Error` static event and `UsbError` event-args type as a
  diagnostics channel for soft errors (unreachable string descriptors, `bLength` mismatches). Each
  subscriber is invoked in isolation so a faulting handler cannot suppress subsequent subscribers.
- **`DeviceDescriptor.BcdToString`**: All three nibble groups of a BCD version field (`major`, `minor`,
  `sub`) are now independently validated. A non-BCD `major` byte falls back to its two-hex-digit
  representation, consistent with the existing `minor`/`sub` fallback behaviour.
- **`INameValueProvider` implementations on container classes**: `UsbDescriptorSet`,
  `DeviceConfiguration`, and `DeviceInterface` now use explicit interface implementation for
  `GetNameValuePairs`, matching the pattern used by all descriptor structs and removing unintended
  public API surface.

### Fixed — UsbDeviceDescriptors

- **`UsbDiag.Error`**: Sender corrected from `typeof(UsbDiag)` to `null` (convention for static
  events); XML doc warning added about static-event memory-leak risk.
- **`SafeUnmanagedBuffer.ToArray`**: Integer overflow in bounds check fixed — `startIndex + count`
  could silently wrap to a negative value; replaced with `(long)startIndex + count` comparison.
- **`DescriptorParser.SplitDescriptorBlocks`**: Integer overflow in bounds check fixed — `i + data[i]`
  could overflow when `i` is near `int.MaxValue`; replaced with `(long)i + data[i]` comparison.
- README Quick Start example referenced `set.DeviceDescriptor.ProductName`, which does not exist;
  corrected to `set.ProductString`.

### Changed — PnpDeviceViewer

- **Dispatcher**: Device arrival, removal, and PnP diagnostic error callbacks now use `BeginInvoke`
  instead of `Invoke`, so background watcher threads are no longer blocked waiting for the UI thread.
- **DataGrid scroll behavior**: Replaced `SelectionChanged`-based scroll logic with a dedicated
  `ScrollTrigger` dependency property bound one-way to `SelectedDevice`. Scroll-into-view now fires
  only on programmatic selection changes, leaving user-initiated scrolling completely unaffected.
- **`IDispatcherService`**: Added `BeginInvoke(Action)` overload; both `Invoke` and `BeginInvoke`
  are now available to callers.
- **`DispatcherService`**: Added constructor overload that accepts an explicit `Dispatcher` instance;
  the parameterless constructor resolves `Application.Current?.Dispatcher` with a safe fallback.
- **`MainViewModel`**: `PropertyChanged` subscription stored in a field so it can be properly
  unsubscribed in `Dispose`. `_isShuttingDown` flag is now set before any other cleanup in `Dispose`.
  `_deviceTreeIndex` type narrowed to `IReadOnlyDictionary` to prevent external mutation.
- **`DiClassEditorViewModel`**: `PropertyChanged` handler stored in a field so it can be unsubscribed.
  Implements `IDisposable` to unsubscribe on close; `MainViewModel.EditDiClasses` now disposes the VM
  in a `using` block after the dialog returns.
- **`DeviceTreeBuilder`**: `out` parameter type narrowed to `IReadOnlyDictionary`.
- **`UsbDescriptorsViewModel`**: Removed redundant `Task.Run` wrapper; eliminated double enumeration
  of language ID results.
- **`SettingsService`**: Stale `App.config` sections removed; bare `catch` tightened to
  `catch (Exception ex)` with diagnostics; `OpenExeConfiguration` wrapped in try/catch.
- **`DataGridColumnVisibilityBehavior`**: `CollectionChanged` unsubscribed before `UnsubscribeFromItems`
  in `OnDetaching` to prevent re-entrant callbacks during teardown.
- **`DataGridScrollIntoViewBehavior`**: Filename trailing-space artefact resolved.
- **Device Interface Classes**: `Portable Audio Player` GUID (`f33fdc04-...`) added to the
  `CommonlyUsed` dictionary (commented out; kept for reference with explanatory note).
- **Tooltips**: Added missing tooltips to File › Save As in `MainWindow` and to File › Save As,
  Tools › Get Language IDs, and Tools › Get String at Index in `UsbDescriptorsWindow`; trailing
  periods removed from all tooltip strings across all windows for consistency with WPF conventions.

### Fixed — PnpDeviceViewer

- **`UsbDescriptorsViewModel`**: Async continuations in `LoadDescriptorsFromDeviceAsync` now guard
  against disposal — `_isShuttingDown` is checked inside both the success and error `Invoke` lambdas,
  closing the race window between `Task.Run` completion and `Dispose()`.
- **`UsbDescriptorsViewModel`**: `BusAddress` nullable accesses replaced with `.Value` at all three
  call sites, making the required-value contract explicit.
- **`MainViewModel.SetupWatcher`**: `enabledGuids.Count()` (LINQ extension on an already-materialised
  `List<Guid>`) replaced with `enabledGuids.Count` (property) to avoid redundant enumeration.
- Dead variable `presence` in `GetDevicesAsync` removed.
- Typo "trottling" corrected to "throttling" in `DataGridColumnVisibilityBehavior`.
- Empty `else` block with stale commented-out code removed from `TreeViewSelectedItemBehavior`.

### Changed — PnpDeviceDiscovery

- **`PnpDeviceWatcher`**: Class sealed; no meaningful virtual extension points exist.
- **`PnpDeviceWatcher`**: GC lifetime hazard fixed — each `SafeCmNotificationHandle` now roots the
  callback delegate (and the watcher instance) via `SetKeepAlive`. Both the watcher and its delegate
  stay alive for the duration of any active native registration; callers no longer need to hold an
  explicit reference to prevent silent event-delivery stoppage or unreachable-delegate crashes.
- **`PnpDeviceWatcher.StopWatching` / `StartWatching`**: Handles are now snapshotted under the lock
  and disposed outside it, so `CM_Unregister_Notification` (which may block awaiting in-flight
  callbacks) is never called while holding the lock. Eliminates a latent deadlock risk.
- **`PnpDeviceEnumerator`**: `devicePathFilter` guard broadened from `IsNullOrEmpty` to
  `IsNullOrWhiteSpace`.
- **`PnpDeviceWatcher`**: Callback path filter broadened from `IsNullOrEmpty` to `IsNullOrWhiteSpace`,
  matching the enumerator; `StartWatching` XML doc updated with `ObjectDisposedException` tag.
- **`PnpDiag.Error`**: Sender corrected from `typeof(PnpDiag)` to `null` (convention for static
  events); XML doc warning added about static-event memory-leak risk.
- **`SafeCmNotificationHandle.ReleaseHandle`**: Switched from `PnpDiag.ReportError` to
  `Debug.WriteLine`; the diagnostics logger may already be torn down by the time the finalizer runs.

### Fixed — PnpDeviceDiscovery

- **`StringExtensions.SubstringOrNull`**: Removed unreachable `start < 0` / `start > source.Length`
  guards (always false after a successful `IndexOf`); overflow-safe bounds check — replaced
  `start + count > source.Length` with `count > source.Length - start`; second overload simplified
  `endIndex < 0 || endIndex < start` to `endIndex < 0` (redundant branch post-`IndexOf`).
- **`DevicePathParser`**: Missing `&amp;` in XML doc VID&amp;PID example corrected.
- **`DevicePropertyParser`**: Stray `Debugger.Break()` call commented out (not appropriate in a
  shipping library).
- `DevNode` capitalised consistently across XML doc comments and debug output.
- Stale trailing `"` after `</exception>` tags removed from three doc comments.
- Broken `<see cref>` in `PnpDeviceInfo.DisplayName` summary corrected.

### Changed — Build

- **`IncludeSourceRevisionInInformationalVersion`**: Set to `false` in all three project files
  so `InformationalVersion` stays equal to the SemVer string and the SDK-appended `+<commit-hash>`
  suffix is suppressed.
- **`build/pack-release-generic.ps1`**: Significant improvements to the pack-and-publish script:
  - Added `Get-AssemblyName` helper that reads `<AssemblyName>` from the `.csproj`; falls back to the
    project folder name, so the correct DLL/binary is located even when the two differ.
  - Added publish-profile discovery: the script now scans each project for
    `Properties\PublishProfiles\*.pubxml`, runs `dotnet publish` per profile, and collects the output
    for packaging.
  - Published outputs are packaged into per-RID zip archives under `artifacts\publish\` (`.pdb`,
    `.xml`, and `.config` files excluded).
  - Exit-code check added after `dotnet pack`; script throws on non-zero exit.
  - App zip renamed: dropped the redundant solution-name prefix (`$app-v…` instead of
    `$SolutionName-$app-v…`).
  - `.pdb` mention removed from the binaries `README.txt` template.
  - Minor whitespace normalisation.

## [1.0.0] - 2026-01-09

Initial release.

- PnP device enumeration and real-time monitoring via `CfgMgr32` P/Invoke.
- USB descriptor inspection via `DeviceIoControl`.
- WPF viewer application with device list, device tree, and diagnostic log.

[Unreleased]: https://github.com/andrewpono/PnpDeviceToolkit/compare/v1.0.1...HEAD
[1.0.1]: https://github.com/andrewpono/PnpDeviceToolkit/compare/v1.0.0...v1.0.1
[1.0.0]: https://github.com/andrewpono/PnpDeviceToolkit/releases/tag/v1.0.0
