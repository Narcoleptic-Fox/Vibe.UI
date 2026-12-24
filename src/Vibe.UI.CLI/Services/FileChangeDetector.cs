using System.Security.Cryptography;
using System.Text;

namespace Vibe.UI.CLI.Services;

/// <summary>
/// Detects if files have been modified from their original installed state.
/// Uses SHA256 checksums to track file changes.
/// </summary>
public class FileChangeDetector
{
    private readonly string _projectPath;
    private readonly string _checksumFile;

    public FileChangeDetector(string projectPath)
    {
        _projectPath = projectPath;
        _checksumFile = Path.Combine(projectPath, ".vibe", "checksums.json");
    }

    /// <summary>
    /// Computes SHA256 hash of file contents.
    /// </summary>
    public static string ComputeFileHash(string filePath)
    {
        if (!File.Exists(filePath))
            return string.Empty;

        using var stream = File.OpenRead(filePath);
        using var sha256 = SHA256.Create();
        var hash = sha256.ComputeHash(stream);
        return Convert.ToBase64String(hash);
    }

    /// <summary>
    /// Whether <paramref name="text"/> is what <paramref name="recordedHash"/> was taken from.
    /// Git can check a file out with other line endings than the CLI wrote, which is not an edit.
    /// </summary>
    public static bool Matches(string text, string recordedHash) =>
        new[] { text, text.ReplaceLineEndings("\n"), text.ReplaceLineEndings("\r\n") }
            .Any(form => ComputeTextHash(form) == recordedHash);

    /// <summary>Whether two texts are the same apart from their line endings.</summary>
    public static bool SameText(string left, string right) =>
        left.ReplaceLineEndings("\n") == right.ReplaceLineEndings("\n");

    private static string ComputeTextHash(string text) =>
        Convert.ToBase64String(SHA256.HashData(Encoding.UTF8.GetBytes(text)));

    /// <summary>
    /// Saves the original hash of a file for future comparison.
    /// </summary>
    public async Task SaveFileHashAsync(string relativePath, string hash)
    {
        var checksumDir = Path.GetDirectoryName(_checksumFile);
        if (!string.IsNullOrEmpty(checksumDir))
        {
            Directory.CreateDirectory(checksumDir);
        }

        // Load existing checksums
        var checksums = await LoadChecksumsAsync();

        // Update or add the hash
        checksums[relativePath] = hash;

        // Save back to file
        var json = System.Text.Json.JsonSerializer.Serialize(checksums, new System.Text.Json.JsonSerializerOptions
        {
            WriteIndented = true
        });
        await File.WriteAllTextAsync(_checksumFile, json);
    }

    /// <summary>
    /// Gets the stored hash for a file.
    /// </summary>
    public async Task<string?> GetStoredHashAsync(string relativePath)
    {
        var checksums = await LoadChecksumsAsync();
        if (checksums.TryGetValue(relativePath, out var hash))
        {
            return hash;
        }

        // The project may have been set up on Windows and be updated on Linux, or the reverse.
        var portable = relativePath.Replace('\\', '/');
        return checksums.FirstOrDefault(entry => entry.Key.Replace('\\', '/') == portable).Value;
    }

    /// <summary>
    /// Creates a backup of a file before overwriting.
    /// </summary>
    public async Task<string> CreateBackupAsync(string filePath)
    {
        if (!File.Exists(filePath))
            throw new FileNotFoundException($"File not found: {filePath}");

        var backupDir = Path.Combine(_projectPath, ".vibe", "backups");
        Directory.CreateDirectory(backupDir);

        var fileName = Path.GetFileName(filePath);
        var timestamp = DateTime.Now.ToString("yyyyMMdd_HHmmss");
        var name = $"{Path.GetFileNameWithoutExtension(fileName)}_{timestamp}";
        var extension = Path.GetExtension(fileName);
        var backupPath = Path.Combine(backupDir, name + extension);

        // An earlier copy from the same second is somebody's work too.
        for (var copy = 2; File.Exists(backupPath); copy++)
        {
            backupPath = Path.Combine(backupDir, $"{name}_{copy}{extension}");
        }

        File.Copy(filePath, backupPath);
        return backupPath;
    }

    private async Task<Dictionary<string, string>> LoadChecksumsAsync()
    {
        if (!File.Exists(_checksumFile))
            return new Dictionary<string, string>();

        try
        {
            var json = await File.ReadAllTextAsync(_checksumFile);
            var checksums = System.Text.Json.JsonSerializer.Deserialize<Dictionary<string, string>>(json);
            return checksums ?? new Dictionary<string, string>();
        }
        catch
        {
            return new Dictionary<string, string>();
        }
    }
}

/// <summary>
/// Result of checking if a file can be safely overwritten.
/// </summary>
public class FileOverwriteResult
{
    public bool IsModified { get; set; }
    public bool Exists { get; set; }
    public string? CurrentHash { get; set; }
    public string? StoredHash { get; set; }
    public string? BackupPath { get; set; }
}
