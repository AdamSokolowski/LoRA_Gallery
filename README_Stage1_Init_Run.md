# LoRA_Gallery – Stage 1

Adds first-run configuration and initializes the agreed library folder structure.

## Requirements
- Windows 10/11
- .NET 10 SDK
- VS Code with C# Dev Kit or Visual Studio
- Microsoft Edge WebView2 Runtime

## Run
Open `LoRA_Gallery` in VS Code and run:

```powershell
dotnet restore
dotnet build
dotnet run
```

## First launch
Choose `Gallery_Path` and `ComfyUI_LoRA_Path`. The app writes `settings.json` beside the executable and creates:

```text
Gallery_Path/
├── Local/IMAGES_DB/{Full,Metadata,Thumbnails}
└── Civitai Archive/
    ├── IMAGES_DB/{Full,Metadata,Thumbnails}
    └── EXPORTED_DB/
```

`gallery.db` will be created directly in `Gallery_Path` in the next stage.

This stage does not import, move, rename or delete user images. The application folder must be writable to save `settings.json`; a protected location such as Program Files would require a different configuration strategy.
