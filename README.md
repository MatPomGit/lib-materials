# MatPom Materials

Biblioteka UPM 0.2.0 do artystycznych materiałów URP Lit w Unity 6.7. Autor: Mateusz Pomianek. Kolor, metallic, smoothness oraz opcjonalne legalne tekstury: base, metallic/gloss, normal, occlusion, emission. Kontrola ustawień importerów bez ich modyfikowania. Nowe materiały i statyczna paleta zapisują się w odrębnym katalogu. `GenerateDemo()` tworzy sześć materiałów z autorskimi teksturami barwy (128 × 128 px), gotowych do użycia w scenie. W Unity: Tools > Materials > Generate Demo Palette. Bez modeli, fizycznych pomiarów właściwości materiału, shaderów niestandardowych i pobierania danych.  

[Instalacja](docs/installation.md) · [Obsługa](docs/runbook.md) · [API](docs/contracts.md) · [Roadmapa](ROADMAP.md).

Walidacja: `python scripts/validate_repository.py --phase scaffold`, `python -m unittest discover -s tests -v`. Import i render Unity: NOT_RUN. Brak wydania.
