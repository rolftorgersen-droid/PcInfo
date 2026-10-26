<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="src/PcInfo/Assets/Logo.png" />
    <img src="src/PcInfo/Assets/Logo-light.png" width="460" alt="PcInfo" />
  </picture>
</p>

<p align="center"><b>Version 1.0.1</b> · WPF · .NET 10 · Windows 10/11</p>

PcInfo samlar in information om datorn det körs på – processor, grafikkort, minne, lagring, Windows-version, säkerhet med mera – och analyserar resultatet. Programmet pekar ut svagheter och ger konkreta tips på förbättringar. Allt kan sparas som en rapport i **PDF** eller **Word**.

## Funktioner

| Flik | Vad den visar |
|---|---|
| **Översikt** | Hälsopoäng 0–100, sammanfattning av datorn och de viktigaste förbättringarna. |
| **Analys & tips** | Alla fynd sorterade efter allvarlighet (allvarligt, varning, tips, styrka) med förslag på åtgärd. |
| **Processor** | Modell, kärnor/trådar, klockfrekvens, cache, belastning och virtualisering. |
| **Grafik** | Grafikkort, grafikminne, drivrutin och datum, upplösning och skärmar. |
| **Minne** | Totalt/använt, minnesplatser och varje modul (tillverkare, typ, hastighet). |
| **Lagring** | Diskar (SSD/HDD/NVMe, hälsa, temperatur, slitage) och ledigt utrymme per enhet. |
| **Batteri** | Laddning och batterihälsa (visas bara på bärbara datorer). |
| **Dator & Windows** | Windows-version och build, aktivering, uppdateringar, drifttid, moderkort, BIOS/UEFI, autostart. |
| **Säkerhet** | Virusskydd, brandvägg, UAC, TPM, Secure Boot och BitLocker. |
| **Nätverk** | Aktiva nätverkskort med adresser och länkhastighet. |
| **Spara rapport** | Spara som PDF eller Word, eller kopiera som text. |

### Exempel på vad analysen hittar

- Windows 10 (supporten upphörde oktober 2025) eller en äldre Windows 11-version
- Windows installerat på en mekanisk hårddisk
- För lite RAM, minne i enkelkanal eller minne som körs under märkhastighet (XMP/EXPO av)
- Nästan full systemdisk, disk med dålig hälsa eller sliten SSD
- Saknad eller gammal grafikdrivrutin, gammalt BIOS
- Avstängt virusskydd, brandvägg, UAC eller Secure Boot, saknad TPM, okrypterad bärbar dator
- Väntande omstart, inga uppdateringar på länge, många autostartprogram
- Slitet batteri

## Installera

Ladda ned **PcInfo-Setup-x.y.z.exe** från [Releases](https://github.com/rolftorgersen-droid/PcInfo/releases/latest) och kör den. Inget mer behövs – .NET följer med.

Windows SmartScreen kan varna eftersom filen inte är kodsignerad: klicka **Mer info › Kör ändå**.

## Kom igång (utveckling)

1. Installera **Visual Studio 2022 (17.14+) eller 2026** med arbetsbelastningen *.NET desktop development* och **.NET 10 SDK**.
2. Klona repot och öppna `PcInfo.slnx`.
3. Tryck **F5**. NuGet-paketen hämtas automatiskt första gången.

Programmet körs utan administratörsrättigheter. Vissa uppgifter (disktemperatur, SSD-slitage och exakt BitLocker-status) kräver admin – använd knappen **Starta som administratör** på översikten.

## Versionsnummer

Versionen ställs in på **ett** ställe: `VersionPrefix` i [`Directory.Build.props`](Directory.Build.props).
Den visas automatiskt i fönstertiteln, i sidomenyn, på sidan *Om PcInfo* och i rapporterna. Ändringar noteras i [`CHANGELOG.md`](CHANGELOG.md).

## Projektstruktur

```
src/PcInfo/
├── Assets/          Ikon och logga
├── Controls/        ScoreRing (hälsopoängen)
├── Export/          PDF (QuestPDF), Word (Open XML) och text
├── Infrastructure/  WMI, Win32/register, formatering, hjälpklasser
├── Models/          Rådata och rapportmodell
├── Services/        Insamling, analys och rapportbyggare
├── Themes/          Mörkt tema
└── Views/           Översikt, analys, en generisk sektionsvy, rapport, om
```

## Bygge och release

Varje push till `main` byggs automatiskt av GitHub Actions, som också skapar installationsfilen med [Inno Setup](https://jrsoftware.org/isinfo.php) (`installer/PcInfo.iss`).

**Ny release:** höj `VersionPrefix` i `Directory.Build.props`, skriv i `CHANGELOG.md` och pusha. Då skapas automatiskt en release `vX.Y.Z` med installationsfilen. Pushar du utan att höja versionen ersätts installationsfilen i den befintliga releasen.

## Licenser

- [QuestPDF](https://www.questpdf.com/) – Community-licens (gratis för privatpersoner och företag under 1 MUSD i omsättning).
- [Open XML SDK](https://github.com/dotnet/Open-XML-SDK) – MIT.
- System.Management – MIT.
