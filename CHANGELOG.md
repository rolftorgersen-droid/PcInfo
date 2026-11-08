# Ändringslogg

Alla viktiga ändringar i PcInfo. Versionsnumret ändras i `Directory.Build.props`.

## [1.1.0] – 2026-11-08

- **Nytt**: **automatiska uppdateringar**, samma lösning som i CaptureScreen och Looper2. PcInfo letar efter en ny version när programmet startar och därefter var tolfte timme. Finns en ny version visas en rad överst i fönstret med *Installera nu*, *Nyheter*, *Senare* och *Hoppa över*. *Installera nu* laddar ner installationsfilen, installerar den tyst och startar programmet igen.
- **Nytt**: nedladdningssida på **rolfit.se/program/pcinfo**. Varje ny version läggs upp där automatiskt.
- **Nytt**: under *Om PcInfo → Uppdateringar* kan kontrollen stängas av, och *Sök efter uppdatering nu* letar direkt.
- **Förbättrat**: bedömningen av Windows-versionen följer Microsofts livscykel per version och utgåva. Windows 11 24H2 Home/Pro (support slut 13 oktober 2026) och 23H2 visas nu som utan säkerhetsuppdateringar, och *Dator & Windows* visar hur länge versionen får uppdateringar. Windows Server och Windows 10 LTSC larmas inte längre felaktigt som "Windows 10 utan support".
- **Förbättrat**: installationsprogrammet installerar för den egna användaren utan administratörsrättigheter (det går fortfarande att välja alla användare). En befintlig installation uppdateras på samma ställe.
- **Rättat**: grafikminnet lästes från `ControlSet001` i registret i stället för den aktiva kontrolluppsättningen.
- **Bygget**: filerna läggs upp på rolfit.se automatiskt. Ett gammalt bygge som körs om publicerar aldrig en äldre version, och varje bygge visar en sammanfattning med version och vad som publicerades.

## [1.0.1] – 2026-10-26

- **Nytt**: installationsprogram (`PcInfo-Setup-1.0.1.exe`) gjort med Inno Setup. Installerar i Program Files, skapar genväg i Startmenyn (valfritt på skrivbordet) och syns under *Appar* i Windows för avinstallation.
- **Nytt**: programmet publiceras som fristående exe – .NET behöver inte vara installerat.
- **Nytt**: varje ny version på `main` blir automatiskt en release på GitHub med installationsfilen.

## [1.0.0] – 2026-10-26

Första versionen.

- **Översikt**: hälsopoäng 0–100, antal problem/varningar/tips/styrkor, sammanfattning av dator, Windows, processor, grafik, minne och lagring samt de viktigaste förbättringarna.
- **Analys & tips**: regler som hittar svagheter och ger konkreta åtgärder – t.ex. Windows 10 utan support, systemdisk på HDD, för lite RAM, minne i enkelkanal eller under märkhastighet, nästan full disk, gamla drivrutiner/BIOS, avstängt virusskydd/brandvägg/UAC/Secure Boot, saknad TPM, väntande omstart, många autostartprogram och slitet batteri.
- **Processor**: modell, kärnor/trådar, frekvens, cache, belastning, virtualisering.
- **Grafik**: grafikkort med korrekt minnesstorlek (via registret), drivrutin och datum, upplösning, uppdateringsfrekvens och anslutna skärmar.
- **Minne**: total/använt, platser, max som stöds samt varje modul med tillverkare, artikelnummer, typ och hastighet.
- **Lagring**: fysiska diskar (typ, anslutning, hälsa, temperatur/slitage med admin) och enheter med ledigt utrymme.
- **Dator & Windows**: version/build, aktivering, senaste uppdatering, drifttid, energischema, moderkort, BIOS/UEFI, Secure Boot och autostartprogram.
- **Säkerhet**: virusskydd, Defender, brandvägg, UAC, TPM och BitLocker.
- **Nätverk** och **Batteri** (bärbara datorer: laddning och batterihälsa).
- **Rapport**: spara som PDF (QuestPDF) eller Word (.docx), eller kopiera som text.
- Mörkt tema, egen ikon och logga, versionsnummer i titelrad, sidomeny och Om-sidan. Automatiskt bygge med GitHub Actions.
