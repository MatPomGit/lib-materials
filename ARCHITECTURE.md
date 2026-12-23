# Architektura

Jeden moduł Editor w pakiecie Packages/com.matpom.materials. MaterialPreset przechowuje wygląd oraz jawne referencje do tekstur. MaterialBuilder waliduje zakresy, odczytuje importer, tworzy nieprzezroczysty URP Lit w metalicznym workflow i odrębną scenę palety. Kopie presetów i pliki materiału pozostają osobne od źródeł. Materiał współdzielony dla jakości Draft/LookDev/Film/Photo; to projekt odbiorcy wybiera ustawienia renderera. Brak runtime, modeli fizycznych i pobierania danych. [API](docs/contracts.md) · [testy](docs/testing.md).
