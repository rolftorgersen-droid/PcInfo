# PcInfo – instruktioner för Claude

PcInfo är ett WPF-program (.NET 10, Windows 10/11) av Rolf Torgersen. All text i programmet, i commits och i
dokumentation skrivs på **svenska**. Användaren skriver ofta från telefonen.

## Önskemål om ändringar: gör hela kedjan själv

Rolf har gett klartecken till att ändringar publiceras **utan förhandsgranskning**. När han ber om en ändring
eller ny funktion i programmet ska du göra allt nedan utan att fråga om lov för varje steg. Fråga bara om
önskemålet är oklart eller skulle ta bort/förändra befintlig funktion på ett sätt han kanske inte menar.

1. **Gör ändringen** i koden. Följ befintlig stil (se `src/PcInfo/`): svenska texter, feltålig insamling
   (fel ger tomma värden, aldrig krasch), mörkt tema i `Themes/Theme.xaml`.
2. **Höj versionen** i `Directory.Build.props` (`VersionPrefix`, enda stället versionen anges):
   rättningar → PATCH (1.1.0 → 1.1.1), nya funktioner → MINOR (1.1.0 → 1.2.0).
   Höj **alltid** – utan ny version når ändringen inte de installerade programmen.
3. **Skriv i `CHANGELOG.md`** ett nytt avsnitt överst: `## [X.Y.Z] – ÅÅÅÅ-MM-DD` med punkter som börjar med
   `**Nytt**:`, `**Förbättrat**:` eller `**Rättat**:`. Skriv för användaren, inte för utvecklare. Första punkten
   visas i programmets uppdateringsrad, och avsnittet blir text på nedladdningssidan och i releasen.
   Uppdatera även versionen i `README.md` (`<b>Version X.Y.Z</b>`).
4. **Commit, push och PR** mot `main`. Vänta tills arbetsflödet **Bygg** (Windows) är grönt på PR:en.
   Är det rött: läs loggen, rätta och pusha igen. Hoppa aldrig över eller stäng av kontroller.
5. **Merga PR:en** när bygget är grönt. Bygget på `main` publicerar då automatiskt:
   release `vX.Y.Z` på GitHub, installationsfil + nedladdningssida + `version.json` till
   `rolfit.se/program/pcinfo/` och kortet på `rolfit.se/program/`.
6. **Kontrollera** att `https://rolfit.se/program/pcinfo/version.json` visar den nya versionen (bygget tar
   några minuter efter merge). Svara sedan Rolf kort: vad som ändrades, ny version och länken
   https://rolfit.se/program/pcinfo/.

Säg ärligt att programmet inte har körts – det finns ingen Windows-dator i molnmiljön, så kontrollen är att
koden kompilerar och att installationsfilen byggs. Ett fel som bara syns vid körning rättas med en ny version.

## Bra att veta

- Uppdateringar i programmet: `Services/Updater.cs` läser `version.json` på rolfit.se (reserv: GitHub-release).
  Samma lösning som CaptureScreen och Looper2 – håll dem lika.
- Bygget och publiceringen: `.github/workflows/build.yml`. Ett skydd stoppar publicering av en äldre version.
  FTP-uppgifterna finns som hemligheter (`ROLFIT_FTP_HOST`, `ROLFIT_FTP_USER`, `ROLFIT_FTP_PASSWORD`).
- Nedladdningssidan: `web/template.html` + `web/build_page.py`. Kortet på programsidan: `web/card.json` +
  `web/program_card.py` (bygget hämtar sidan från servern och lägger in/uppdaterar kortet).
- Analysreglerna finns i `Services/Analyzer.cs`. Tabellen `Windows11Lifecycle` behöver fyllas på när Microsoft
  släpper en ny Windows 11-version.
- Paketversionerna i `PcInfo.csproj` är låsta med flit. Uppdatera dem bara medvetet.
- Byggfilernas lagringsutrymme på GitHub kan vara fullt – det stoppar inte publiceringen.
