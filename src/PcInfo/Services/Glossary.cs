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
            new(L.T("Windows-version (t.ex. 24H2)", "Windows version (e.g. 24H2)"), L.T("Windows 11 får en ny version varje höst. Varje version får säkerhetsuppdateringar i två år (Home och Pro). Därefter måste datorn uppdateras till en nyare version via Windows Update.", "Windows 11 gets a new version every autumn. Each version receives security updates for two years (Home and Pro). After that, the computer must be updated to a newer version through Windows Update.")),
            new(L.T("Aktivering", "Activation"), L.T("Visar att Windows-licensen är äkta. Utan aktivering fungerar Windows, men vissa inställningar är låsta och en vattenstämpel visas.", "Shows that the Windows license is genuine. Windows works without activation, but some settings are locked and a watermark is shown.")),
            new("BIOS / UEFI", L.T("Det lilla program i moderkortet som startar datorn innan Windows. UEFI är den moderna varianten; BIOS-läge är det gamla sättet och stöder inte Secure Boot.", "The small program in the motherboard that starts the computer before Windows. UEFI is the modern version; BIOS mode is the old way and does not support Secure Boot.")),
            new(L.T("Drifttid", "Uptime"), L.T("Hur länge datorn har varit igång sedan den senast startades om. Snabbstart gör att \"Stäng av\" inte räknas som omstart – välj Starta om ibland.", "How long the computer has been running since it was last restarted. Because of Fast Startup, \"Shut down\" does not count as a restart – choose Restart now and then.")),
            new(L.T("Blåskärm", "Blue screen"), L.T("När Windows stöter på ett allvarligt fel stannar allt och en blå skärm visas. Enstaka kan bero på en tillfällig drivrutin, men flera tyder på ett problem med drivrutiner, minne eller hårdvara.", "When Windows runs into a serious error, everything stops and a blue screen appears. A single one can be caused by a temporary driver problem, but several point to a problem with drivers, memory or hardware.")),
        ],
        ["cpu"] =
        [
            new(L.T("Kärnor", "Cores"), L.T("Processorn består av flera kärnor som arbetar samtidigt. Fler kärnor gör att fler saker kan pågå parallellt, t.ex. ett videosamtal medan en film exporteras.", "The processor has several cores that work at the same time. More cores mean more things can happen in parallel, such as a video call while a film is being exported.")),
            new(L.T("Trådar", "Threads"), L.T("Många processorer låter varje kärna arbeta med två uppgifter i taget (Hyper-Threading/SMT). Därför har de ofta dubbelt så många trådar som kärnor.", "Many processors let each core work on two tasks at a time (Hyper-Threading/SMT). That is why they often have twice as many threads as cores.")),
            new(L.T("Klockfrekvens (GHz)", "Clock speed (GHz)"), L.T("Hur många arbetssteg varje kärna gör per sekund, i miljarder. Högre är snabbare, men bara inom samma generation – en ny processor på 3 GHz kan vara snabbare än en gammal på 4 GHz.", "How many steps each core performs per second, in billions. Higher is faster, but only within the same generation – a new 3 GHz processor can be faster than an old one at 4 GHz.")),
            new("Cache (L2/L3)", L.T("Ett litet, mycket snabbt minne inne i processorn för det den använder hela tiden. Mer cache gör att den behöver vänta mindre på arbetsminnet.", "A small, very fast memory inside the processor for the things it uses all the time. More cache means it spends less time waiting for the main memory.")),
            new(L.T("Belastning", "Load"), L.T("Hur mycket av processorns kraft som används just nu. Ligger den högt hela tiden utan att du gör något tungt, är det värt att se efter i Aktivitetshanteraren vad som tar kraften.", "How much of the processor's power is being used right now. If it stays high even though you are not doing anything demanding, check Task Manager to see what is using it.")),
            new(L.T("Virtualisering", "Virtualization"), L.T("Låter datorn köra virtuella datorer (t.ex. Hyper-V, VirtualBox, Windows Sandbox och Android-appar). Slås på i BIOS/UEFI.", "Lets the computer run virtual machines (e.g. Hyper-V, VirtualBox, Windows Sandbox and Android apps). Turned on in BIOS/UEFI.")),
        ],
        ["gpu"] =
        [
            new(L.T("Integrerad grafik", "Integrated graphics"), L.T("Grafik inbyggd i processorn (Intel UHD/Iris, AMD Radeon Graphics). Räcker gott för kontorsarbete, film och enklare spel.", "Graphics built into the processor (Intel UHD/Iris, AMD Radeon Graphics). Perfectly fine for office work, films and simple games.")),
            new(L.T("Separat grafikkort", "Dedicated graphics card"), L.T("Ett eget grafikkort (NVIDIA GeForce, AMD Radeon RX) med eget minne. Behövs för krävande spel, 3D och tung videoredigering.", "A separate graphics card (NVIDIA GeForce, AMD Radeon RX) with its own memory. Needed for demanding games, 3D and heavy video editing.")),
            new(L.T("Grafikminne (VRAM)", "Graphics memory (VRAM)"), L.T("Grafikkortets eget minne för bilder och texturer. Integrerad grafik lånar i stället av datorns arbetsminne.", "The graphics card's own memory for images and textures. Integrated graphics borrows from the computer's main memory instead.")),
            new(L.T("Drivrutin", "Driver"), L.T("Programmet som låter Windows prata med grafikkortet. En gammal drivrutin kan ge sämre prestanda och fel i spel – uppdatera via Windows Update eller tillverkarens webbplats.", "The software that lets Windows talk to the graphics card. An old driver can cause poorer performance and errors in games – update through Windows Update or the manufacturer's website.")),
            new(L.T("Upplösning och uppdateringsfrekvens", "Resolution and refresh rate"), L.T("Upplösningen (t.ex. 1920×1080) är hur många punkter skärmen har. Uppdateringsfrekvensen (Hz) är hur många gånger per sekund bilden ritas om – 120 Hz och mer känns mjukare.", "The resolution (e.g. 1920×1080) is how many pixels the display has. The refresh rate (Hz) is how many times per second the picture is redrawn – 120 Hz and above feels smoother.")),
        ],
        ["ram"] =
        [
            new(L.T("Arbetsminne (RAM)", "Memory (RAM)"), L.T("Datorns korttidsminne för program som är igång. Räcker det inte flyttar Windows saker till disken, och då blir allt segt. 8 GB räcker till enkelt arbete, 16 GB är bra för de flesta.", "The computer's short-term memory for programs that are running. If it runs out, Windows moves things to the disk and everything slows down. 8 GB is enough for simple tasks, 16 GB is good for most people.")),
            new(L.T("Installerat och användbart minne", "Installed and usable memory"), L.T("En del av minnet reserveras för grafiken och hårdvaran, så 16 GB installerat blir ungefär 15,5 GB användbart. Det är normalt.", "Part of the memory is reserved for graphics and hardware, so 16 GB installed becomes about 15.5 GB usable. This is normal.")),
            new(L.T("Enkelkanal och dubbelkanal", "Single channel and dual channel"), L.T("Med två likadana minnesmoduler kan processorn läsa från båda samtidigt (dubbelkanal) – ungefär dubbelt så snabbt. Med en enda modul (enkelkanal) blir framför allt integrerad grafik märkbart långsammare.", "With two identical memory modules, the processor can read from both at once (dual channel) – about twice as fast. With only one module (single channel), integrated graphics in particular becomes noticeably slower.")),
            new("MHz / MT/s", L.T("Hur snabbt minnet arbetar. Minnet körs i den hastighet som moderkortet och processorn klarar; i BIOS kan XMP/EXPO slå på modulernas märkhastighet.", "How fast the memory works. Memory runs at the speed the motherboard and processor can handle; in BIOS, XMP/EXPO can turn on the modules' rated speed.")),
            new(L.T("Minnesplatser", "Memory slots"), L.T("Hur många platser för minnesmoduler moderkortet har. Lediga platser gör det lätt och billigt att bygga ut.", "How many slots for memory modules the motherboard has. Free slots make it easy and cheap to add more.")),
        ],
        ["storage"] =
        [
            new(L.T("HDD (mekanisk hårddisk)", "HDD (mechanical hard drive)"), L.T("En snurrande skiva med en läsarm. Billig och rymlig men långsam – Windows på en HDD gör att datorn startar och öppnar program flera gånger långsammare.", "A spinning disk with a read arm. Cheap and roomy but slow – with Windows on an HDD, the computer starts and opens programs several times slower.")),
            new("SSD", L.T("Lagring på minneskretsar utan rörliga delar. Många gånger snabbare än en HDD, tyst och tål stötar. Det enskilt bästa sättet att få en gammal dator att kännas ny.", "Storage on memory chips with no moving parts. Many times faster than an HDD, silent and shock-resistant. The single best way to make an old computer feel new.")),
            new("NVMe", L.T("En SSD som ansluts direkt till processorn (M.2-kortplats). Ungefär 5–10 gånger snabbare än en vanlig SATA-SSD.", "An SSD connected directly to the processor (M.2 slot). About 5–10 times faster than an ordinary SATA SSD.")),
            new(L.T("Diskens hälsa (SMART)", "Disk health (SMART)"), L.T("Disken håller själv koll på fel och slitage. Rapporterar den problem bör du säkerhetskopiera direkt och byta disk.", "The disk keeps track of its own errors and wear. If it reports problems, back up your files right away and replace the disk.")),
            new(L.T("Slitage", "Wear"), L.T("En SSD klarar ett visst antal skrivningar. Slitaget visar hur mycket av livslängden som är använd – de flesta håller många år vid vanlig användning.", "An SSD can handle a certain number of writes. Wear shows how much of its lifespan has been used – most last for many years with normal use.")),
            new(L.T("Ledigt utrymme", "Free space"), L.T("Windows behöver plats för uppdateringar och tillfälliga filer. Håll minst 10–15 % av systemdisken ledig.", "Windows needs space for updates and temporary files. Keep at least 10–15% of the system disk free.")),
        ],
        ["security"] =
        [
            new(L.T("Virusskydd och realtidsskydd", "Antivirus and real-time protection"), L.T("Virusskyddet (t.ex. Microsoft Defender) kontrollerar filer när de öppnas eller laddas ner. Realtidsskyddet är den delen – den ska alltid vara på.", "The antivirus (e.g. Microsoft Defender) checks files when they are opened or downloaded. Real-time protection is the part that does this – it should always be on.")),
            new(L.T("Brandvägg", "Firewall"), L.T("Bestämmer vilka anslutningar utifrån som får nå datorn. Ska vara på, särskilt i offentliga nätverk som på kaféer.", "Decides which outside connections can reach the computer. It should be on, especially on public networks such as in cafés.")),
            new(L.T("UAC (Användarkontokontroll)", "UAC (User Account Control)"), L.T("Rutan som frågar \"Vill du tillåta att appen gör ändringar?\". Den hindrar program från att ändra Windows i smyg.", "The box that asks \"Do you want to allow this app to make changes?\". It stops programs from changing Windows behind your back.")),
            new("TPM", L.T("Ett säkerhetschip som förvarar krypteringsnycklar så att de inte kan stjälas. Windows 11 kräver TPM 2.0.", "A security chip that stores encryption keys so that they cannot be stolen. Windows 11 requires TPM 2.0.")),
            new("Secure Boot", L.T("Kontrollerar att bara godkänd programvara startar innan Windows, så att skadlig kod inte kan gömma sig i startprocessen. Kräver UEFI-läge.", "Checks that only approved software starts before Windows, so that malicious code cannot hide in the startup process. Requires UEFI mode.")),
            new(L.T("BitLocker / Enhetskryptering", "BitLocker / Device encryption"), L.T("Krypterar hela disken. Blir datorn stulen kan ingen läsa filerna utan ditt lösenord. Spara återställningsnyckeln (finns i ditt Microsoft-konto).", "Encrypts the whole disk. If the computer is stolen, nobody can read the files without your password. Save the recovery key (found in your Microsoft account).")),
            new(L.T("Minnesintegritet (Kärnisolering)", "Memory integrity (Core isolation)"), L.T("Skyddar Windows kärna genom att köra den i en avskild del av minnet, så att skadliga drivrutiner inte kan ta över.", "Protects the Windows kernel by running it in an isolated part of the memory, so that malicious drivers cannot take over.")),
        ],
        ["network"] =
        [
            new(L.T("IP-adress", "IP address"), L.T("Datorns adress i nätverket, t.ex. 192.168.1.20. Den delas oftast ut automatiskt av routern (DHCP).", "The computer's address on the network, e.g. 192.168.1.20. It is usually assigned automatically by the router (DHCP).")),
            new(L.T("Standardgateway", "Default gateway"), L.T("Routern – vägen ut till internet. Alla adresser som inte finns i det egna nätet skickas dit.", "The router – the way out to the internet. All addresses outside your own network are sent there.")),
            new("DNS", L.T("Översätter namn som rolfit.se till IP-adresser. Fungerar inte DNS går inga webbsidor att öppna, fast internet i sig fungerar.", "Translates names such as rolfit.se into IP addresses. If DNS does not work, no web pages open even though the internet itself is working.")),
            new(L.T("MAC-adress", "MAC address"), L.T("Nätverkskortets fasta hårdvaruadress. Används inne i det lokala nätet, t.ex. för att routern ska känna igen datorn.", "The network adapter's fixed hardware address. Used inside the local network, for example so that the router can recognize the computer.")),
            new(L.T("Länkhastighet", "Link speed"), L.T("Hur snabbt nätverkskortet är anslutet till routern, t.ex. 1 Gbit/s. 100 Mbit/s på en kabel tyder oftast på en gammal eller skadad kabel.", "How fast the network adapter is connected to the router, e.g. 1 Gbit/s. 100 Mbit/s on a cable usually points to an old or damaged cable.")),
        ],
        ["battery"] =
        [
            new(L.T("Designkapacitet", "Design capacity"), L.T("Hur mycket energi batteriet rymde när det var nytt (mWh).", "How much energy the battery held when it was new (mWh).")),
            new(L.T("Full laddningskapacitet", "Full charge capacity"), L.T("Hur mycket det rymmer i dag. Skillnaden mot designkapaciteten är slitaget – under ungefär 60 % märks det tydligt på hur länge datorn räcker.", "How much it holds today. The difference from the design capacity is the wear – below about 60%, the shorter battery life is clearly noticeable.")),
            new(L.T("Laddningscykler", "Charge cycles"), L.T("En cykel är en full uppladdning (t.ex. två gånger 50 %). De flesta batterier är byggda för 300–1000 cykler.", "One cycle is a full charge (e.g. 50% twice). Most batteries are built for 300–1000 cycles.")),
        ],
    };

    public static IReadOnlyList<GlossaryTerm> For(string key) => Terms.TryGetValue(key, out var t) ? t : [];
}
