# Verify the host API without a board

The supported maintenance path builds the C# USB helper and VB.NET API from
current source, then runs a small .NET console regression suite. It does not
enumerate USB devices, install drivers, transfer data, load firmware or flash a
board. Existing hardware/system tests remain a separate requirement for hardware
qualification.

Use Windows with Visual Studio managed desktop build tools and PowerShell:

```powershell
./scripts/verify-host.ps1 -Configuration Debug
./scripts/verify-host.ps1 -Configuration Release
```

The API still targets .NET Framework 4.5.2. The build restores Microsoft's
[reference assemblies package 1.0.3](https://www.nuget.org/packages/Microsoft.NETFramework.ReferenceAssemblies.net452/1.0.3)
under checked-in NuGet locks, so it does not depend on an old machine-wide
targeting pack. This is build reproducibility, not renewed support for an old
runtime. Tests run as x86, matching the Release API's existing architecture.
The explicit NuGet runtime-identifier list normalizes differing Visual Studio
restore defaults; it does not claim native ARM64 hardware or driver support.

The source project reference replaces the bundled `FX3USB.dll` reference and an
unnecessary API self-reference. Generated outputs go to ignored `artifacts/`.
Verification disables the historical pre/post-build copy events and checks that
bundled resources retain their original hashes. The legacy direct IDE build
events remain available; use this script for builds that must preserve bundled
firmware and DLLs. Generated build information contains the source commit/date
and fixed public repository URL, never the operator's Git remote or local paths.

The suite exercises all 64 GPIO numbers with both inversion states, invalid pin
assignment rollback, exact 18-byte bit-bang SPI parameter layout with boundary
timers and both clock phases, detached parameter buffers, and PWM replacement
and lookup. PWM lookup identifies the physical GPIO independently of inversion;
unknown PWM frequency fields consistently use the documented `-1` sentinel.
These tests execute production assembly code, not a copied implementation.

The legacy interface's obsolete `WriteRegWord` implementation produces one
compiler warning; it remains an unimplemented compatibility member. There is no
configured separate C#/VB formatter, linter or type checker: compiler warnings,
VB Option Strict and the host test project's warnings-as-errors are enforced.
No USB timing, driver compatibility, firmware cross-build or physical-device
behavior is established by this workflow.
