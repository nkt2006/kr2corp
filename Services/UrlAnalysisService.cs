using NetworkAnalyzer.Models;

namespace NetworkAnalyzer.Services;

public interface IUrlAnalysisService
{
    UrlAnalysisResult AnalyzeUrl(string url);
    void SaveToHistory(string url, string host, string scheme);
    List<UrlHistoryItem> GetHistory();
    void ClearHistory();
}

public class UrlAnalysisService : IUrlAnalysisService
{
    private readonly List<UrlHistoryItem> _history = new();
    
    public UrlAnalysisResult AnalyzeUrl(string url)
    {
        var result = new UrlAnalysisResult
        {
            OriginalUrl = url
        };
        
        try
        {
            if (string.IsNullOrWhiteSpace(url))
            {
                result.IsValid = false;
                result.ErrorMessage = "URL не может быть пустым";
                return result;
            }
            
            // Добавляем схему, если её нет
            if (!url.StartsWith("http://") && !url.StartsWith("https://"))
            {
                url = "https://" + url;
            }
            
            var uri = new Uri(url);
            
            result.IsValid = true;
            result.Scheme = uri.Scheme;
            result.Host = uri.Host;
            result.Port = uri.Port;
            result.Path = uri.AbsolutePath;
            result.Query = uri.Query;
            result.Fragment = uri.Fragment;
            result.UserInfo = string.IsNullOrEmpty(uri.UserInfo) 
                ? "Не указано" 
                : uri.UserInfo;
        }
        catch (UriFormatException ex)
        {
            result.IsValid = false;
            result.ErrorMessage = $"Неверный формат URL: {ex.Message}";
        }
        catch (Exception ex)
        {
            result.IsValid = false;
            result.ErrorMessage = $"Ошибка: {ex.Message}";
        }
        
        return result;
    }
    
    public void SaveToHistory(string url, string host, string scheme)
    {
        _history.Insert(0, new UrlHistoryItem
        {
            Url = url,
            Host = host,
            Scheme = scheme,
            CheckedAt = DateTime.Now
        });
        
        // Ограничиваем историю 50 записями
        if (_history.Count > 50)
        {
            _history.RemoveAt(_history.Count - 1);
        }
    }
    
    public List<UrlHistoryItem> GetHistory()
    {
        return _history.ToList();
    }
    
    public void ClearHistory()
    {
        _history.Clear();
    }
}
