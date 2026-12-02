using System.Text;

namespace Tower.Core;

/// <summary>Writes only the disclosed bootstrap report. Stages in the destination
/// directory before replacement; no upload or implicit consent.</summary>
public static class DiagnosticReportWriter
{
    public const string FileName = "tower-diagnostics.json";

    public static void Write(string directory, bool consent)
    {
        // Generate and check consent before touching the filesystem.
        string json = BootstrapDiagnostics.Create(consent);
        ArgumentException.ThrowIfNullOrWhiteSpace(directory);
        string target = Path.Combine(directory, FileName);
        string temporary = Path.Combine(directory, ".tower-diagnostics-" + Guid.NewGuid().ToString("N") + ".tmp");
        bool created = false;
        try
        {
            using (var stream = new FileStream(temporary, FileMode.CreateNew, FileAccess.Write, FileShare.None))
            {
                created = true;
                byte[] bytes = Encoding.UTF8.GetBytes(json);
                stream.Write(bytes);
                stream.Flush(flushToDisk: true);
            }
            File.Move(temporary, target, overwrite: true);
            created = false;
        }
        finally
        {
            if (created)
                File.Delete(temporary);
        }
    }
}
