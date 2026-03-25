namespace NetworkAnalyzer.Models;

public class UrlAnalysisResult
{
    public string OriginalUrl { get; set; } = string.Empty;
    public string Scheme { get; set; } = string.Empty;
    public string Host { get; set; } = string.Empty;
    public int Port { get; set; }
    public string Path { get; set; } = string.Empty;
    public string Query { get; set; } = string.Empty;
    public string Fragment { get; set; } = string.Empty;
    public string UserInfo { get; set; } = string.Empty;
    public bool IsValid { get; set; }
    public string ErrorMessage { get; set; } = string.Empty;
}

public class UrlHistoryItem
{
    public string Url { get; set; } = string.Empty;
    public DateTime CheckedAt { get; set; } = DateTime.Now;
    public string Host { get; set; } = string.Empty;
    public string Scheme { get; set; } = string.Empty;
}
