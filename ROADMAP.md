# ROADMAP

Plan pierwszego stabilnego wydania, 2026-12-24. Stan źródła: UPM 0.2.0, Unity 6000.7.1f1. Wspólne materiały artystyczne URP Lit i legalne tekstury, bez modyfikacji oryginalnych shaderów. Studio i pozostałe pakiety używają referencji.

Potwierdzono 8/8 testów EditMode w konsumenckim CI Studio na Linux/llvmpipe; wskazany pin 9a6f19d ma identyczne drzewo jak sprawdzony main. Odbiór Windows/GPU nie jest potwierdzony. Nie oznacza to wydania.

Kryteria realizuj w kolejności; zadania w Issues, wydania w Milestones. Oznacz [x] wyłącznie po potwierdzeniu i podaj dowód. Postęp: `python scripts/roadmap_progress.py`. [Wspólny plan Studio](https://github.com/MatPomGit/unity-studio/blob/main/ROADMAP.md). Bez duplikowania API ani zbędnych zależności.

## M0 Koncepcja

- [x] M0.1 Cel, odbiorca i granice pakietu opisane w README i architekturze. | evidence: https://github.com/MatPomGit/lib-materials/commit/0fe23b753747bb87e2b8c6f32d6e5aac75de067a
- [ ] M0.2 MVP: lokalna paleta drewna, kamienia, metalu, ceramiki i materiałów mat/połysk oraz bezpieczny import map.

## M1 Architektura

- [x] M1.1 Bramki statyczne scaffold, budżety dokumentacji i regresje Pythona ukończone na bazowym SHA. | evidence: https://github.com/MatPomGit/lib-materials/actions/runs/51491688257
- [ ] M1.2 Utrzymaj MaterialPreset/MaterialBuilder/ReferencePaletteIntake; jawne mapy sRGB/linear, kanały i kopie importera.

## M2 MVP

- [ ] M2.1 W Windows wygeneruj domyślną paletę i paletę demonstracyjną, sprawdź render wszystkich swatchy i brak zmiany źródłowych map.
- [ ] M2.2 Zaimportuj własny neutralny komplet map base/normal/metallic/AO; zweryfikuj przestrzeń barw, kanały, mipmapy i ostrzeżenia dla złego importera.

## M3 Implementacja

- [x] M3.1 Bazowy zestaw 8 testów Unity EditMode przechodzi w konsumenckim CI na Linux/llvmpipe. | evidence: https://github.com/MatPomGit/unity-studio/actions/runs/51492852111
- [ ] M3.2 Dodaj kontrolowane biblioteczne warianty powierzchni: drewno, kamień, beton, malowany metal, roślinność i tkanina; korzystaj z istniejącego URP Lit.
- [ ] M3.3 Rozwiń porównanie na identycznej scenie oświetleniowej, czytelną paletę i mapy; wybór rozdzielczości 1K/2K/4K tylko w kopiach za zgodą.

## M4 Walidacja

- [ ] M4.1 Zweryfikuj neutralną paletę w Studio w bliskim i dalszym kadrze, przy dziennym i miękkim sztucznym świetle; brak brakujących lub różowych materiałów.
- [ ] M4.2 Zmierz VRAM i czas klatki; sprawdź źródłowe prawa i duplikaty po hashu, nie kopiuj zewnętrznych shaderów, nie publikuj prywatnych tekstur.
- [ ] M4.3 Sprawdź zależności, licencje i pochodzenie zasobów. Zachowaj dane prywatne lokalnie.

## M5 Użyteczność

- [ ] M5.1 Paleta jest dostępna w Studio przez istniejący panel. Materiał przypisuje się do rekwizytu oraz krajobrazu bez pisania kodu.
- [ ] M5.2 Udokumentuj import legalnych map, dobór profilu i sposób przywrócenia źródłowego wyglądu; brak nadpisania własnych scen.

## M6 Stabilizacja

- [ ] M6.1 Sprawdź stabilność publicznego API, SemVer, migrację danych i kompatybilność przypiętego konsumenta; bez zmian historycznych snapshotów.
- [ ] M6.2 Zamknij rzeczywiste regresje, przeprowadź niezależny review i potwierdź dokładny HEAD.

## M7 Wydanie stabilne

- [ ] M7.1 Po osobnej autoryzacji przygotuj wersję stabilną z identyfikowalnym artefaktem i sumą kontrolną.
- [ ] M7.2 Czysta instalacja pakietu i odbiór docelowej sceny Studio po przypięciu nowej wersji przechodzą.

## Kierunek po MVP

Ewentualne szkło, dodatkowe shadery i bardziej złożone materiały dopiero po realnej potrzebie artystycznej i pozytywnym porównaniu jakości/czasu. Nie zastępuj URP Lit bez dowodu.

Publikacja tylko po odbiorze M6, prawach do dystrybucji i zgodzie właściciela.
