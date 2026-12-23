# Obsługa

1. Create > Materials > Artistic Surface Preset; wybierz barwę, metallic/smoothness i opcjonalnie własne legalne mapy. Base/emission to zazwyczaj sRGB; metallic/gloss i occlusion to dane liniowe, normal musi mieć typ Normal Map. Sprawdź ostrzeżenia. Niepoprawna mapa normal lub Normal Map w innym slocie zostaje pominięta; importery nie są modyfikowane. Materiał nie jest laboratoryjnym modelem właściwości fizycznych.
2. Zaznacz preset. Tools > Materials > Generate Selected. Unity zapisze niezależne pliki .mat, kopie presetów i scenę palety w Assets/GeneratedMaterials/GUID. Otwórz Palette.unity. Materiały są nieprzezroczyste: Glossy Opaque nie symuluje transparentnego szkła, a Wood Tone/Stone Tone bez tekstur to tylko próbki barwy i połysku.
3. Dopracuj własne materiały i oświetlenie w docelowej scenie. Materiały wspólne dla profili Draft i Film, które regulują jakość renderowania w projekcie. Nie powiela się materiałów między profilami.
4. Windows: `& $UnityExe -batchmode -quit -projectPath $ProjectPath -executeMethod MatPom.Materials.Editor.MaterialBuilder.GenerateFromCommandLine -logFile $LogPath`. Opcjonalnie `-materialPreset Assets/...asset`. Bez parametru powstaje sześć neutralnych swatchy; edytor z grafiką i URP, ścieżka w logu. Nie uruchamiaj podczas Play Mode.

Kolejne próby nie nadpisują scen. Przerwany przebieg może zostawić niekompletny odrębny katalog. Odbiór: czysty import Unity, testy EditMode, scena palety i ręczna kontrola materiałów, map, oświetlenia i wyglądu na GPU. NOT_RUN.
