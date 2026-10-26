# Ändringslogg

Alla viktiga ändringar i PcInfo. Versionsnumret ändras i `Directory.Build.props`.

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
