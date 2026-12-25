namespace Good.Draw.Storage;

/// <summary>The few file operations saving needs. Tests replace it to fail at every step.</summary>
public class FileOps
{
    /// <summary>Writes a new file and flushes it to the device before returning.</summary>
    public virtual void Write(string path, ReadOnlySpan<byte> bytes)
    {
        using var stream = new FileStream(path, FileMode.CreateNew, FileAccess.Write, FileShare.None);
        stream.Write(bytes);
        stream.Flush(flushToDisk: true);
    }

    /// <summary>Same-folder rename that atomically replaces an existing file.</summary>
    public virtual void Replace(string source, string target) => File.Move(source, target, overwrite: true);

    /// <summary>Rename that refuses to replace anything.</summary>
    public virtual void Move(string source, string target) => File.Move(source, target, overwrite: false);

    public virtual void Delete(string path) => File.Delete(path);

    /// <summary>Replaces <paramref name="path"/> and keeps its last good content as <paramref name="previous"/>.</summary>
    /// <param name="path">The current file.</param>
    /// <param name="previous">Where the last good version is kept.</param>
    /// <param name="bytes">The new content, already validated.</param>
    /// <param name="currentIsGood">False when the current file is damaged; then it must not replace the backup.</param>
    public void WriteWithBackup(string path, string previous, byte[] bytes, bool currentIsGood)
    {
        Directory.CreateDirectory(Path.GetDirectoryName(path)!);
        var temp = Temp(path);
        string? backup = null;
        try
        {
            Write(temp, bytes);
            if (currentIsGood && File.Exists(path))
            {
                backup = Temp(path);
                Write(backup, File.ReadAllBytes(path));
                Replace(backup, previous);
            }

            Replace(temp, path);
        }
        catch
        {
            TryDelete(temp);
            TryDelete(backup);
            throw;
        }
    }

    /// <summary>Removes leftovers of interrupted writes. They were never promoted, so nothing refers to them.</summary>
    public void SweepTemporary(string folder)
    {
        if (Directory.Exists(folder))
        {
            foreach (var file in Directory.EnumerateFiles(folder, "*.tmp"))
            {
                TryDelete(file);
            }
        }
    }

    public void TryDelete(string? path)
    {
        try
        {
            if (path is not null && File.Exists(path))
            {
                Delete(path);
            }
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException)
        {
            // Left for the next sweep.
        }
    }

    private static string Temp(string path) => $"{path}.{Guid.NewGuid():N}.tmp";
}
