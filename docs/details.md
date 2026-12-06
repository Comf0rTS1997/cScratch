# cScratch: full documentation

The short overview is in the [README](../README.md).

cScratch is a scratchpad for developers on Windows, derived from an MIT licensed macOS app by Ivan Mathy. Paste text into the editor, press Ctrl+Space, pick a script, and the script rewrites the text. The license of that app and those of the other third-party components are in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).



Privacy: no telemetry, no network access. cScratch works completely offline, and the scripts it runs cannot reach the network either.

## Features

- A command picker (Ctrl+Space, or Ctrl+B) that searches scripts and tools with fuzzy matching. The shortcut is configurable in Settings.
- Built-in scripts for formatting, encoding, sorting, case changes, counting and more, and your own scripts in JavaScript (V8 through Microsoft ClearScript).
- Several colored selections at once (Ctrl+drag or Ctrl+D). A script runs once per selection. Right-click inside a selection and choose Split selection here to cut it in two at that point.
- Images inside the text: paste (Ctrl+V of a bitmap when the clipboard holds no text), drag and drop, or File > Insert image. An image counts as one character for scripts, and undo restores it.
- Insert files by dragging them from File Explorer onto the editor: their content goes in as text at the drop point as one undo step, and several files go in one after another. Files up to 16 MB are read by their byte order mark (UTF-8, UTF-16 or UTF-32), else as UTF-8, else in the Windows ANSI code page. Binary files are inserted too, as decoded text with every zero character shown as ␀, and folders are skipped. Files are only ever copied, never moved. Images dragged in are still inserted as images.
- A workbench panel on the right, resizable and collapsible, that hosts pages instead of dialogs: Tools home, Encrypt text, Decrypt text, Calculate hash, Generate code, Read codes & text, Compare, Text to hex/binary, Hex/binary to text, Text to Unicode escapes, Unicode escapes to text, Convert color and Color picker.
- Generate code: QR Code, Data Matrix, Aztec, PDF417, Code 128, Code 39, Code 93, Codabar, EAN-8, EAN-13, UPC-A, UPC-E, ITF, MSI and Plessey, with live checks, preview, Copy image, Copy SVG and Save PNG.
- Read codes & text: reads barcodes (ZXing.Net, including MaxiCode and GS1 DataBar) and printed text (the OCR built into Windows, local and offline) from images in the editor, with Copy and Insert after image.
- Color picker: zoom an image in the editor down to single pixels, click one to read its exact color in every common format, with Copy and Insert after image.
- Convert color: reads any CSS color (hex, rgb(), hsl(), oklch(), color(), names and more) and shows it in every common format, with Copy and Replace in editor.
- Text to hex/binary and Hex/binary to text: convert between text and its bytes written as hex or binary, in any character encoding.
- Text to Unicode escapes and Unicode escapes to text: convert every Unicode character, emoji included, to and from U+XXXX, \uXXXX, \u{X}, \UXXXXXXXX, HTML entities and CSS escapes.
- Encrypt and decrypt text with block, stream, authenticated, RSA and classical ciphers.
- Calculate hash: every algorithm at once, with HMAC.
- Compare selections side by side in the workbench or in a window of its own.
- Zoom from 10% to 500% (Ctrl+wheel, Ctrl+Plus, Ctrl+Minus, Ctrl+0), optional line numbers, optional marks for spaces, tabs and invisible characters, an editor font family and size you set in Settings, a tab width in spaces (every tab equally wide, or optionally aligned to tab stops), light and dark themes.
- A layout like Windows 11 Notepad: title bar, a toolbar with a menu, the picker bar and the Workbench button, and the editor below.

## Requirements

- Windows 10 version 1809 or later, or Windows 11.
- .NET 10 SDK to build. It also provides the .NET runtime the app runs on.
- For reading text from images: a Windows language with text recognition installed (Settings > Time & language > Language & region).

The app is unpackaged (no MSIX, no installer) and carries the Windows App SDK with it, so nothing else needs to be installed.

## Build, test, run

From the repository root:

```
dotnet build cScratch.slnx
dotnet test cScratch.slnx
```

Start the Debug build with:

```
src\cScratch\bin\Debug\net10.0-windows10.0.19041.0\win-x64\cScratch.exe
```

## Keyboard shortcuts

| Shortcut | Action |
|---|---|
| Ctrl+Space (default, configurable in Settings) | Open the command picker |
| Ctrl+B | Open the command picker (always works) |
| Ctrl+Shift+B | Run the last script again |
| Ctrl+Shift+R | Reload scripts |
| Ctrl+N | Clear the editor |
| Ctrl+, | Open settings |
| Ctrl+D | Add the current selection as an extra selection |
| Ctrl+drag | Keep the current selection and add a new one |
| Esc | Drop the extra selections |
| Ctrl+Z | Undo |
| Ctrl+Y or Ctrl+Shift+Z | Redo |
| Ctrl+wheel, Ctrl+Plus, Ctrl+Minus | Zoom in and out |
| Ctrl+0 | Restore zoom to 100% |
| Ctrl+Shift+Q | Generate code |
| Ctrl+Shift+E | Encrypt text |
| Ctrl+Shift+Y | Decrypt text |
| Ctrl+Shift+H | Calculate hash |
| Ctrl+Shift+C | Compare selections (follows your selections while open, and compares once there are two or more) |
| F7 and Shift+F7 | Next and previous change in Compare |

Read codes & text has no shortcut. Use the command picker, the Tools menu, or right-click an image.

## Custom scripts

Scripts are plain JavaScript files with a small JSON metadata header and a `main(state)` function. Scripts can load modules with `require()`. Built-in modules use the `@cscratch/` prefix, for example `require('@cscratch/base64')` and `require('@cscratch/lodash.custom')`; the others are `@cscratch/he`, `@cscratch/vkBeautify`, `@cscratch/js-yaml`, `@cscratch/hashes` and `@cscratch/papaparse`. The built-in scripts in `src\cScratch\Scripts` are good examples.

To add your own, open Settings (Ctrl+,) and choose a scripts folder in the Scripts section; cScratch reloads the scripts right away, and Ctrl+Shift+R reloads them after you edit a file. cScratch loads every `.js` file in that folder (not its subfolders) after the built-in scripts. Hidden files and files starting with a dot are skipped; a script that cannot be loaded is reported and skipped, and the other scripts still load.

Scripts run on V8 through Microsoft ClearScript. Each script gets its own engine, and a run that takes longer than 30 seconds is stopped with a timeout message.

## Project layout

- `src\cScratch.Core`: the engine without any UI: script loading and running, fuzzy search, syntax highlighting, the editing model (history, selections, zoom), text diffing, and the tool engines for ciphers, hashes and barcodes.
- `src\cScratch`: the WinUI 3 app: the window and menus, the editor, the command picker, the workbench with its tool, compare and image reading pages, the settings, and the built-in scripts in `Scripts`.
- `tests\cScratch.Tests`: unit tests for the core and the settings logic, the privacy audits, plus the script tests that run every built-in script.

## License

MIT, see [LICENSE](../LICENSE). The licenses and copyright notices of the third-party components that cScratch uses or derives from are in [THIRD-PARTY-NOTICES.md](../THIRD-PARTY-NOTICES.md).
