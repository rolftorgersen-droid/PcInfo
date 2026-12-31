# Ändringslogg

Alla viktiga ändringar i PcInfo. Versionsnumret ändras i `Directory.Build.props`.

## [1.5.1] – 2026-12-31

- **Rättat**: på engelska fick menyvalet *Computer & Windows* inte plats i menyn. Det heter nu *PC & Windows*.

## [1.5.0] – 2026-12-30

- **Nytt**: **PcInfo på engelska.** Välj *Svenska* eller *English* under *Om PcInfo → Språk*. Allt följer med: sidorna, analysen och tipsen, ordförklaringarna och rapporterna i PDF, Word och text. Första gången väljs språket efter Windows.
- **Nytt**: installationsprogrammet och nedladdningssidan finns också på engelska.

## [1.4.1] – 2026-12-25

- **Rättat**: beskrivningen på GitHub (README) stämmer nu med hur programmet byggs och släpps. Programmet fungerar som tidigare.

## [1.4.0] – 2026-12-20

- **Nytt**: **knappar som tar dig till rätt ställe.** Tipsen under *Analys & tips* har en knapp som öppnar rätt inställning i Windows – t.ex. *Öppna Windows Update* när en omstart krävs, *Öppna Lagring* när disken är nästan full, *Öppna Windows säkerhet*, *Öppna Enhetshanteraren* och *Öppna Autostart*. PcInfo ändrar ingenting själv.
- **Nytt**: **jämför med förra gången.** Översikten visar vad som har hänt sedan förra kontrollen: betyget före och efter, vad som har åtgärdats och vad som är nytt. Bara betyg och rubriker sparas, högst 30 kontroller per dator.
- **Nytt**: **Vad betyder det?** på varje sida förklarar orden på vanlig svenska – t.ex. kärnor och trådar, enkel- och dubbelkanal, HDD, SSD och NVMe, TPM, Secure Boot och BitLocker.

## [1.3.0] – 2026-12-19

- **Nytt**: nytt utseende, **Mjuk**: ljus pastellbakgrund, halvgenomskinliga kort med mjuk skugga och rundade hörn, och lila markering för vald sida och huvudknappar. Sidomenyn svävar som en rundad panel.
- **Nytt**: nyckeltalen i översikten ligger i pastellrutor: allvarliga problem i rosa, varningar i aprikos, tips i lila och styrkor i grönt. Klickbara kort lyfter mjukt när du för musen över dem, och sidorna glider in när du byter sida.
- **Nytt**: under *Om PcInfo → Utseende* väljer du **Mjuk (ljus)** eller **Mörk**. Programmet startar om när du byter. Mjuk är standard, och det mörka utseendet är som tidigare.

## [1.2.0] – 2026-12-10

- **Nytt**: kontroll av **blåskärmar** och **oväntade avstängningar** de senaste 30 dagarna, med tips om vad som kan ligga bakom. Visas under *Dator & Windows › Stabilitet*.
- **Nytt**: **enheter med problem** – samma som de gula trianglarna i Enhetshanteraren – visas med orsaken i klartext (t.ex. "Drivrutin saknas") och ger en varning. Enheter du själv har inaktiverat räknas inte som fel.
- **Nytt**: **Minnesintegritet (Kärnisolering)** visas under *Säkerhet*, med tips om hur den slås på om den är avstängd.
- **Förbättrat**: processorbelastningen mäts under en sekund innan insamlingen börjar och utan PcInfo själv. Tidigare kunde en tillfällig topp ge ett felaktigt "Hög processorbelastning".

## [1.1.1] – 2026-12-08

- **Rättat**: en dator med 16 GB RAM fick tipset "Överväg 16 GB", eftersom Windows bara kan använda ungefär 15,5 GB av det installerade minnet. Nu bedöms det installerade minnet (summan av minnesmodulerna).
- **Förbättrat**: sidan *Minne* visar både *Installerat* och *Användbart* minne, och översikten visar det installerade minnet.

## [1.1.0] – 2026-11-08

- **Nytt**: **automatiska uppdateringar**, samma lösning som i CaptureScreen och Looper2. PcInfo letar efter en ny version när programmet startar och därefter var tolfte timme. Finns en ny version visas en rad överst i fönstret med *Installera nu*, *Nyheter*, *Senare* och *Hoppa över*. *Installera nu* laddar ner installationsfilen, installerar den tyst och startar programmet igen.
- **Nytt**: nedladdningssida på **rolfit.se/program/pcinfo**. Varje ny version läggs upp där automatiskt.
- **Nytt**: under *Om PcInfo → Uppdateringar* kan kontrollen stängas av, och *Sök efter uppdatering nu* letar direkt.
- **Förbättrat**: bedömningen av Windows-versionen följer Microsofts livscykel per version och utgåva. Windows 11 24H2 Home/Pro (support slut 13 oktober 2026) och 23H2 visas nu som utan säkerhetsuppdateringar, och *Dator & Windows* visar hur länge versionen får uppdateringar. Windows Server och Windows 10 LTSC larmas inte längre felaktigt som "Windows 10 utan support".
- **Förbättrat**: installationsprogrammet installerar för den egna användaren utan administratörsrättigheter (det går fortfarande att välja alla användare). En befintlig installation uppdateras på samma ställe.
- **Förbättrat**: *Senaste uppdatering* läses från Windows Update-historiken i stället för listan över snabbkorrigeringar. Den är snabbare och mer komplett, så "Inga uppdateringar på länge" larmar inte längre i onödan. Defenders definitioner räknas inte, eftersom de kommer varje dag även när Windows själv inte uppdateras. Den gamla metoden används fortfarande som reserv.
- **Förbättrat**: autostart räknar inte samma program två gånger när det finns både i registret och i Autostart-mappen. Program som körs en gång vid nästa inloggning (*RunOnce*) visas, och schemalagda uppgifter som startar vid inloggning eller uppstart visas i en egen grupp. De räknas inte in i varningen för många autostartprogram, eftersom Aktivitetshanteraren inte visar dem.
- **Förbättrat**: om insamlingen misslyckas visas ett tydligt meddelande med möjlighet att försöka igen, i stället för ett allmänt fel och en tom översikt.
- **Förbättrat**: *Spara PDF/Word* öppnar mappen där du sparade senast.
- **Rättat**: en disk med okänd hälsostatus visades som "Frisk" i grönt, och vissa okända värden gav felaktigt larmet "Disken rapporterar problem". Nu visas okänd status neutralt, *Varning* ger en varning och *Ej frisk* eller förutspått SMART-fel ger ett allvarligt larm.
- **Rättat**: grafikminnet lästes från `ControlSet001` i registret i stället för den aktiva kontrolluppsättningen.
- **Bygget**: NuGet-paketen är låsta till exakta versioner (QuestPDF 2025.12.4, Open XML SDK 3.5.1, System.Management 10.0.14), så att varje bygge blir likadant.
- **Bygget**: programmet och installationsfilen kodsigneras automatiskt om hemligheterna `SIGN_PFX_BASE64` och `SIGN_PFX_PASSWORD` finns.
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
