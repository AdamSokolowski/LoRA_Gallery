using System;
using System.Collections.Generic;

namespace LoRA_Gallery.Models;

public sealed class ImportPlanOptions
{
    public string SourceType { get; set; } = "Local";
    public string ImportMode { get; set; } = "Directory";
    public string SourcePath { get; set; } = string.Empty;
    public IReadOnlyList<string> SourceFiles { get; set; } = Array.Empty<string>();
    public string GalleryPath { get; set; } = string.Empty;
    public string? TargetBehavior { get; set; }
    public string? DestinationRelativeRoot { get; set; }
    public bool IncludeSubdirectories { get; set; } = true;
}
