# AutoCAD bundle (autoloader) packaging

An Autodesk application bundle lets AutoCAD find and load the plugin on startup or on first use of a command, choosing the DLL by AutoCAD release. Not verified in the reference solution (it uses NETLOAD only): check every element against the Autodesk "Autoloader" / PackageContents.xml documentation for the releases you ship **(unverified)**.

## Location

- Per user: `%APPDATA%\Autodesk\ApplicationPlugins\<Name>.bundle\`
- All users: `%ProgramData%\Autodesk\ApplicationPlugins\<Name>.bundle\` (needs admin rights to install).

## Layout

```
MyTool.bundle\
  PackageContents.xml
  Contents\
    net48\      MyTool.AutoCadPlugin.dll + its dependencies   (AutoCAD 2021-2024)
    net8\       MyTool.AutoCadPlugin.dll + its dependencies   (AutoCAD 2025-2026)
```

Copy each target framework's whole output folder; do not mix them.

## PackageContents.xml sketch

```xml
<?xml version="1.0" encoding="utf-8"?>
<ApplicationPackage SchemaVersion="1.0" AppVersion="1.4.0"
                    Name="MyTool" Description="..." Author="..."
                    ProductCode="{GUID-STAYS-THE-SAME-ACROSS-VERSIONS}">
  <CompanyDetails Name="..." />
  <Components Description="AutoCAD 2021-2024">
    <RuntimeRequirements OS="Win64" Platform="AutoCAD*" SeriesMin="R24.0" SeriesMax="R24.3" />
    <ComponentEntry AppName="MyTool" ModuleName="./Contents/net48/MyTool.AutoCadPlugin.dll"
                    LoadOnAutoCADStartup="True" />
  </Components>
  <Components Description="AutoCAD 2025-2026">
    <RuntimeRequirements OS="Win64" Platform="AutoCAD*" SeriesMin="R25.0" SeriesMax="R25.1" />
    <ComponentEntry AppName="MyTool" ModuleName="./Contents/net8/MyTool.AutoCadPlugin.dll"
                    LoadOnAutoCADStartup="True" />
  </Components>
</ApplicationPackage>
```

- Series numbers: R24.0 = 2021 ... R24.3 = 2024, R25.0 = 2025, R25.1 = 2026 **(unverified; check for each release, and the series for 2027)**.
- `LoadOnAutoCADStartup="True"` suits a plugin that starts a server in `Initialize`; `LoadOnCommandInvocation` with a `<Commands>` list loads on first use of a command.
- `Platform="AutoCAD*"` also matches verticals (Civil 3D, Architecture); narrow it if the plugin should not load there.
- Keep `ProductCode` constant; change `AppVersion` each release.

## Checks

- Remove old NETLOAD entries and older copies of the bundle, or the plugin loads twice.
- Files downloaded from the internet or a share may be blocked; unblock the DLLs (file Properties) or AutoCAD refuses to load them.
- AutoCAD's `SECURELOAD` trusts `ApplicationPlugins` folders by default; loading from other folders needs `TRUSTEDPATHS`.
- Test each AutoCAD release: start, confirm one "loaded" message, run a command.
