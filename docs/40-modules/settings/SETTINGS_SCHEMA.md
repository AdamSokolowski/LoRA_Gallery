# Settings Schema

Source: Models/AppSettings.cs and Services/SettingsService.cs at inspected main HEAD.

## JSON location

settings.json is stored in AppContext.BaseDirectory, i.e. beside the executable.

## Properties

| Property | Type | Meaning |
|---|---|---|
| GalleryPath | string | Existing gallery root |
| ComfyUiLoraPath | string | Existing ComfyUI LoRA model directory |
| LoraSubfolders | Dictionary<string,string> | Base Model to relative folder mapping |

DatabasePath is derived as GalleryPath/gallery.db and is not an independent JSON property.

## Default mapping

| Base Model | Relative folder |
|---|---|
| SDXL 1.0 | xl |
| Illustrious | il |
| Anima | anima |
| SD 1.5 | empty (root) |

## Validation and saving

TryLoad requires GalleryPath and ComfyUiLoraPath, normalizes them using Path.GetFullPath, and restores default LoraSubfolders if the property is null. ValidateExistingSettings verifies that both configured directories exist and can be enumerated. Save writes to a temporary file then replaces settings.json.

No current import code uses ComfyUiLoraPath to copy model files. That behavior is required by REQ-CIV-009 but remains open.
