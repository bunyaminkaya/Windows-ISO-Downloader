using System.ComponentModel;
using System.IO;
using System.Runtime.InteropServices;
using System.Xml;
using System.Xml.Linq;

namespace WindowsISODownloader;

internal sealed record IsoEdition(int Index, string Name, string Edition, string Architecture, string Version, string Build, string Languages, string DefaultLanguage, string ServicePackBuild);

internal static class IsoMetadata
{
    private const int MaxXmlBytes = 16 * 1024 * 1024;
    // WIMGAPI metadata-only access: no image is applied, modified or mounted as a WIM.
    [DllImport("wimgapi.dll", CharSet = CharSet.Unicode, ExactSpelling = true, SetLastError = true)]
    private static extern IntPtr WIMCreateFile(string path, uint access, uint disposition, uint flags, uint compression, out uint result);
    [DllImport("wimgapi.dll", ExactSpelling = true, SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WIMGetImageInformation(IntPtr image, out IntPtr buffer, out uint bytes);
    [DllImport("wimgapi.dll", ExactSpelling = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool WIMCloseHandle(IntPtr handle);
    [DllImport("kernel32.dll", ExactSpelling = true)]
    private static extern IntPtr LocalFree(IntPtr handle);

    internal static string ReadImageXml(string path)
    {
        // WIM_GENERIC_READ / WIM_OPEN_EXISTING. Do not create files or write to the image.
        IntPtr handle = WIMCreateFile(path, 0x80000000u, 3u, 0u, 0u, out _);
        if (handle == IntPtr.Zero || handle == new IntPtr(-1))
            throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not read the WIM/ESD container.");
        try
        {
            if (!WIMGetImageInformation(handle, out IntPtr data, out uint length))
                throw new Win32Exception(Marshal.GetLastWin32Error(), "Windows could not read image metadata.");
            try
            {
                if (data == IntPtr.Zero || length == 0 || length > MaxXmlBytes || length % 2 != 0)
                    throw new InvalidDataException("Invalid image metadata size.");
                return (Marshal.PtrToStringUni(data, checked((int)length / 2)) ?? "").Trim('\0', '\uFEFF');
            }
            finally { if (data != IntPtr.Zero) _ = LocalFree(data); }
        }
        finally { _ = WIMCloseHandle(handle); }
    }

    internal static IReadOnlyList<IsoEdition> Parse(string xml)
    {
        using var reader = XmlReader.Create(new StringReader(xml), new XmlReaderSettings
        {
            DtdProcessing = DtdProcessing.Prohibit, XmlResolver = null, MaxCharactersInDocument = MaxXmlBytes
        });
        var doc = XDocument.Load(reader);
        if (doc.Root?.Name.LocalName != "WIM") throw new InvalidDataException("Expected WIM metadata.");
        var result = new List<IsoEdition>();
        foreach (var image in doc.Root.Elements("IMAGE"))
        {
            if (result.Count >= 128) throw new InvalidDataException("Too many Windows image entries.");
            if (!int.TryParse((string?)image.Attribute("INDEX"), out var index) || index <= 0 || result.Any(x => x.Index == index))
                throw new InvalidDataException("Invalid image index.");
            var win = image.Element("WINDOWS");
            if (win == null) continue;
            string Value(XElement? parent, string tag) => (parent?.Element(tag)?.Value ?? "").Trim();
            var version = win.Element("VERSION");
            string build = Value(version, "BUILD");
            string major = Value(version, "MAJOR"), minor = Value(version, "MINOR");
            string fullVersion = major.Length > 0 && minor.Length > 0 && build.Length > 0 ? $"{major}.{minor}.{build}" : "";
            string name = Value(image, "DISPLAYNAME");
            if (name.Length == 0) name = Value(image, "NAME");
            string arch = Value(win, "ARCH") switch { "0" => "x86", "9" => "x64", "12" => "ARM64", "5" => "ARM", "6" => "IA64", _ => "" };
            var languages = win.Element("LANGUAGES");
            result.Add(new(index, name, Value(win, "EDITIONID"), arch, fullVersion, build,
                string.Join(", ", (languages?.Elements("LANGUAGE") ?? Enumerable.Empty<XElement>()).Select(x => x.Value.Trim()).Where(x => x.Length > 0).Distinct()), Value(languages, "DEFAULT"), Value(version, "SPBUILD")));
        }
        if (result.Count == 0) throw new InvalidDataException("No Windows installation image metadata found.");
        return result;
    }

    internal static async Task<(string Container, IReadOnlyList<IsoEdition> Editions)> AnalyzeAsync(string path)
    {
        await using var iso = await MountedIso.OpenAsync(path);
        string? image = new[] { "install.wim", "install.esd", "install.swm" }.Select(x => Path.Combine(iso.Root, "sources", x)).FirstOrDefault(File.Exists);
        if (image == null) throw new InvalidDataException("No sources/install.wim, install.esd or install.swm was found.");
        var editions = await Task.Run(() => Parse(ReadImageXml(image)));
        return (Path.GetFileName(image), editions);
    }
}
