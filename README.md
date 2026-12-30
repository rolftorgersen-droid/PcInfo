<p align="center">
  <picture>
    <source media="(prefers-color-scheme: dark)" srcset="src/PcInfo/Assets/Logo.png" />
    <img src="src/PcInfo/Assets/Logo-light.png" width="460" alt="PcInfo" />
  </picture>
</p>

<p align="center"><b>Version 1.5.0</b> · WPF · .NET 10 · Windows 10/11</p>

PcInfo samlar in information om datorn det körs på – processor, grafikkort, minne, lagring, Windows-version, säkerhet med mera – och analyserar resultatet. Programmet pekar ut svagheter och ger konkreta tips på förbättringar. Allt kan sparas som en rapport i **PDF** eller **Word**.

## Funktioner

| Flik | Vad den visar |
|---|---|
| **Översikt** | Hälsopoäng 0–100, sammanfattning av datorn, de viktigaste förbättringarna och vad som har ändrats sedan förra kontrollen. |
| **Analys & tips** | Alla fynd sorterade efter allvarlighet (allvarligt, varning, tips, styrka) med förslag på åtgärd och en knapp som öppnar rätt inställning i Windows. |
| **Processor** | Modell, kärnor/trådar, klockfrekvens, cache, belastning och virtualisering. |
| **Grafik** | Grafikkort, grafikminne, drivrutin och datum, upplösning och skärmar. |
| **Minne** | Totalt/använt, minnesplatser och varje modul (tillverkare, typ, hastighet). |
| **Lagring** | Diskar (SSD/HDD/NVMe, hälsa, temperatur, slitage) och ledigt utrymme per enhet. |
| **Batteri** | Laddning och batterihälsa (visas bara på bärbara datorer). |
| **Dator & Windows** | Windows-version och build, aktivering, uppdateringar, drifttid, moderkort, BIOS/UEFI, autostart. |
| **Säkerhet** | Virusskydd, brandvägg, UAC, TPM, Secure Boot och BitLocker. |
| **Nätverk** | Aktiva nätverkskort med adresser och länkhastighet. |
| **Om PcInfo** | Språk (svenska eller engelska), utseende och uppdateringar. |
| *Alla sidor* | **Vad betyder det?** förklarar orden på sidan på vanlig svenska. |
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

Ladda ned **PcInfo-Setup-x.y.z.exe** från **[rolfit.se/program/pcinfo](https://rolfit.se/program/pcinfo/)** (eller från [Releases](https://github.com/rolftorgersen-droid/PcInfo/releases/latest)) och kör den. Inget mer behövs – .NET följer med, och inga administratörsrättigheter krävs.

Från version 1.1.0 uppdaterar PcInfo sig själv: när en ny version finns visas en rad överst i fönstret med **Installera nu**. Kontrollen kan stängas av under *Om PcInfo → Uppdateringar*.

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
├── Services/        Insamling, analys, rapportbyggare, inställningar och uppdateringar
├── Themes/          Mörkt tema
└── Views/           Översikt, analys, en generisk sektionsvy, rapport, om
installer/            Inno Setup-skript för installationsfilen
web/                  Nedladdningssidan på rolfit.se (mall + byggskript)
```

## Bygge och release

Bygget i GitHub Actions körs **bara vid släpp**: när en commit på `main` har `[släpp]` i meddelandet. Vanliga ändringar kontrolleras automatiskt (arbetsflödet *Kontroll*) men publiceras inte. Bygget skapar också installationsfilen med [Inno Setup](https://jrsoftware.org/isinfo.php) (`installer/PcInfo.iss`).

**Ny release:** höj `VersionPrefix` i `Directory.Build.props`, skriv ett avsnitt `## [X.Y.Z] – ÅÅÅÅ-MM-DD` i `CHANGELOG.md` och pusha till `main` med `[släpp]` i commit-meddelandet. Då händer automatiskt (samma upplägg som CaptureScreen och Looper2):

1. En release `vX.Y.Z` skapas med installationsfilen. Ändringarna ur `CHANGELOG.md` blir releasens text.
2. `web/build_page.py` bygger nedladdningssidan (`index.html`), `version.json` och ikonen.
3. Filerna laddas upp med FTPS till **rolfit.se/program/pcinfo/** – installationsfilen först och `version.json` sist, så att ingen dator ser en version som inte finns ännu.
4. Kortet på programsidan **rolfit.se/program/** läggs till eller uppdateras. Bygget hämtar sidan från servern, sätter in kortet i bokstavsordning (text och ikon från [`web/card.json`](web/card.json), skript [`web/program_card.py`](web/program_card.py)) och laddar upp den igen. Andra programs kort lämnas orörda, och sidan före och efter sparas som byggfil i 7 dagar.
5. Programmet hittar den nya versionen via `https://rolfit.se/program/pcinfo/version.json` (reserv: senaste releasen på GitHub).

**Kodsignering (valfritt):** lägg certifikatet som hemligheter, så signeras `PcInfo.exe` och installationsfilen vid varje bygge och SmartScreen slutar varna när certifikatet har fått rykte. Hemligheterna är `SIGN_PFX_BASE64` (pfx-filen kodad i Base64, t.ex. `[Convert]::ToBase64String([IO.File]::ReadAllBytes("cert.pfx"))`) och `SIGN_PFX_PASSWORD`. Utan dem byggs allt osignerat som tidigare.

Släpper du utan att höja versionen ersätts filerna för den befintliga versionen. Ett gammalt bygge som körs om publicerar aldrig en äldre version.

FTP-uppgifterna ligger som hemligheter i repot (*Settings → Secrets and variables → Actions*): `ROLFIT_FTP_HOST`, `ROLFIT_FTP_USER` och `ROLFIT_FTP_PASSWORD`. Mappen på servern är `public_html/program/pcinfo` och kan ändras med variabeln `ROLFIT_FTP_DIR_PCINFO`. Saknas hemligheterna hoppas uppladdningen över och filerna finns i stället som `rolfit-pcinfo.zip` på releasen.

## Licens

PcInfo är fritt att använda, ändra och sprida enligt [MIT-licensen](LICENSE). © 2026 Rolf Torgersen.

Programmet använder dessa bibliotek, som har egna licenser:

- [QuestPDF](https://www.questpdf.com/) – Community-licens (gratis för privatpersoner och företag under 1 MUSD i omsättning).
- [Open XML SDK](https://github.com/dotnet/Open-XML-SDK) – MIT.
- System.Management – MIT.
