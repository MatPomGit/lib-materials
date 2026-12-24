# Testy

CI: Python unittest, walidacja metadanych i dokumentacji. Unity EditMode: błędne wartości i nietrwałe mapy, ostrzeżenia importu bez modyfikacji źródła, nieprzezroczyste właściwości materiału oraz dwukrotna generacja palety: różne katalogi, sześć par plików, identyczne piksele i poprawne referencje. Dodaj com.matpom.materials do testables manifestu odbiorcy i uruchom Test Runner w URP. Import, zapis bazowych palet i testy ReferenceIntake potwierdzono w Linux; odbiór Windows/GPU i kontrola wizualna NOT_RUN; brak URP nie stanowi zaliczenia testu materiału.

Bazowy test konsumenta: 8/8 EditMode PASS na Unity 6000.7.1f1 (Linux/llvmpipe). Docelowy Windows/GPU i odbiór wydania: NOT_RUN. [Log CI Studio](https://github.com/MatPomGit/unity-studio/actions/runs/51492852111).
