namespace CoreAccounting.Api.Security;

public static class DotEnvLoader
{
    private static readonly string[] AllowedKeys = ["GEMINI_API_KEY", "GEMINI_MODEL"];

    public static void LoadOptionalAiEnv()
    {
        var dir = new DirectoryInfo(Directory.GetCurrentDirectory());
        for (var i = 0; i < 6 && dir is not null; i++)
        {
            var envPath = Path.Combine(dir.FullName, ".env");
            if (File.Exists(envPath))
            {
                ApplyFile(envPath);
                return;
            }
            dir = dir.Parent;
        }
    }

    private static void ApplyFile(string path)
    {
        foreach (var raw in File.ReadAllLines(path))
        {
            var line = raw.Trim();
            if (string.IsNullOrEmpty(line) || line.StartsWith('#')) continue;
            var eq = line.IndexOf('=');
            if (eq <= 0) continue;

            var key = line[..eq].Trim();
            if (!AllowedKeys.Contains(key, StringComparer.Ordinal)) continue;
            if (!string.IsNullOrWhiteSpace(Environment.GetEnvironmentVariable(key))) continue;

            var val = line[(eq + 1)..].Trim().Trim('"', '\'');
            if (!string.IsNullOrWhiteSpace(val))
                Environment.SetEnvironmentVariable(key, val);
        }
    }
}
