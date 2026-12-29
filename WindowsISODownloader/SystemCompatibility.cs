using System.Runtime.InteropServices;
using System.Globalization;

namespace WindowsISODownloader;

internal sealed record HardwareSnapshot(string Cpu, int Cores, int ClockMhz, int DataWidth, long RamBytes, bool InstalledRamKnown,
    long DiskBytes, long FreeBytes, bool? TpmPresent, string TpmVersion, bool? TpmReady, string SecureBoot, string Firmware);
internal enum CheckState { Pass, Fail, Review }
internal sealed record HardwareCheck(string Key, CheckState State, string Detail);
// Presentation model deliberately separates measured values, minimums and status.
internal sealed record HardwareTableRow(string Key, string Name, string Current, string Minimum, CheckState State, string StatusText)
{
    public string StatusKey => State.ToString();
}

internal static class SystemCompatibility
{
    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool GetFirmwareType(out uint firmwareType);

    internal static async Task<HardwareSnapshot> ReadAsync()
    {
        const string script = """
            $cpus=@(Get-CimInstance Win32_Processor)
            $ram=0L; $installed=$false; $disk=0L; $free=-1L
            try {
              $modules=@(Get-CimInstance Win32_PhysicalMemory)
              if($modules.Count -gt 0){$ram=[long](($modules | Measure-Object Capacity -Sum).Sum);$installed=$ram -gt 0}
            } catch {}
            if(-not $installed){try{$ram=[long](Get-CimInstance Win32_ComputerSystem).TotalPhysicalMemory}catch{}}
            try {
              $letter=$env:SystemDrive.TrimEnd(':')
              $partition=Get-Partition -DriveLetter $letter
              $disk=[long](Get-Disk -Number $partition.DiskNumber).Size
              $free=[long](Get-Volume -DriveLetter $letter).SizeRemaining
            } catch {}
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
              TpmVersion=$tpmVersion;TpmReady=$ready;SecureBoot=$secure;Firmware='unknown'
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
}
