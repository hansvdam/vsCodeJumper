# Code Jumper

A Visual Studio 2022 extension that lets you jump from any identifier to related code using regex-based rules defined in a `.jumptable` file.

## Usage

1. Create a `.jumptable` file in your solution root.
2. Place your cursor on an identifier.
3. Press one of the shortcuts, or right-click and select the action from the context menu:
   - **Ctrl+Alt+Shift+J** — **Jump to Target** (primary target column)
   - **Ctrl+Alt+Shift+H** — **Jump to Secondary Target** (secondary target column)

If one match is found, you navigate directly. If multiple matches are found, a popup lets you pick.

## `.jumptable` Format

Each line defines a rule: a source regex matched against the identifier, and one or two target regexes used to search the project.

```
sourceRegex -> primaryTarget
sourceRegex -> primaryTarget -> secondaryTarget
```

- Lines starting with `#` are comments.
- Blank lines are ignored.
- Capture groups from the source regex can be referenced in target templates as `$0`, `$1`, `$2`, etc.
- The secondary target column is optional. Rules without a secondary target are skipped by the secondary shortcut.

### File Exclusion

You can exclude files from search results using `!exclude <regex>` directives. The regex is matched against the full file path — any file whose path contains a match is skipped.

```
!exclude [Tt]est
!exclude \.generated\.
```

### Examples

```
# Exclude test files and generated code from results
!exclude [Tt]est
!exclude \.generated\.

# Jump from a React component to its CSS module (primary) or test file (secondary)
(.+) -> $1\.module\.css -> $1\.test\.(ts|tsx)

# Jump from a test function name to the implementation
test(.+) -> fun $1\(

# Jump from a DTO class to its entity (primary) or its mapper (secondary)
(.+)Dto -> class $1 -> $1Mapper

# Jump from an API route handler to its service method (primary) or its test (secondary)
handle(.+) -> fun $1\( -> test$1\(
```

## Installation

### From Source

1. Open `CodeJumper.sln` in Visual Studio 2022.
2. Build in Release mode.
3. The `.vsix` file will be in `CodeJumper/bin/Release/`.
4. Double-click the `.vsix` file to install, or install via **Extensions > Manage Extensions > Install from VSIX**.

### Development

Press **F5** in Visual Studio to launch the Experimental Instance with the extension loaded.

Requires the **Visual Studio extension development** workload installed in VS 2022.

## Compatibility

- Visual Studio 2022 (17.0+) — Community, Professional, and Enterprise editions
- .NET Framework 4.7.2+
