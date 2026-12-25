namespace DataAnalysis.Application.Common;

public static class BrowserParser
{
    // Sıra önemli: Edge ve Opera kendini Chrome, Chrome da Safari olarak tanıtır.
    public static string Parse(string userAgent)
    {
        if (userAgent.Contains("Edg"))     return "Edge";
        if (userAgent.Contains("OPR") || userAgent.Contains("Opera")) return "Opera";
        if (userAgent.Contains("Firefox")) return "Firefox";
        if (userAgent.Contains("Chrome"))  return "Chrome";
        if (userAgent.Contains("Safari"))  return "Safari";
        return "Bilinmiyor";
    }

    public static string? System(string userAgent)
    {
        if (userAgent.Contains("Windows")) return "Windows";
        if (userAgent.Contains("Android")) return "Android";
        if (userAgent.Contains("iPhone") || userAgent.Contains("iPad")) return "iOS";
        if (userAgent.Contains("Mac OS"))  return "macOS";
        if (userAgent.Contains("Linux"))   return "Linux";
        return null;
    }
}
