using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Runtime.CompilerServices;
using System.Net;
using System.Windows.Input;
using NetworkAnalyzer.Models;
using NetworkAnalyzer.Services;

namespace NetworkAnalyzer.ViewModels;

public class MainPageViewModel : INotifyPropertyChanged
{
    private readonly INetworkService _networkService;
    private readonly IUrlAnalysisService _urlAnalysisService;

    private NetworkInterfaceInfo? _selectedInterface;
    private string _urlInput = string.Empty;
    private string _pingResult = string.Empty;
    private string _dnsResult = string.Empty;
    private bool _isBusy;
    private UrlAnalysisResult? _currentUrlAnalysis;
    private PingResult? _currentPingResult;

    public MainPageViewModel()
    {
        _networkService = new NetworkService();
        _urlAnalysisService = new UrlAnalysisService();

        NetworkInterfaces = new ObservableCollection<NetworkInterfaceInfo>();
        UrlHistory = new ObservableCollection<UrlHistoryItem>();
        
        AnalyzeUrlCommand = new Command(async () => await AnalyzeUrlAsync());
        ClearHistoryCommand = new Command(ClearHistory);
        
        LoadNetworkInterfaces();
    }

    public ObservableCollection<NetworkInterfaceInfo> NetworkInterfaces { get; }
    public ObservableCollection<UrlHistoryItem> UrlHistory { get; }
    
    public ICommand AnalyzeUrlCommand { get; }
    public ICommand ClearHistoryCommand { get; }
    
    public NetworkInterfaceInfo? SelectedInterface
    {
        get => _selectedInterface;
        set
        {
            _selectedInterface = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(InterfaceDetails));
        }
    }
    
    public string InterfaceDetails
    {
        get
        {
            if (_selectedInterface == null)
                return "Выберите интерфейс для просмотра деталей";
            
            return $"""
                Название: {_selectedInterface.Name}
                Описание: {_selectedInterface.Description}
                Тип: {_selectedInterface.NetworkInterfaceType}
                Статус: {_selectedInterface.OperationalStatus}
                IP-адрес: {_selectedInterface.IpAddress}
                Маска подсети: {_selectedInterface.SubnetMask}
                MAC-адрес: {_selectedInterface.MacAddress}
                Скорость: {_selectedInterface.SpeedFormatted}
                Тип адреса: {GetAddressType(_selectedInterface.IpAddress)}
                """;
        }
    }
    
    public string UrlInput
    {
        get => _urlInput;
        set
        {
            _urlInput = value;
            OnPropertyChanged();
        }
    }
    
    public string PingResult
    {
        get => _pingResult;
        set
        {
            _pingResult = value;
            OnPropertyChanged();
        }
    }
    
    public string DnsResult
    {
        get => _dnsResult;
        set
        {
            _dnsResult = value;
            OnPropertyChanged();
        }
    }
    
    public bool IsBusy
    {
        get => _isBusy;
        set
        {
            _isBusy = value;
            OnPropertyChanged();
        }
    }

    public UrlAnalysisResult? CurrentUrlAnalysis
    {
        get => _currentUrlAnalysis;
        private set
        {
            _currentUrlAnalysis = value;
            OnPropertyChanged();
        }
    }

    public PingResult? CurrentPingResult
    {
        get => _currentPingResult;
        private set
        {
            _currentPingResult = value;
            OnPropertyChanged();
        }
    }
    
    private void LoadNetworkInterfaces()
    {
        var interfaces = _networkService.GetAllNetworkInterfaces();
        NetworkInterfaces.Clear();
        foreach (var ni in interfaces)
        {
            NetworkInterfaces.Add(ni);
        }
    }
    
    private async Task AnalyzeUrlAsync()
    {
        if (string.IsNullOrWhiteSpace(UrlInput))
            return;

        IsBusy = true;
        try
        {
            CurrentUrlAnalysis = _urlAnalysisService.AnalyzeUrl(UrlInput);

            if (CurrentUrlAnalysis.IsValid)
            {
                _urlAnalysisService.SaveToHistory(
                    UrlInput,
                    CurrentUrlAnalysis.Host,
                    CurrentUrlAnalysis.Scheme);

                UrlHistory.Clear();
                foreach (var item in _urlAnalysisService.GetHistory())
                {
                    UrlHistory.Add(item);
                }

                // Проверка доступности хоста с ping
                var pingResult = await _networkService.PingHostAsync(CurrentUrlAnalysis.Host);
                CurrentPingResult = pingResult;
                OnPropertyChanged(nameof(CurrentPingResult));

                PingResult = pingResult.IsSuccess
                    ? $"✓ Хост {CurrentUrlAnalysis.Host} доступен"
                    : $"✗ Хост {CurrentUrlAnalysis.Host} недоступен";
                OnPropertyChanged(nameof(PingResult));

                // DNS информация
                var dnsInfo = await _networkService.GetDnsInfoAsync(CurrentUrlAnalysis.Host);
                if (dnsInfo != null)
                {
                    var addresses = string.Join(", ", dnsInfo.AddressList.Select(a => a.ToString()));
                    DnsResult = $"DNS: {dnsInfo.HostName}\nАдреса: {addresses}";
                }
                else
                {
                    DnsResult = "DNS информация не найдена";
                }
            }
            else
            {
                PingResult = string.Empty;
                DnsResult = string.Empty;
            }

            OnPropertyChanged(nameof(InterfaceDetails));
        }
        finally
        {
            IsBusy = false;
        }
    }
    
    private void ClearHistory()
    {
        _urlAnalysisService.ClearHistory();
        UrlHistory.Clear();
    }
    
    private string GetAddressType(string ipAddress)
    {
        if (IPAddress.TryParse(ipAddress, out var address))
        {
            return _networkService.GetAddressType(address);
        }
        return "N/A";
    }
    
    public event PropertyChangedEventHandler? PropertyChanged;
    
    protected virtual void OnPropertyChanged([CallerMemberName] string? propertyName = null)
    {
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(propertyName));
    }
}
