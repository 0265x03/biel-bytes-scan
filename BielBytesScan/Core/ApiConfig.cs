namespace BielBytesScan.Core;
public static class ApiConfig
{
    public const string BaseUrl = "https://bielscanbytes.discloud.dev";
    public const string ScanRoute = "/api/reports";
    public const int TimeoutSeconds = 120;
    public static string ApiKey => Environment.GetEnvironmentVariable("SCAN_API_KEY") ?? "";
}