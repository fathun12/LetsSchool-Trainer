using System.Diagnostics;
using System.IO;
using System.IO.Compression;
using System.Reflection;

namespace LetsSchoolTrainer.Services;

public enum InstallResult
{
    Installed,
    PluginUpdated,
    GameRunning,
    NotAGameFolder,
    Failed,
}

public static class Installer
{
    private const string DefaultFolder = @"C:\Program Files (x86)\Steam\steamapps\common\Let's School";

    private static string SavedFile => Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData),
        "LetsSchool Trainer", "gamefolder.txt");

    public static bool IsGameFolder(string? dir)
        => !string.IsNullOrWhiteSpace(dir) && File.Exists(Path.Combine(dir, "LetsSchool.exe"));

    // Saved folder first, then the default Steam folder. Null when neither is a game folder.
    public static string? FindGameFolder()
    {
        try
        {
            if (File.Exists(SavedFile))
            {
                string saved = File.ReadAllText(SavedFile).Trim();
                if (IsGameFolder(saved))
                    return saved;
            }
        }
        catch (Exception)
        {
        }
        return IsGameFolder(DefaultFolder) ? DefaultFolder : null;
    }

    public static bool IsGameRunning() => Process.GetProcessesByName("LetsSchool").Length > 0;

    // If BepInEx is already in the game folder, only the plugin is updated.
    public static InstallResult Install(string gameDir, out string error)
    {
        error = "";
        if (!IsGameFolder(gameDir))
            return InstallResult.NotAGameFolder;
        if (IsGameRunning())
            return InstallResult.GameRunning;

        try
        {
            bool hasBepInEx = File.Exists(Path.Combine(gameDir, "BepInEx", "core", "BepInEx.dll"));
            using Stream? stream = Assembly.GetExecutingAssembly().GetManifestResourceStream("payload.zip");
            if (stream is null)
            {
                error = "The install package is missing from this exe.";
                return InstallResult.Failed;
            }

            using var zip = new ZipArchive(stream, ZipArchiveMode.Read);
            string root = Path.GetFullPath(gameDir);
            foreach (ZipArchiveEntry entry in zip.Entries)
            {
                if (entry.Name == "")
                    continue;
                string name = entry.FullName.Replace('\\', '/');
                if (hasBepInEx && !name.StartsWith("BepInEx/plugins/", StringComparison.Ordinal))
                    continue;

                string dest = Path.GetFullPath(Path.Combine(root, name));
                if (!dest.StartsWith(root + Path.DirectorySeparatorChar, StringComparison.OrdinalIgnoreCase))
                    continue;
                Directory.CreateDirectory(Path.GetDirectoryName(dest)!);
                entry.ExtractToFile(dest, true);
            }

            Directory.CreateDirectory(Path.GetDirectoryName(SavedFile)!);
            File.WriteAllText(SavedFile, gameDir);
            return hasBepInEx ? InstallResult.PluginUpdated : InstallResult.Installed;
        }
        catch (Exception ex)
        {
            error = ex.Message;
            return InstallResult.Failed;
        }
    }
}