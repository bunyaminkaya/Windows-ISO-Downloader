using System.IO;
using System.Text;
using System.Text.Json;

namespace WindowsISODownloader;

// A bounded transaction on the known application files only. No user data is touched.
internal sealed record UpdateFileSnapshot(string Name, string? OldHash, string NewHash);
internal sealed class UpdateTransaction
{
    private readonly string _root, _payload, _backup;
    private readonly UpdateFileSnapshot[] _files;
    internal string BackupDirectory => _backup;

    private UpdateTransaction(string root, string payload, string backup, UpdateFileSnapshot[] files)
    { _root=root; _payload=payload; _backup=backup; _files=files; }

    internal static UpdateTransaction Prepare(string root,string stage,string payload,IReadOnlyDictionary<string,string>? verifiedHashes=null)
    {
        string backup = Path.Combine(stage,"backup");
        if (Directory.Exists(backup)) throw new IOException("Update backup already exists.");
        Directory.CreateDirectory(backup);
        var files = new List<UpdateFileSnapshot>();
        var names = verifiedHashes?.Count==1 && verifiedHashes.ContainsKey(UpdatePackage.ExeName)
            ? new[]{UpdatePackage.ExeName} : UpdatePackage.Files;
        if (verifiedHashes!=null && (verifiedHashes.Count!=names.Length || names.Any(n=>!verifiedHashes.ContainsKey(n))))
            throw new IOException("Unexpected update file set.");
        foreach (string name in names)
        {
            string target=Path.Combine(root,name), source=Path.Combine(payload,name);
            RequireRegularFile(source);
            string newHash=UpdatePackage.HashFile(source);
            if (verifiedHashes!=null && (!verifiedHashes.TryGetValue(name,out var verified) || !UpdatePackage.HashEquals(verified,newHash)))
                throw new IOException("Verified update file changed: "+name);
            string? oldHash=null;
            if (File.Exists(target))
            {
                RequireRegularFile(target);
                oldHash=UpdatePackage.HashFile(target);
                string copy=Path.Combine(backup,name);
                CopyDurable(target,copy);
                if (!UpdatePackage.HashEquals(oldHash,UpdatePackage.HashFile(copy)))
                    throw new IOException("Backup verification failed: "+name);
            }
            else if (Directory.Exists(target) || name==UpdatePackage.ExeName) throw new IOException("Invalid application target: "+name);
            files.Add(new(name,oldHash,newHash));
        }
        // Write through before modifying any installed file. The verified backups
        // and journal remain even if the machine loses power during replacement.
        WriteNew(Path.Combine(stage,"journal.json"),JsonSerializer.Serialize(files));
        return new(root,payload,backup,files.ToArray());
    }

    internal void Install()
    {
        // Replace companion files first and the application executable last.
        foreach (var file in _files)
        {
            string target=Path.Combine(_root,file.Name), source=Path.Combine(_payload,file.Name);
            RequireRegularFile(source);
            if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(source),file.NewHash)) throw new IOException("Staged file changed.");
            if (file.OldHash == null)
            {
                if (File.Exists(target) || Directory.Exists(target)) throw new IOException("Application target appeared: "+file.Name);
                File.Move(source,target,false);
            }
            else
            {
                RequireRegularFile(target);
                if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(target),file.OldHash)) throw new IOException("Application file changed: "+file.Name);
                File.Replace(source,target,null,false); // same-volume atomic replacement; verified backup already exists
            }
            if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(target),file.NewHash)) throw new IOException("Replacement validation failed: "+file.Name);
        }
    }

    internal void Rollback()
    {
        // Inspect all files rather than relying on an in-memory count of operations:
        // an I/O error may have occurred just after the OS completed a replace.
        var errors=new List<string>();
        foreach (var file in _files.Reverse())
        {
            try
            {
                string target=Path.Combine(_root,file.Name);
                bool exists=File.Exists(target);
                if (Directory.Exists(target)) throw new IOException("A directory replaced an application file.");
                if (exists) RequireRegularFile(target);
                string? actual=exists?UpdatePackage.HashFile(target):null;
                if (file.OldHash==null)
                {
                    if (actual==null) continue;
                    if (!UpdatePackage.HashEquals(actual,file.NewHash)) throw new IOException("File changed outside updater.");
                    File.Delete(target); // only a companion created by this transaction, never a user file
                }
                else
                {
                    if (actual!=null && UpdatePackage.HashEquals(actual,file.OldHash)) continue;
                    if (actual!=null && !UpdatePackage.HashEquals(actual,file.NewHash)) throw new IOException("File changed outside updater.");
                    string backup=Path.Combine(_backup,file.Name);
                    RequireRegularFile(backup);
                    if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(backup),file.OldHash)) throw new IOException("Backup hash mismatch.");
                    string restore=Path.Combine(Path.GetDirectoryName(_backup)!,"restore-"+Guid.NewGuid().ToString("N"));
                    CopyDurable(backup,restore); // keep the original backup available
                    if (exists) File.Replace(restore,target,null,false); else File.Move(restore,target,false);
                    if (!UpdatePackage.HashEquals(UpdatePackage.HashFile(target),file.OldHash)) throw new IOException("Restoration hash mismatch.");
                }
            }
            catch (Exception ex) { errors.Add(file.Name+": "+ex.Message); }
        }
        if (errors.Count>0) throw new IOException("Rollback incomplete. Backups: "+_backup+"\n"+string.Join("\n",errors));
    }

    internal static void RequireRegularFile(string path)
    {
        var attrs=File.GetAttributes(path);
        if ((attrs & (FileAttributes.ReparsePoint|FileAttributes.Directory))!=0) throw new IOException("Unsafe file path: "+path);
    }
    internal static void RequireSafeDirectory(string path)
    {
        // Reject junctions and symbolic links along the path, not just the final folder.
        for (DirectoryInfo? dir=new(Path.GetFullPath(path));dir!=null;dir=dir.Parent)
        {
            var attrs=File.GetAttributes(dir.FullName);
            if ((attrs & FileAttributes.Directory)==0 || (attrs & FileAttributes.ReparsePoint)!=0)
                throw new IOException("Unsafe update directory: "+dir.FullName);
        }
    }
    internal static void CopyDurable(string from,string to)
    {
        using var input=File.OpenRead(from);
        using var output=new FileStream(to,FileMode.CreateNew,FileAccess.Write,FileShare.None);
        input.CopyTo(output);
        output.Flush(true);
    }
    internal static void WriteNew(string path,string value)
    {
        using var stream=new FileStream(path,FileMode.CreateNew,FileAccess.Write,FileShare.Read);
        stream.Write(Encoding.UTF8.GetBytes(value));
        stream.Flush(true);
    }
}
