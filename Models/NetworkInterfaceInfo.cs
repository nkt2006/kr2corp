using System.Net.NetworkInformation;

namespace NetworkAnalyzer.Models;

public class NetworkInterfaceInfo
{
    public string Id { get; set; } = string.Empty;
    public string Name { get; set; } = string.Empty;
    public string Description { get; set; } = string.Empty;
    public string NetworkInterfaceType { get; set; } = string.Empty;
    public string OperationalStatus { get; set; } = string.Empty;
    public string IpAddress { get; set; } = string.Empty;
    public string SubnetMask { get; set; } = string.Empty;
    public string MacAddress { get; set; } = string.Empty;
    public long Speed { get; set; }
    public bool IsUp => OperationalStatus == "Up";

    public string SpeedFormatted => Speed > 0
        ? $"{Speed / 1_000_000.0:F2} Mbps"
        : "N/A";
}

public class PingResult
{
    public bool IsSuccess { get; set; }
    public long RoundtripTime { get; set; }
    public string Status { get; set; } = string.Empty;
    public string ErrorMessage { get; set; } = string.Empty;

    public string RoundtripTimeFormatted => IsSuccess 
        ? $"{RoundtripTime} мс" 
        : "N/A";
}
