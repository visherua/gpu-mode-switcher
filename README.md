# GPU Mode Switcher

![Windows](https://img.shields.io/badge/Windows-x64-0078D4) ![.NET](https://img.shields.io/badge/.NET-10-512BD4) ![License](https://img.shields.io/badge/license-MIT-green)

A small Windows system tray utility for switching an NVIDIA GPU between a lower graphics clock ceiling for everyday work and its normal driver-managed boost behavior for gaming. Built to reduce distracting coil whine during light desktop workloads on a GeForce RTX 5070 Ti. Results vary by hardware and workload.

| Working mode | Gaming mode |
| --- | --- |
| ![Working mode icon](docs/working.png) **W — 1400 MHz ceiling** | ![Gaming mode icon](docs/gaming.png) **G — normal GPU Boost** |
| Dynamic clocks remain enabled below the requested ceiling. | Removes the graphics clock lock imposed by this application. |

## Features

- Switch modes with a single left-click in the notification area.
- Right-click to explicitly select a mode, query GPU status, or exit and reset the clock lock.
- Uses the NVIDIA driver's `nvidia-smi.exe` in standard Windows driver directories.
- Identifies the target GPU by UUID, not its enumeration index.
- No continuous GPU polling, telemetry, network calls or third-party application libraries.
- No changes to GPU voltage, memory clocks, power limits, firmware or antivirus settings.

## Requirements and compatibility

- Windows 11 x64 (the initial desktop test was on Windows; other OS versions have not been validated).
- A working NVIDIA driver with `nvidia-smi` and support for locking and resetting graphics clocks.
- **Exactly one NVIDIA GeForce RTX 5070 Ti** detected by `nvidia-smi`. Other GPU models are deliberately not supported in v1.0.0; additional compatible cards may be added after testing.
- Administrator permissions, requested via normal Windows UAC.
- No .NET installation required for the self-contained release. NVIDIA drivers are not bundled.

## Download and run

1. Open this repository's [Releases](../../releases) page.
2. Download `GpuModeSwitcher-win-x64.zip` and extract it. It contains the single executable and license notices. A standalone `GpuModeSwitcher.exe` is also provided alongside the archive.
3. Optionally compare its SHA-256 digest with the release's `SHA256SUMS.txt` using `Get-FileHash .\GpuModeSwitcher.exe -Algorithm SHA256`.
4. Run `GpuModeSwitcher.exe` and approve the Windows administrator prompt only if you trust the source.
5. If the icon is hidden, drag it from the tray overflow next to the clock, or enable it under Windows taskbar settings.

The binary is not Authenticode-signed. Windows or antivirus products may warn about it. Do not bypass security warnings or add blanket exclusions; inspect the code, verify the source and report unexpected detections.

## How it works

On startup, the utility finds the supported card, obtains its UUID, and applies Working Mode. The exact commands are:

```text
nvidia-smi -i GPU-UUID -lgc 0,1400
nvidia-smi -i GPU-UUID -rgc
```

The first command requests a 1400 MHz upper graphics clock bound; the actual supported frequency may be slightly lower or vary with driver and hardware. The second resets the graphics clock lock. It does not force a fixed maximum frequency or reset unrelated GPU settings.

The tray icon indicates the last successful command, not a live reading. External tools, driver resets or sleep/resume may change actual GPU behavior. Re-select a mode to apply it again. Working Mode can reduce performance in GPU-intensive applications.

## Build from source

Install the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0) on Windows x64. From the repository root:

```powershell
dotnet build .\src\GpuModeSwitcher\GpuModeSwitcher.csproj -c Release
```

Run the development build:

```powershell
.\src\GpuModeSwitcher\bin\Release\net10.0-windows\GpuModeSwitcher.exe
```

Publish a self-contained, single-file executable (the .NET runtime is embedded; native components may be extracted by .NET at launch):

```powershell
dotnet publish .\src\GpuModeSwitcher\GpuModeSwitcher.csproj -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -p:EnableCompressionInSingleFile=true -p:DebugType=None -p:DebugSymbols=false -o .\artifacts\win-x64
```

Output: `artifacts/win-x64/GpuModeSwitcher.exe`.

The standalone file is larger than a framework-dependent build because it includes .NET. For distribution, use the release archive and retain its license and runtime notices. See [Microsoft's .NET license information](https://github.com/dotnet/core/blob/main/license-information.md).

## CI and releases

GitHub Actions publishes a Windows x64 build for pushes to `main`, pull requests, and `v*` tags. Build artifacts are available in the workflow run. Pushing a version tag such as `v1.0.0` also creates a GitHub Release with the executable, distribution archive and SHA-256 checksums. No personal access token is needed for the workflow.

The CI runner verifies that the single-file output exists and no additional runtime binaries are required in the publish directory. It does not test NVIDIA hardware behavior. Test the executable manually on a supported Windows machine before recommending it to others.

## Autostart (optional)

Autostart is intentionally not installed by the application. To enable it, place the executable in an administrator-protected directory (e.g. `C:\Program Files\GpuModeSwitcher`) and create a Windows Task Scheduler task that runs at logon, only when your user is logged on, with highest privileges. Use an unlimited execution time and avoid duplicate instances. Do not use a user-writable Downloads directory for an elevated scheduled task.

## Troubleshooting and removal

- **Command fails:** check that `nvidia-smi` supports graphics clock locking on the installed driver. The application shows an error and marks the mode unknown if a command fails.
- **Icon does not match actual clocks:** check for other tools or scheduled tasks that modify GPU clocks, then re-select the mode.
- **Forced termination:** a clock lock can remain in effect. To reset, open an administrator terminal, run `nvidia-smi -L` to identify the correct UUID, then run `nvidia-smi -i GPU-UUID -rgc` with the actual UUID.
- **Uninstall:** use **Exit and restore GPU Boost**, remove any manually created scheduled task, and delete the application files.

## License

Application source: [MIT](LICENSE). The bundled Microsoft .NET runtime and other components retain their respective licenses and notices. NVIDIA is a trademark of NVIDIA Corporation. This project is independent and is not affiliated with NVIDIA or Microsoft.
