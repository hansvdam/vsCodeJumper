# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Project

Code Jumper is a Visual Studio 2022 extension (VSIX) that lets users jump from an identifier under the cursor to related code via regex-based rules defined in a `.jumptable` file at the solution/project root. This is a port of the IntelliJ plugin at `../codeJumper/`.

## Build Commands

Open `CodeJumper.sln` in Visual Studio 2022 on Windows:

- **Build:** Build > Build Solution (Ctrl+Shift+B)
- **Debug:** F5 launches the Experimental Instance with the extension loaded
- **Package:** Build produces `CodeJumper.vsix` in `CodeJumper/bin/Release/`

Requires the "Visual Studio extension development" workload installed in VS 2022.

## Architecture

All source is in `CodeJumper/`:

- **CodeJumperPackage** — `ToolkitPackage` entry point. Registers commands via `RegisterCommandsAsync()`.
- **Commands/**
  - **JumpToTargetCommand** — primary jump (`Ctrl+Alt+Shift+J`). Derives from toolkit's `BaseCommand<T>`.
  - **JumpToSecondaryTargetCommand** — secondary jump (`Ctrl+Alt+Shift+H`).
  - **CodeJumperLogic** — shared static helper containing the core jump orchestration: gets the identifier under cursor (`ITextStructureNavigator` with character-scan fallback), resolves matching rules for a `JumpMode`, runs `CodeSearcher` on a background thread, then navigates or shows the result popup.
- **Services/**
  - **JumpTableParser** — parses and caches the `.jumptable` file (format: `sourceRegex -> primaryTarget -> secondaryTarget`, one per line, `#` comments; secondary column is optional). Also parses `!exclude <regex>` directives for file exclusion. Returns a `JumpTableConfig` containing both rules and exclude patterns. Resolves capture group substitutions (`$0`, `$1`, ...) against the matched identifier. Caches by file modification timestamp.
  - **CodeSearcher** — enumerates files under the solution root (skipping `bin`, `obj`, `.vs`, `.git`, etc. and binary extensions), applies exclude patterns, then uses `Parallel.ForEach` with compiled `Regex` for concurrent search.
- **Models/** — `JumpMode` (enum: Primary/Secondary), `JumpRule`, `JumpTableConfig`, `SearchResult` data classes.
- **UI/**
  - **ResultListWindow** — WPF popup for multiple results. Positioned near the caret, dismisses on Escape or focus loss, navigates on Enter/double-click. Themed with VS brushes for light/dark support.
- **CodeJumperCommandSet.vsct** — command table defining both commands, keyboard shortcuts, and editor context menu placement (`IDM_VS_CTXT_CODEWIN`).

## Key Dependencies

- `Community.VisualStudio.Toolkit.17` — wrapper around VSSDK with cleaner APIs
- `Microsoft.VisualStudio.SDK` 17.x — core VS SDK
- `Microsoft.VSSDK.BuildTools` 17.x — VSIX build tooling
- Target framework: .NET Framework 4.7.2
