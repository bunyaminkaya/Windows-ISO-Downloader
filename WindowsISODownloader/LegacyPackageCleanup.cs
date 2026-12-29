using System.IO;
namespace WindowsISODownloader;

// Only unchanged files from the verified 3.6.15 distribution are archived.
// Recovery remains possible; never remove unknown files, modified docs, or downloaded ISOs.
internal static class LegacyPackageCleanup
{
    private static readonly Dictionary<string,string[]> Known = new(StringComparer.OrdinalIgnoreCase)
    {
        ["CLI-KILAVUZ.md"]=new[]{"ee37c1ac370f86c26cfdcd0034241c251f57a6907d17218561eccc72c40306f9"},
        ["DOGRULAMA-RAPORU.md"]=new[]{"48cb1d7325bb830038469c264052c3f067f64aee9df97381defde0c11b2b9355"},
        ["FIDO-LICENSE.txt"]=new[]{"0b383d5a63da644f628d99c33976ea6487ed89aaa59f0b3257992deac1171e6b","8ceb4b9ee5adedde47b31e975c1d90c73ad27b6b165a1dcd80c7c545eb65b903"},
        ["Fido.ps1"]=new[]{"07b0844f684b85dae2a7e3ca47a5a3911d9166f1a820a782eca8df27ece59edb","d81afc09ca912ca5b6db169e75aaf1f8c05b775b46c35d2a31a1bca05f4d66d7"},
        ["GELISTIRME-PLANI-GUNCEL.md"]=new[]{"66e7aacdce76f19c8e7a5a99231a32978fe37448e615464ff3d4b6f388ac9d58"},
        ["GERI-YUKLE.ps1"]=new[]{"9e0d65e75039f34174dd56e4f8a4ee3520e188050f6aa594b57fcc4d775ee61e"},
        ["INTER-OFL.txt"]=new[]{"5b9321a4298cfeb6b34354164a1c3afc3db114569984c502b9b35d988fd58c57","f14f2b95a38f4f20cad4d27f7710593f37534c046641be0348da7c28365f4e39"},
        ["OTOMATIK-GUNCELLEME.md"]=new[]{"fb91ef79119eb4c46e88f4678a3221697f0456b63838801d4b7d5ec136d19f9f"},
        ["SURUM-3.6.15-ONIZLEME.md"]=new[]{"dabf9330f5759cb194099f6f7abeb6796b179b1f82512a2100ff75735e3c4c0b"},
        ["wid.cmd"]=new[]{"988088aeb0224eae633d65c89a1d2989b3fe817d91fae670108bc9ac599cb609"},
    };
    internal static void ArchiveKnownFiles(string root,string stage)
    {
        UpdateTransaction.RequireSafeDirectory(root);
        UpdateTransaction.RequireSafeDirectory(stage);
        if (!Path.GetDirectoryName(stage)!.Equals(root,StringComparison.OrdinalIgnoreCase) ||
            !Path.GetFileName(stage).StartsWith(".wid-update-",StringComparison.Ordinal) ||
            !File.Exists(Path.Combine(stage,"committed"))) return;
        string archive=Path.Combine(stage,"legacy-files");
        Directory.CreateDirectory(archive);
        UpdateTransaction.RequireSafeDirectory(archive);
        foreach(var pair in Known)
        {
            try
            {
                string path=Path.Combine(root,pair.Key), dest=Path.Combine(archive,pair.Key);
                if(!File.Exists(path) || File.Exists(dest) || Directory.Exists(dest)) continue;
                UpdateTransaction.RequireRegularFile(path);
                if(!pair.Value.Contains(UpdatePackage.HashFile(path),StringComparer.OrdinalIgnoreCase)) continue;
                File.Move(path,dest,false); // recoverable, not deletion
            }
            catch(IOException) {} catch(UnauthorizedAccessException) {}
        }
        // This is our own transaction folder, not a user's document directory.
        try { File.SetAttributes(stage,File.GetAttributes(stage)|FileAttributes.Hidden); } catch(IOException) {} catch(UnauthorizedAccessException) {}
        string lockPath=Path.Combine(root,".wid-update.lock");
        try { if(File.Exists(lockPath)){UpdateTransaction.RequireRegularFile(lockPath);File.SetAttributes(lockPath,File.GetAttributes(lockPath)|FileAttributes.Hidden);} } catch(IOException) {} catch(UnauthorizedAccessException) {}
    }
}
