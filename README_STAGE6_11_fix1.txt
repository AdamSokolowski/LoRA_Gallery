LoRA_Gallery – Stage 6.11 fix1

Poprawka nazewnictwa metadanych Civitai Archive.

Dla Thumbnail:
  Images/Thumbnails/image_001.jpeg

preferowany JSON:
  Images/Metadata/image_001.jpeg.json

Planner i executor najpierw szukają formatu <pełna nazwa pliku obrazu>.json,
a następnie akceptują starszy format image_001.json.

Ścieżka docelowa Metadata zachowuje nazwę image_001.jpeg.json.
Local pozostaje bez zmian: jego metadata ma nazwę image_001.json.

Podmień oba pliki z katalogu Services w projekcie. Poprawka nie była kompilowana
w środowisku użytkownika; proszę o kompilację i test po podmianie.
