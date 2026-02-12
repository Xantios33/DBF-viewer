# DBF Viewer

A lightweight Windows desktop application for viewing dBASE (.dbf) files. Built with WPF and .NET 8.

## Features

- Open and browse .dbf files with a clean, modern interface
- Real-time search across all columns (Ctrl+F)
- Drag and drop support
- Automatic encoding detection from the file's language driver byte (supports 60+ code pages)
- Recent files history
- Handles dBASE III, IV, 5, Visual FoxPro and FoxBASE formats
- Status bar showing file name, record count, column count and encoding
- File association with .dbf files via the installer

## Keyboard Shortcuts

| Shortcut | Action |
|----------|--------|
| Ctrl+O | Open file |
| Ctrl+F | Search |
| Escape | Close search bar |
| Enter | Apply search |

## Building

Requires the .NET 8 SDK with the Windows Desktop workload.

```
dotnet build -c Release
```

To publish as a standalone distribution:

```
dotnet publish DbfViewer.UI -c Release -r win-x64 --self-contained -p:DebugType=none -p:PublishReadyToRun=true -o ./publish
```

## Installer

An [Inno Setup](https://jrsoftware.org/isinfo.php) script is included (`installer.iss`). After publishing, open the script in Inno Setup and compile it to generate `DbfViewer_Setup.exe`. The installer registers .dbf file association so files can be opened with a double-click.

## Project Structure

```
DbfViewer.Core/     Core library: DBF file parser and data model
DbfViewer.UI/       WPF application: main window, styles, search
installer.iss       Inno Setup installer script
```

## License

MIT
