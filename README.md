<h1 align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/banner-dark.png">
    <img alt="cScratch — Transform your text." src="docs/images/banner-light.png" width="100%">
  </picture>
</h1>

cScratch is a scratchpad for developers on Windows, derived from an MIT licensed macOS app by Ivan Mathy. Paste text into the editor, press Ctrl+Space, pick a script, and the script rewrites the text.

<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="docs/images/screenshot-dark.png">
    <img alt="cScratch with formatted JSON in the editor and the command picker listing the scripts that match json." src="docs/images/screenshot-light.png" width="100%">
  </picture>
</p>

## Features

- Command picker with fuzzy search over built-in scripts (formatting, encoding, sorting, counting and more) and your own JavaScript scripts.
- Several colored selections at once; a script runs once per selection.
- Workbench tools: encrypt and decrypt, hashes, QR codes and barcodes, text from images, compare and a color picker.
- Images inside the text, and light and dark themes.
- Fully offline: no telemetry and no network access.

## Build

```
dotnet build cScratch.slnx
dotnet test cScratch.slnx
src\cScratch\bin\Debug\net10.0-windows10.0.19041.0\win-x64\cScratch.exe
```

Requires Windows 10 version 1809 or later and the .NET 10 SDK.

Keyboard shortcuts, custom scripts and project layout: [docs/details.md](docs/details.md).

## License

MIT, see [LICENSE](LICENSE). Licenses of the third-party components it uses or derives from: [THIRD-PARTY-NOTICES.md](THIRD-PARTY-NOTICES.md).
