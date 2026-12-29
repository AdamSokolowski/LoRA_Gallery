LoRA_Gallery – Stage 6.11
==========================

Zakres:
- Import Civitai Archive oparty na Images/Thumbnails.
- Dla każdego obrazu wymagany jest odpowiadający mu Images/Metadata/<nazwa>.json.
- Images/Full jest opcjonalny.
- Brak Full nie blokuje importu; executor nie tworzy wtedy pliku w katalogu docelowym Full.
- Import Local zachowuje dotychczasowe zasady: zwykłe pliki lub katalog rekurencyjny,
  generowanie pustego JSON i miniatury, Move albo Link.
- Civitai i Local mają osobne metody planowania i przygotowania plików.

Struktura:
- Services/ImportPlanningService.cs
- Services/ImportExecutionService.cs

Ważne:
- SourcePath w ImportItems dla Civitai wskazuje teraz plik z Images/Thumbnails.
- SourcePath dla Local nadal wskazuje wybrany plik źródłowy.
- Pliki źródłowe Civitai nie są modyfikowane.
- Dla Civitai zachowana jest względna struktura podkatalogów, aby uniknąć fałszywych
  DuplicateInBatch dla jednakowych nazw plików z różnych podkatalogów.
- W przypadku braku wymaganego JSON planowanie kończy się czytelnym błędem i wskazuje
  brakujące pliki. Nie tworzy częściowego zadania.

Uwaga dotycząca widoku pełnego obrazu:
Aktualny MainWindow.xaml.cs w repozytorium nadal wyświetla ekran placeholder, a nie
widok galerii. Ten etap zapewnia, że brak Full nie jest błędem importu i że Thumbnail
zostaje poprawnie zapisany. Przy implementacji indeksowania/wyświetlania galerii
FullRelativePath musi wskazywać istniejący Full, a jeśli go nie ma – ścieżkę Thumbnail.
