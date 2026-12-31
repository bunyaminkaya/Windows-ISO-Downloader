using System.Runtime.InteropServices;
using System.Globalization;

namespace WindowsISODownloader;

internal sealed record HardwareSnapshot(string Cpu, int Cores, int ClockMhz, int DataWidth, long RamBytes, bool InstalledRamKnown,
    long DiskBytes, long FreeBytes, bool? TpmPresent, string TpmVersion, bool? TpmReady, string SecureBoot, string Firmware,
    int? ProcessorArchitecture = null, long SystemPartitionBytes = 0);
internal enum CheckState { Pass, Fail, Review, NotApplicable }
internal sealed record HardwareCheck(string Key, CheckState State, string Detail);
// Presentation model deliberately separates measured values, minimums and status.
internal sealed record HardwareTableRow(string Key, string Name, string Current, string Minimum, CheckState State, string StatusText)
{
    public string StatusKey => State.ToString();
}

internal sealed record CompatibilityCell(string Minimum, CheckState State, string StatusText)
{
    public string StatusKey => State.ToString();
}
internal sealed record HardwareComparisonRow(string Key, string Name, string Current,
    CompatibilityCell Windows10, CompatibilityCell Windows11, CompatibilityCell WindowsServer);

internal static class SystemCompatibility
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFirmwareType(out uint firmwareType);

    internal static async Task<HardwareSnapshot> ReadAsync()
    {
        const string script = """
            $cpus=@(); try {$cpus=@(Get-CimInstance Win32_Processor)} catch {}
            $ram=0L; $installed=$false; $disk=0L; $free=-1L; $partitionBytes=0L; $arch=$null
            if($cpus.Count -gt 0 -and $null -ne $cpus[0].Architecture){$arch=[int]$cpus[0].Architecture}
            try {
              $modules=@(Get-CimInstance Win32_PhysicalMemory)
              if($modules.Count -gt 0){$ram=[long](($modules | Measure-Object Capacity -Sum).Sum);$installed=$ram -gt 0}
            } catch {}
            if(-not $installed){try{$ram=[long](Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory}catch{}}
            try {
              $letter=$env:SystemDrive.TrimEnd(':')
              $partition=Get-Partition -DriveLetter $letter
              $partitionBytes=[long]$partition.Size
              $disk=[long](Get-Disk -Number $partition.DiskNumber).Size
              $free=[long](Get-Volume -DriveLetter $letter).SizeRemaining
            } catch {}
            if($partitionBytes -le 0 -or $free -lt 0){
              try {
                $volume=Get-CimInstance Win32_LogicalDisk -Filter ("DeviceID='"+$env:SystemDrive+"'")
                if($volume){if($partitionBytes -le 0){$partitionBytes=[long]$volume.Size};if($free -lt 0){$free=[long]$volume.FreeSpace}}
              } catch {}
            }
            $present=$null; $ready=$null; $tpmVersion=''
            try {$tpm=Get-Tpm; $present=[bool]$tpm.TpmPresent; $ready=[bool]$tpm.TpmReady} catch {}
            try {
              $tpmCim=Get-CimInstance -Namespace 'root\CIMV2\Security\MicrosoftTpm' -ClassName Win32_Tpm | Select-Object -First 1
              if($tpmCim){$tpmVersion=[string]$tpmCim.SpecVersion;$present=$true}
            } catch {}
            $secure='unknown';try{if(Confirm-SecureBootUEFI){$secure='enabled'}else{$secure='disabled'}}catch{}
            @{
              Cpu=($cpus.Name -join '; '); Cores=[int](($cpus | Measure-Object NumberOfCores -Sum).Sum);
              ClockMhz=[int](($cpus | Measure-Object MaxClockSpeed -Minimum).Minimum);
              DataWidth=[int](($cpus | Measure-Object DataWidth -Minimum).Minimum);
              RamBytes=$ram;InstalledRamKnown=$installed;DiskBytes=$disk;FreeBytes=$free;TpmPresent=$present;
              TpmVersion=$tpmVersion;TpmReady=$ready;SecureBoot=$secure;Firmware='unknown';ProcessorArchitecture=$arch;SystemPartitionBytes=$partitionBytes
            } | ConvertTo-Json -Compress
            """;
        var hardware = await WindowsToolProcess.JsonAsync<HardwareSnapshot>(script, timeoutSeconds: 90);
        var firmware = "unknown";
        try { if (GetFirmwareType(out uint type)) firmware = type == 2 ? "UEFI" : type == 1 ? "BIOS" : "unknown"; } catch { }
        return hardware with { Firmware = firmware };
    }
    internal static IReadOnlyList<HardwareCheck> Evaluate(HardwareSnapshot h)
    {
        const long GiB = 1024L * 1024L * 1024L;
        var list = new List<HardwareCheck>();
        list.Add(new("CPU", h.Cores <= 0 || h.ClockMhz <= 0 || h.DataWidth <= 0 ? CheckState.Review :
            h.Cores >= 2 && h.ClockMhz >= 1000 && h.DataWidth >= 64 ? CheckState.Pass : CheckState.Fail,
            $"{h.Cpu} · {h.Cores} cores · {h.ClockMhz} MHz · {h.DataWidth}-bit"));
        list.Add(new("RAM", h.RamBytes <= 0 ? CheckState.Review : h.RamBytes >= 4 * GiB ? CheckState.Pass :
            h.InstalledRamKnown ? CheckState.Fail : CheckState.Review, $"{h.RamBytes / (double)GiB:F2} GiB"));
        // 64 GB storage capacity; free space for the specific upgrade is separate.
        list.Add(new("Storage", h.DiskBytes <= 0 ? CheckState.Review : h.DiskBytes >= 64_000_000_000L ? CheckState.Pass : CheckState.Fail,
            $"{h.DiskBytes / 1_000_000_000d:F1} GB · {h.FreeBytes / (double)GiB:F1} GiB free"));
        string spec = (h.TpmVersion ?? "").Split(',')[0].Trim();
        var tpm = h.TpmPresent == false ? CheckState.Fail :
            h.TpmPresent != true || spec.Length == 0 ? CheckState.Review :
            spec.Equals("2.0", StringComparison.Ordinal) ? (h.TpmReady == false ? CheckState.Review : CheckState.Pass) : CheckState.Fail;
        list.Add(new("TPM", tpm, $"Spec: {(spec.Length > 0 ? spec : "—")} · Ready: {h.TpmReady?.ToString() ?? "—"}"));
        list.Add(new("Firmware", h.Firmware == "UEFI" ? CheckState.Pass : h.Firmware == "BIOS" ? CheckState.Fail : CheckState.Review, h.Firmware));
        list.Add(new("Secure Boot", h.Firmware == "BIOS" ? CheckState.Fail :
            h.SecureBoot is "enabled" or "disabled" ? CheckState.Pass : CheckState.Review, h.SecureBoot));
        // A CPU clock/core check is not an approved-model check. Graphics,
        // display, upgrade-specific space and OS assumptions require review.
        list.Add(new("CPU model", CheckState.Review, h.Cpu ?? ""));
        list.Add(new("Graphics / WDDM / Display", CheckState.Review, ""));
        return list;
    }

    internal static IReadOnlyList<HardwareTableRow> BuildRows(HardwareSnapshot h, bool english)
    {
        string T(string tr, string en) => english ? en : tr;
        var culture = CultureInfo.GetCultureInfo(english ? "en-US" : "tr-TR");
        string Number(double value, string format = "0.##") => value.ToString(format, culture);
        string Unknown = T("Okunamadı", "Unavailable");
        const double GiB = 1073741824d;
        string cpu = string.IsNullOrWhiteSpace(h.Cpu) ? Unknown : h.Cpu.Trim();
        string core = h.Cores > 0 ? Number(h.Cores) + T(" çekirdek", " cores") : T("Çekirdek: ?", "Cores: ?");
        string clock = h.ClockMhz > 0 ? Number(h.ClockMhz / 1000d) + " GHz" : "? GHz";
        string bit = h.DataWidth > 0 ? Number(h.DataWidth) + " bit" : "? bit";
        string ram = h.RamBytes > 0 ? Number(h.RamBytes / GiB) + " GB" : Unknown;
        if (h.RamBytes > 0 && !h.InstalledRamKnown) ram += "\n" + T("Kullanılabilir fiziksel bellek", "Usable physical memory");
        string disk = h.DiskBytes > 0 ? Number(h.DiskBytes / 1_000_000_000d, "0.#") + " GB" : Unknown;
        if (h.DiskBytes > 0 && h.FreeBytes >= 0) disk += "\n" + T("Boş: ", "Free: ") + Number(h.FreeBytes / 1_000_000_000d, "0.#") + " GB";
        string spec = (h.TpmVersion ?? "").Split(',')[0].Trim();
        string tpm = h.TpmPresent == false ? T("TPM algılanmadı", "TPM not detected") :
            spec.Length > 0 ? "TPM " + spec : h.TpmPresent == true ? T("TPM var, sürüm okunamadı", "TPM found, version unavailable") : Unknown;
        if (h.TpmPresent != false && h.TpmReady == false) tpm += "\n" + T("Henüz hazır değil", "Not ready");
        string boot = h.SecureBoot switch
        {
            "enabled" => T("Etkin", "Enabled"),
            "disabled" => T("Destekleniyor, kapalı", "Capable, disabled"),
            _ when h.Firmware == "BIOS" => T("Eski BIOS modu", "Legacy BIOS mode"),
            _ => Unknown
        };
        var result = new List<HardwareTableRow>();
        foreach (var check in Evaluate(h))
        {
            var (name, value, minimum) = check.Key switch
            {
                "CPU" => (T("İşlemci özellikleri", "CPU specifications"), $"{core} · {clock} · {bit}", T("2 çekirdek · 1 GHz · 64 bit", "2 cores · 1 GHz · 64-bit")),
                "RAM" => ("RAM", ram, "4 GB"),
                "Storage" => (T("Sistem diski", "System drive"), disk, T("64 GB depolama", "64 GB storage")),
                "TPM" => ("TPM", tpm, "TPM 2.0"),
                "Firmware" => (T("BIOS / UEFI", "BIOS / UEFI"), h.Firmware is "UEFI" or "BIOS" ? h.Firmware : Unknown, "UEFI"),
                "Secure Boot" => ("Secure Boot", boot, T("Secure Boot desteği", "Secure Boot capable")),
                "CPU model" => (T("İşlemci modeli", "CPU model"), cpu, T("Microsoft onaylı işlemci", "Microsoft-approved CPU")),
                "Graphics / WDDM / Display" => (T("Grafik ve ekran", "Graphics and display"), T("Manuel kontrol gerekli", "Manual check required"),
                    T("DirectX 12 · WDDM 2.0\n720p · 9 inçten büyük · kanal başına 8 bit", "DirectX 12 · WDDM 2.0\n720p · over 9 inches · 8 bits/channel")),
                _ => (check.Key, check.Detail, "—")
            };
            var label = check.State switch
            {
                CheckState.Pass => T("Karşılıyor", "Meets requirement"),
                CheckState.Fail => T("Karşılamıyor", "Does not meet requirement"),
                _ => T("Kontrol gerekli", "Review required")
            };
            result.Add(new(check.Key, name, value, minimum, check.State, label));
        }
        return result;
    }

    // Compare only published baseline requirements for these explicitly named targets.
    // Unknown measurements and additional installation conditions must not become a green result.
    internal static IReadOnlyList<HardwareComparisonRow> BuildComparisonRows(HardwareSnapshot h, bool english)
    {
        string T(string tr, string en) => english ? en : tr;
        var culture = CultureInfo.GetCultureInfo(english ? "en-US" : "tr-TR");
        string Disk(long bytes) => bytes > 0 ? (bytes / 1_000_000_000d).ToString("0.#", culture) + " GB" : T("Okunamadı", "Unavailable");
        const long GiB = 1024L * 1024 * 1024;
        var old = BuildRows(h, english).ToDictionary(r => r.Key);
        CompatibilityCell Cell(CheckState state, string minimum) => new(minimum, state, state switch
        {
            CheckState.Pass => T("Karşılıyor", "Meets"),
            CheckState.Fail => T("Karşılamıyor", "Does not meet"),
            CheckState.NotApplicable => T("Zorunlu değil", "Not required"),
            _ => T("Kontrol gerekli", "Review required")
        });
        CompatibilityCell NA(string? note = null) => Cell(CheckState.NotApplicable, note ?? "—");
        CompatibilityCell Review(string note) => Cell(CheckState.Review, note);
        CompatibilityCell Existing(string key) => Cell(old[key].State, old[key].Minimum);
        CheckState Ram(int minimum) => h.RamBytes <= 0 ? CheckState.Review :
            h.RamBytes >= minimum * GiB ? CheckState.Pass : h.InstalledRamKnown ? CheckState.Fail : CheckState.Review;
        CheckState Size(long value, long minimum) => value <= 0 ? CheckState.Review :
            value >= minimum ? CheckState.Pass : CheckState.Fail;
        CheckState Cpu(int clockMhz, int cores, bool armAllowed)
        {
            if (h.ProcessorArchitecture is int a && a >= 0 && a <= 12 && a is not 9 && !(armAllowed && a == 12)) return CheckState.Fail;
            if ((h.ClockMhz > 0 && h.ClockMhz < clockMhz) || (h.Cores > 0 && h.Cores < cores) ||
                (h.DataWidth > 0 && h.DataWidth < 64)) return CheckState.Fail;
            if (h.ProcessorArchitecture is not (9 or 12) || h.ClockMhz <= 0 || h.Cores <= 0 || h.DataWidth <= 0) return CheckState.Review;
            return CheckState.Pass;
        }
        string arch = h.ProcessorArchitecture switch { 9 => "x64", 12 => "ARM64", 0 => "x86", _ => T("Mimari bilinmiyor", "Architecture unknown") };
        string manual = T("Manuel kontrol", "Manual check");
        string serverOptional = T("Secured-core / belirli özellikler", "Secured-core / specific features");
        var rows = new List<HardwareComparisonRow>();
        void Add(string key, string name, string current, CompatibilityCell w10, CompatibilityCell w11, CompatibilityCell server)
            => rows.Add(new(key, name, current, w10, w11, server));
        Add("CPU", old["CPU"].Name, old["CPU"].Current + "\n" + arch,
            Cell(Cpu(1000, 1, false), "1 GHz · x64"),
            Cell(Cpu(1000, 2, true), T("2 çekirdek · 1 GHz · x64 / ARM64", "2 cores · 1 GHz · x64 / ARM64")),
            Cell(Cpu(1400, 1, false), "1.4 GHz · x64"));
        Add("RAM", "RAM", old["RAM"].Current, Cell(Ram(2), "2 GB"), Cell(Ram(4), "4 GB"),
            Cell(Ram(2), T("2 GB (Desktop için 4 GB önerilir)", "2 GB (4 GB recommended for Desktop)")));
        Add("Storage", old["Storage"].Name, Disk(h.DiskBytes),
            Cell(Size(h.DiskBytes, 32_000_000_000L), "32 GB"),
            Cell(Size(h.DiskBytes, 64_000_000_000L), "64 GB"), NA(T("Sistem bölümü ayrı ölçülür", "System partition measured separately")));
        Add("Partition", T("Sistem bölümü", "System partition"), Disk(h.SystemPartitionBytes), NA(), NA(),
            Cell(Size(h.SystemPartitionBytes, 32_000_000_000L), T("32 GB (Core için alt sınır)", "32 GB (Core lower bound)")));
        Add("Free", T("Boş alan", "Free space"), h.FreeBytes < 0 ? T("Okunamadı", "Unavailable") :
            (h.FreeBytes / 1_000_000_000d).ToString("0.#", culture) + " GB",
            Review(T("Kurulum senaryosuna bağlı", "Depends on installation")),
            Review(T("Kurulum senaryosuna bağlı", "Depends on installation")),
            Review(T("Rollere ve kurulum türüne bağlı", "Depends on roles and installation")));
        Add("TPM", "TPM", old["TPM"].Current, NA(), Existing("TPM"), NA(serverOptional));
        Add("Firmware", old["Firmware"].Name, old["Firmware"].Current, NA(), Existing("Firmware"), NA(serverOptional));
        Add("Secure Boot", "Secure Boot", old["Secure Boot"].Current, NA(), Existing("Secure Boot"), NA(serverOptional));
        Add("CPU model", old["CPU model"].Name, old["CPU model"].Current, NA(), Existing("CPU model"), NA());
        Add("Graphics", old["Graphics / WDDM / Display"].Name, manual,
            Review("DirectX 9 · WDDM 1.0 · 800 × 600"), Existing("Graphics / WDDM / Display"),
            NA(T("Sunucu rolüne ve kurulum türüne bağlı", "Depends on role and installation")));
        Add("Server CPU", T("İşlemci komut desteği", "CPU instruction support"), manual, NA(), NA(),
            Review("NX/DEP · SLAT · CMPXCHG16b · LAHF/SAHF · PrefetchW · SSE4.2 · POPCNT"));
        Add("Server memory", T("Sunucu bellek türü", "Server memory type"), manual, NA(), NA(),
            Review(T("Fiziksel sunucuda ECC veya eşdeğeri", "ECC or equivalent for physical servers")));
        Add("Server IO", T("Sunucu ağ / depolama", "Server network / storage"), manual, NA(), NA(),
            Review(T("1 Gbps PCIe Ethernet · desteklenen depolama", "1 Gbps PCIe Ethernet · supported storage")));
        return rows;
    }
}
