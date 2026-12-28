using System.Globalization;
using System.IO;
using System.Text;
using Strix300Control.Models;

namespace Strix300Control.Services;

/// <summary>
/// Optional integration with open-source Equalizer APO (zero bloat, ~2 MB replacement
/// for the 41.5 MB SAVITECH LHDC-X APO). Safely scopes filters to the ROG Strix HS endpoint.
/// </summary>
public sealed class EqualizerApoService
{
    public const string ConfigDir = @"C:\Program Files\EqualizerAPO\config";
    private const string IncludeFileName = "strix300_eq.txt";
    private const string IncludeLine = $"Include: {IncludeFileName}";

    public bool IsInstalled => Directory.Exists(ConfigDir) && File.Exists(Path.Combine(ConfigDir, "config.txt"));

    public string Apply(bool enabled, double preampDb, double[] gainsDb, string? endpointName, string? endpointId)
    {
        if (!IsInstalled)
            return "Equalizer APO není nainstalován.";

        try
        {
            string mainConfigPath = Path.Combine(ConfigDir, "config.txt");
            string includePath = Path.Combine(ConfigDir, IncludeFileName);

            EnsureIncludeLine(mainConfigPath);

            var sb = new StringBuilder();
            sb.AppendLine("# Vygenerováno aplikací Strix 300 Control — neupravujte ručně");
            if (!enabled)
            {
                sb.AppendLine("# Ekvalizér je vypnutý");
            }
            else
            {
                // Scope to post-mix playback on ROG Strix HS so the microphone is untouched
                // and settings survive plugging the headset into a different USB port.
                sb.AppendLine("Stage: post-mix");
                sb.AppendLine("Device: ROG Strix HS");

                sb.AppendLine(FormattableString.Invariant($"Preamp: {preampDb:0.0} dB"));
                for (int i = 0; i < Math.Min(gainsDb.Length, EqPreset.Frequencies.Length); i++)
                {
                    double g = Math.Clamp(gainsDb[i], -12.0, 12.0);
                    int fc = EqPreset.Frequencies[i];
                    if (Math.Abs(g) < 0.05) continue;
                    sb.AppendLine(string.Format(
                        CultureInfo.InvariantCulture,
                        "Filter {0}: ON PK Fc {1} Hz Gain {2:0.0} dB Q 1.41",
                        i + 1, fc, g));
                }
            }

            File.WriteAllText(includePath, sb.ToString(), Encoding.UTF8);
            return enabled
                ? "EQ profil aktivován přes Equalizer APO."
                : "EQ vypnut (průchozí signál).";
        }
        catch (UnauthorizedAccessException)
        {
            return "Chybí oprávnění zápisu do složky Equalizer APO config (spusťte opravu oprávnění v Editoru Equalizer APO).";
        }
        catch (Exception ex)
        {
            return $"Chyba zápisu EQ: {ex.Message}";
        }
    }

    private static void EnsureIncludeLine(string mainConfigPath)
    {
        string content = File.ReadAllText(mainConfigPath, Encoding.UTF8);
        if (content.Contains(IncludeFileName, StringComparison.OrdinalIgnoreCase))
            return;

        string backupPath = mainConfigPath + ".strix300.bak";
        if (!File.Exists(backupPath))
        {
            File.Copy(mainConfigPath, backupPath, overwrite: false);
        }

        string separator = content.EndsWith('\n') || content.Length == 0 ? string.Empty : Environment.NewLine;
        File.WriteAllText(mainConfigPath, content + separator + IncludeLine + Environment.NewLine, Encoding.UTF8);
    }
}
