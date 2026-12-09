# Host foundation evidence

The baseline clean build failed with MSB3644 (missing .NET Framework 4.5.2
reference assemblies). With pinned reference assemblies and current-source
project references, both the helper and API compile. No bundled DLL or firmware
was regenerated or replaced.

The production-assembly host suite first produced 1,223 assertions with **129
failures**: 128 inverted GPIO lookup/retrieval failures across all 64 physical
pins, and one incorrect default frequency sentinel. Masking the non-pin flags
when looking up PWM state and initializing the missing ideal-frequency field
correct those failures. Debug and Release now each pass **1,223 assertions**.

Observed commands:

```powershell
./scripts/verify-host.ps1 -Configuration Debug -MSBuildPath <installed-msbuild>
./scripts/verify-host.ps1 -Configuration Release -MSBuildPath <installed-msbuild>
```

The scripts restore locked dependencies, compile the actual API and USB source,
run the host executable and compare bundled-resource hashes. One existing
obsolete-interface warning is disclosed in the host guide. Test code treats
warnings as errors. The native VB project retains Option Strict and its existing
warning policy. Hardware and runtime-support claims remain outside this evidence.

OpenSteward review: direction ties the selected foundation repair to observed
failures and repository history; verification distinguishes host logic from
physical effects. Public files use synthetic fixtures and public provenance.
Hosted results are recorded on the draft PR; no merge or release is authorized.
