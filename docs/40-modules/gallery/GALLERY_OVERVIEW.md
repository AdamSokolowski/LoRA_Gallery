# Gallery Module Status

## Current source status

The inspected MainWindow.xaml.cs initializes WebView2 and navigates to a hard-coded welcome/placeholder HTML page. It displays the configured GalleryPath and reports that SQLite is ready. It opens ImportWindow from the Import button.

The inspected main-window source does not load image rows, parse metadata JSON, display thumbnails, implement search/filtering, or open Full images.

## Approved behavior still to implement

- Build the gallery index from the imported files and metadata JSON.
- Display the Thumbnail for each image.
- Open Full when it exists.
- When Full is absent, use the Thumbnail as the full-size view (REQ-CIV-008).
- Handle stale paths and unavailable files.
- Connect the existing advanced search repository and tags/collections/LoRA relationships to the UI.

## Schema dependency

Images.FullRelativePath is NOT NULL in schema v1, while the gallery requirement permits missing Full. Resolve OPEN-IMP-005 before implementing the final path-loading contract.
