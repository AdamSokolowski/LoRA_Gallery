# Local Import Requirements

Local import starts from ordinary image files; it must not require a Civitai-style Images/Full directory.

## Approved requirements

### REQ-LOC-001 — Supported source selection
The user can import one or more files or a directory. Directory mode includes subdirectories recursively.

### REQ-LOC-002 — Move behavior
In Move mode, copy/prepare the destination set and remove the source image only after the destination set has been committed successfully. On failure, leave the original source untouched.

### REQ-LOC-003 — Link behavior
In Link mode, keep the original image in its original location and create a Windows shortcut in the destination Full folder. The generated thumbnail and metadata are stored with the gallery set. The shortcut target must refer to the original path.

### REQ-LOC-004 — Local destination layout
Default relative destination root is Local/IMAGES_DB, with parallel Full, Metadata, and Thumbnails directories.

### REQ-LOC-005 — Generated companions
For source image image_001.png:
- Full (or shortcut): image_001.png (Link creates image_001.png.lnk)
- Metadata: image_001.json containing an initial empty JSON object
- Thumbnail: image_001.jpg

### REQ-LOC-006 — No dependence on Full source folder
Local mode discovers selected image files directly. The planner/executor must not validate a Local source as a Civitai Archive.

Tests: S6.3-T01, S6.4-T01, S6.8-T01, S6.11-T01.

## Current implementation notes

Current source implements Local Files/Directory selection, Move/Link behavior, generated JSON, and a JPEG thumbnail capped at 300 pixels on the longest dimension. Local directory enumeration filters supported image extensions. Verify actual behavior against the test scenarios before relying on it in a release.
