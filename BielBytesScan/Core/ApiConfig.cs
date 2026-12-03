namespace BielBytesScan.Core;

public static class ApiConfig
{
    public const string BaseUrl = "https://bielscanbytes.discloud.dev";
    public const string ScanRoute = "/api/reports";
    public const int TimeoutSeconds = 180;

    public static string ApiKey
    {
        get
        {
            var fromEnvironment = Environment.GetEnvironmentVariable("SCAN_API_KEY");
            if (!string.IsNullOrWhiteSpace(fromEnvironment)) return fromEnvironment.Trim();

            try
            {
                var path = Path.Combine(AppContext.BaseDirectory, "scan.config");
                if (!File.Exists(path)) return "";
                foreach (var line in File.ReadLines(path))
                {
                    var value = line.Trim();
                    if (value.StartsWith("SCAN_API_KEY=", StringComparison.OrdinalIgnoreCase))
                        return value.Substring("SCAN_API_KEY=".Length).Trim().Trim('"');
                }
            }
            catch { }
            return "";
        }
    }
}