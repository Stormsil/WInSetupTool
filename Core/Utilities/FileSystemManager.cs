using System.IO;

namespace WInSetupTool.Core.Utilities;

public class FileSystemManager
{
    public async Task<bool> CopyFileAsync(string source, string destination, bool overwrite = false)
    {
        try
        {
            var destDir = Path.GetDirectoryName(destination);
            if (!string.IsNullOrEmpty(destDir) && !Directory.Exists(destDir))
            {
                Directory.CreateDirectory(destDir);
            }

            await Task.Run(() => File.Copy(source, destination, overwrite));
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<bool> CopyDirectoryAsync(string source, string destination, bool recursive = true)
    {
        try
        {
            var dir = new DirectoryInfo(source);
            if (!dir.Exists)
                return false;

            Directory.CreateDirectory(destination);

            foreach (var file in dir.GetFiles())
            {
                var targetPath = Path.Combine(destination, file.Name);
                await Task.Run(() => file.CopyTo(targetPath, true));
            }

            if (recursive)
            {
                foreach (var subDir in dir.GetDirectories())
                {
                    var targetPath = Path.Combine(destination, subDir.Name);
                    await CopyDirectoryAsync(subDir.FullName, targetPath, true);
                }
            }

            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool CreateDirectory(string path)
    {
        try
        {
            Directory.CreateDirectory(path);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool DeleteFile(string path)
    {
        try
        {
            if (File.Exists(path))
                File.Delete(path);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool DeleteDirectory(string path, bool recursive = false)
    {
        try
        {
            if (Directory.Exists(path))
                Directory.Delete(path, recursive);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public async Task<string?> ReadFileAsync(string path)
    {
        try
        {
            return await File.ReadAllTextAsync(path);
        }
        catch
        {
            return null;
        }
    }

    public async Task<bool> WriteFileAsync(string path, string content)
    {
        try
        {
            var dir = Path.GetDirectoryName(path);
            if (!string.IsNullOrEmpty(dir) && !Directory.Exists(dir))
            {
                Directory.CreateDirectory(dir);
            }

            await File.WriteAllTextAsync(path, content);
            return true;
        }
        catch
        {
            return false;
        }
    }

    public bool FileExists(string path) => File.Exists(path);

    public bool DirectoryExists(string path) => Directory.Exists(path);
}
