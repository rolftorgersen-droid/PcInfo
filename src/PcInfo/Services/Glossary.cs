namespace PcInfo.Services;

/// <summary>Ett ord och vad det betyder.</summary>
public sealed record GlossaryTerm(string Term, string Text);

/// <summary>
/// "Vad betyder det?" – korta förklaringar på vanlig svenska av orden som syns på varje sida.
/// Nyckeln är sidans nyckel (cpu, ram …), samma som i ReportBuilder.
/// </summary>
public static class Glossary
{
    private static readonly Dictionary<string, GlossaryTerm[]> Terms = new()
    {
        ["system"] =
        [
            new("Windows-version (t.ex. 24H2)", "Windows 11 får en ny version varje höst. Varje version får säkerhetsuppdateringar i två år (Home och Pro). Därefter måste datorn uppdateras till en nyare version via Windows Update."),
            new("Aktivering", "Visar att Windows-licensen är äkta. Utan aktivering fungerar Windows, men vissa inställningar är låsta och en vattenstämpel visas."),
            new("BIOS / UEFI", "Det lilla program i moderkortet som startar datorn innan Windows. UEFI är den moderna varianten; BIOS-läge är det gamla sättet och stöder inte Secure Boot."),
            new("Drifttid", "Hur länge datorn har varit igång sedan den senast startades om. Snabbstart gör att \"Stäng av\" inte räknas som omstart – välj Starta om ibland."),
            new("Blåskärm", "När Windows stöter på ett allvarligt fel stannar allt och en blå skärm visas. Enstaka kan bero på en tillfällig drivrutin, men flera tyder på ett problem med drivrutiner, minne eller hårdvara."),
        ],
        ["cpu"] =
        [
            new("Kärnor", "Processorn består av flera kärnor som arbetar samtidigt. Fler kärnor gör att fler saker kan pågå parallellt, t.ex. ett videosamtal medan en film exporteras."),
            new("Trådar", "Många processorer låter varje kärna arbeta med två uppgifter i taget (Hyper-Threading/SMT). Därför har de ofta dubbelt så många trådar som kärnor."),
            new("Klockfrekvens (GHz)", "Hur många arbetssteg varje kärna gör per sekund, i miljarder. Högre är snabbare, men bara inom samma generation – en ny processor på 3 GHz kan vara snabbare än en gammal på 4 GHz."),
            new("Cache (L2/L3)", "Ett litet, mycket snabbt minne inne i processorn för det den använder hela tiden. Mer cache gör att den behöver vänta mindre på arbetsminnet."),
            new("Belastning", "Hur mycket av processorns kraft som används just nu. Ligger den högt hela tiden utan att du gör något tungt, är det värt att se efter i Aktivitetshanteraren vad som tar kraften."),
            new("Virtualisering", "Låter datorn köra virtuella datorer (t.ex. Hyper-V, VirtualBox, Windows Sandbox och Android-appar). Slås på i BIOS/UEFI."),
        ],
        ["gpu"] =
        [
            new("Integrerad grafik", "Grafik inbyggd i processorn (Intel UHD/Iris, AMD Radeon Graphics). Räcker gott för kontorsarbete, film och enklare spel."),
            new("Separat grafikkort", "Ett eget grafikkort (NVIDIA GeForce, AMD Radeon RX) med eget minne. Behövs för krävande spel, 3D och tung videoredigering."),
            new("Grafikminne (VRAM)", "Grafikkortets eget minne för bilder och texturer. Integrerad grafik lånar i stället av datorns arbetsminne."),
            new("Drivrutin", "Programmet som låter Windows prata med grafikkortet. En gammal drivrutin kan ge sämre prestanda och fel i spel – uppdatera via Windows Update eller tillverkarens webbplats."),
            new("Upplösning och uppdateringsfrekvens", "Upplösningen (t.ex. 1920×1080) är hur många punkter skärmen har. Uppdateringsfrekvensen (Hz) är hur många gånger per sekund bilden ritas om – 120 Hz och mer känns mjukare."),
        ],
        ["ram"] =
        [
            new("Arbetsminne (RAM)", "Datorns korttidsminne för program som är igång. Räcker det inte flyttar Windows saker till disken, och då blir allt segt. 8 GB räcker till enkelt arbete, 16 GB är bra för de flesta."),
            new("Installerat och användbart minne", "En del av minnet reserveras för grafiken och hårdvaran, så 16 GB installerat blir ungefär 15,5 GB användbart. Det är normalt."),
            new("Enkelkanal och dubbelkanal", "Med två likadana minnesmoduler kan processorn läsa från båda samtidigt (dubbelkanal) – ungefär dubbelt så snabbt. Med en enda modul (enkelkanal) blir framför allt integrerad grafik märkbart långsammare."),
            new("MHz / MT/s", "Hur snabbt minnet arbetar. Minnet körs i den hastighet som moderkortet och processorn klarar; i BIOS kan XMP/EXPO slå på modulernas märkhastighet."),
            new("Minnesplatser", "Hur många platser för minnesmoduler moderkortet har. Lediga platser gör det lätt och billigt att bygga ut."),
        ],
        ["storage"] =
        [
            new("HDD (mekanisk hårddisk)", "En snurrande skiva med en läsarm. Billig och rymlig men långsam – Windows på en HDD gör att datorn startar och öppnar program flera gånger långsammare."),
            new("SSD", "Lagring på minneskretsar utan rörliga delar. Många gånger snabbare än en HDD, tyst och tål stötar. Det enskilt bästa sättet att få en gammal dator att kännas ny."),
            new("NVMe", "En SSD som ansluts direkt till processorn (M.2-kortplats). Ungefär 5–10 gånger snabbare än en vanlig SATA-SSD."),
            new("Diskens hälsa (SMART)", "Disken håller själv koll på fel och slitage. Rapporterar den problem bör du säkerhetskopiera direkt och byta disk."),
            new("Slitage", "En SSD klarar ett visst antal skrivningar. Slitaget visar hur mycket av livslängden som är använd – de flesta håller många år vid vanlig användning."),
            new("Ledigt utrymme", "Windows behöver plats för uppdateringar och tillfälliga filer. Håll minst 10–15 % av systemdisken ledig."),
        ],
        ["security"] =
        [
            new("Virusskydd och realtidsskydd", "Virusskyddet (t.ex. Microsoft Defender) kontrollerar filer när de öppnas eller laddas ner. Realtidsskyddet är den delen – den ska alltid vara på."),
            new("Brandvägg", "Bestämmer vilka anslutningar utifrån som får nå datorn. Ska vara på, särskilt i offentliga nätverk som på kaféer."),
            new("UAC (Användarkontokontroll)", "Rutan som frågar \"Vill du tillåta att appen gör ändringar?\". Den hindrar program från att ändra Windows i smyg."),
            new("TPM", "Ett säkerhetschip som förvarar krypteringsnycklar så att de inte kan stjälas. Windows 11 kräver TPM 2.0."),
            new("Secure Boot", "Kontrollerar att bara godkänd programvara startar innan Windows, så att skadlig kod inte kan gömma sig i startprocessen. Kräver UEFI-läge."),
            new("BitLocker / Enhetskryptering", "Krypterar hela disken. Blir datorn stulen kan ingen läsa filerna utan ditt lösenord. Spara återställningsnyckeln (finns i ditt Microsoft-konto)."),
            new("Minnesintegritet (Kärnisolering)", "Skyddar Windows kärna genom att köra den i en avskild del av minnet, så att skadliga drivrutiner inte kan ta över."),
        ],
        ["network"] =
        [
            new("IP-adress", "Datorns adress i nätverket, t.ex. 192.168.1.20. Den delas oftast ut automatiskt av routern (DHCP)."),
            new("Standardgateway", "Routern – vägen ut till internet. Alla adresser som inte finns i det egna nätet skickas dit."),
            new("DNS", "Översätter namn som rolfit.se till IP-adresser. Fungerar inte DNS går inga webbsidor att öppna, fast internet i sig fungerar."),
            new("MAC-adress", "Nätverkskortets fasta hårdvaruadress. Används inne i det lokala nätet, t.ex. för att routern ska känna igen datorn."),
            new("Länkhastighet", "Hur snabbt nätverkskortet är anslutet till routern, t.ex. 1 Gbit/s. 100 Mbit/s på en kabel tyder oftast på en gammal eller skadad kabel."),
        ],
        ["battery"] =
        [
            new("Designkapacitet", "Hur mycket energi batteriet rymde när det var nytt (mWh)."),
            new("Full laddningskapacitet", "Hur mycket det rymmer i dag. Skillnaden mot designkapaciteten är slitaget – under ungefär 60 % märks det tydligt på hur länge datorn räcker."),
            new("Laddningscykler", "En cykel är en full uppladdning (t.ex. två gånger 50 %). De flesta batterier är byggda för 300–1000 cykler."),
        ],
    };

    public static IReadOnlyList<GlossaryTerm> For(string key) => Terms.TryGetValue(key, out var t) ? t : [];
}
