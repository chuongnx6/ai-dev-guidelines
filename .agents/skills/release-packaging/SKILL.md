---
name: release-packaging
description: "Use whenever the user wants to release, publish, package, deploy, or install their tool: building a Release version, setting or bumping the version number, writing a changelog or release notes, creating a zip or installer, publishing a .NET WPF app (framework-dependent or self-contained), packaging an AutoCAD plugin as a bundle (PackageContents.xml, ApplicationPlugins, autoload), deploying a CSI/ETABS plugin or companion app, or preparing a release checklist and tag. Combine with git-workflow and the domain skills (autocad-api, csi-api)."
---

# Release and Packaging

Turn a working solution into something the user (or colleagues) can install and trust: one version number, a clean Release build for every target, a package per host, release notes, and a smoke test. Nothing is uploaded, tagged, pushed, or sent anywhere without the user's OK.

## 1. Decide what is shipped

Find out (look first, ask only what is missing):

- Which deliverables: standalone WPF app, AutoCAD plugin, CSI plugin or an external app that drives CSI, Excel add-in, shared libraries.
- For whom: only the user's machine, a few colleagues, or many PCs. This decides zip vs. installer and whether signing matters.
- Which host versions and target frameworks each deliverable supports (AutoCAD 2025+ needs net8, older needs net48; see the domain skills).
- How it is installed today, if at all. Keep that unless asked to change.

## 2. Version

- One version source for the whole solution: `<Version>` (and optionally `<FileVersion>`, `<InformationalVersion>`) in `Directory.Build.props`, not per project. Every DLL and the package report the same number.
- Semantic versioning `MAJOR.MINOR.PATCH`: patch for fixes, minor for new features, major when users must change something (removed command, new minimum host version, changed file format).
- Show the version where support needs it: About tab, log header at startup (see `logging-diagnostics`), package metadata.
- Bumping the version is a change the user approves; propose the number and why.

## 3. Release notes

- Keep `CHANGELOG.md` (Keep a Changelog style): `## [1.4.0] - 2026-12-10` with `Added`, `Changed`, `Fixed`, `Removed`. Write for users: commands and behavior, not class names.
- Build it from the commits since the last tag (`git log <last-tag>..HEAD`), then edit; flag anything that needs user action (new host version, reset settings).

## 4. Build

- Release configuration, every target framework, from a clean state (`git status` clean, or the user knows what is uncommitted). The user builds in Visual Studio; from the command line use `dotnet build -c Release` or VS MSBuild for projects `dotnet` cannot build (see `csharp-coding`).
- Run the tests; do not release with failing tests unless the user decides to.
- Check for debug leftovers: `#if DEBUG` test tabs or commands are excluded by Release; hard-coded paths, test models, verbose default log level.

## 5. Package by deliverable

### WPF app

- **Framework-dependent** (`dotnet publish -c Release -f net8.0-windows`): small, needs the matching .NET Desktop Runtime on the PC. **Self-contained** (`--self-contained -r win-x64`): larger, no runtime needed. net48 builds need .NET Framework 4.8, which Windows 10/11 already have.
- Single-file publish is optional; WPF native libraries may still sit beside it. Test it before choosing it.
- Copy third-party DLLs the app loads at runtime that NuGet does not bring (e.g. an interop DLL copied beside the exe) and check their license.
- Package: a zip with a short README (requirements, how to run, where logs are) is enough for a few users. An installer (Inno Setup, WiX, MSIX) is a new tool: ask before adding one.

### AutoCAD plugin

Use an Autodesk **bundle** so AutoCAD loads the right build per release without NETLOAD; details and a `PackageContents.xml` example are in `autocad-api/references/bundle.md`. Ship one target's whole output folder per AutoCAD series; never mix net48 and net8 outputs.

### CSI (ETABS/SAFE/SAP2000)

An external app that drives CSI is packaged like any WPF app; ship the `CSiAPIv1.dll` it was built against beside it (check that the project copies it) and state the supported programs and versions. A plugin loaded by the CSI program is registered inside the program; see `csi-api`.

## 6. Verify the package

- Install or unzip on a clean location (another user profile, VM, or colleague's PC) and run the smoke test: start, connect to each host version, run one read and one write command, check the log file and version shown.
- For plugins: start each supported host release and confirm the plugin loads once (no duplicate loads from an old NETLOAD or another bundle).

## 7. Publish (only with the user's OK)

- Tag the release commit (`v1.4.0`) and push the tag, copy the package to the share, or create a GitHub release: each of these is outward-facing; follow `git-workflow` and ask first.
- Keep the previous package so the user can roll back.

## Report

Version, what was built (targets, configuration), package files and sizes, tests run, smoke test done or still needed, and what is waiting for approval (tag, push, upload).
