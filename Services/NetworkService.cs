using System.Net;
using System.Net.NetworkInformation;
using System.Net.Sockets;
using NetworkAnalyzer.Models;

namespace NetworkAnalyzer.Services;

public interface INetworkService
{
    List<NetworkInterfaceInfo> GetAllNetworkInterfaces();
    Task<PingResult> PingHostAsync(string host);
    Task<IPHostEntry?> GetDnsInfoAsync(string host);
    string GetAddressType(IPAddress address);
}

public class NetworkService : INetworkService
{
    public List<NetworkInterfaceInfo> GetAllNetworkInterfaces()
    {
        var interfaces = new List<NetworkInterfaceInfo>();

        foreach (NetworkInterface ni in NetworkInterface.GetAllNetworkInterfaces())
        {
            // Пропускаем туннельные и неактивные интерфейсы
            if (ni.NetworkInterfaceType == NetworkInterfaceType.Tunnel)
                continue;
            
            if (ni.OperationalStatus != OperationalStatus.Up)
                continue;

            var ipProperties = ni.GetIPProperties();
            var unicastAddresses = ipProperties.UnicastAddresses;

            // Получаем IPv4 адрес и маску подсети
            string ipAddress = "N/A";
            string subnetMask = "N/A";

            foreach (var ua in unicastAddresses)
            {
                if (ua.Address.AddressFamily == AddressFamily.InterNetwork)
                {
                    ipAddress = ua.Address.ToString();
                    subnetMask = ua.IPv4Mask.ToString();
                    break;
                }
            }

            // Пропускаем интерфейсы без IPv4 адреса
            if (ipAddress == "N/A")
                continue;

            // Получаем MAC адрес
            string macAddress = string.Join(":",
                ni.GetPhysicalAddress().GetAddressBytes()
                    .Select(b => b.ToString("X2")));

            interfaces.Add(new NetworkInterfaceInfo
            {
                Id = ni.Id,
                Name = ni.Name,
                Description = ni.Name,
                NetworkInterfaceType = ni.NetworkInterfaceType.ToString(),
                OperationalStatus = ni.OperationalStatus.ToString(),
                IpAddress = ipAddress,
                SubnetMask = subnetMask,
                MacAddress = macAddress,
                Speed = ni.Speed
            });
        }

        return interfaces;
    }
    
    public async Task<PingResult> PingHostAsync(string host)
    {
        try
        {
            using var ping = new Ping();
            var reply = await ping.SendPingAsync(host, 5000);
            
            if (reply.Status == IPStatus.Success)
            {
                return new PingResult
                {
                    IsSuccess = true,
                    RoundtripTime = reply.RoundtripTime,
                    Status = reply.Status.ToString()
                };
            }
            
            return new PingResult
            {
                IsSuccess = false,
                Status = reply.Status.ToString(),
                ErrorMessage = $"Статус: {reply.Status} (время: {reply.RoundtripTime} мс)"
            };
        }
        catch (PingException ex)
        {
            // ICMP может быть заблокирован, пробуем TCP-подключение
            System.Diagnostics.Debug.WriteLine($"PingException: {ex.Message}");
            var tcpSuccess = await TryTcpConnectAsync(host);
            return new PingResult
            {
                IsSuccess = tcpSuccess,
                RoundtripTime = tcpSuccess ? 0 : -1,
                Status = tcpSuccess ? "Success (TCP)" : "Timeout",
                ErrorMessage = tcpSuccess ? "TCP подключение успешно (ICMP заблокирован)" : $"ICMP заблокирован: {ex.Message}"
            };
        }
        catch (Exception ex)
        {
            System.Diagnostics.Debug.WriteLine($"Exception: {ex.Message}");
            return new PingResult
            {
                IsSuccess = false,
                Status = "Error",
                ErrorMessage = ex.Message
            };
        }
    }

    private async Task<bool> TryTcpConnectAsync(string host)
    {
        try
        {
            // Пробуем подключиться на 80 или 443 порт
            using var client = new TcpClient();
            var connectTask = client.ConnectAsync(host, 443);
            var timeoutTask = Task.Delay(5000);

            var completed = await Task.WhenAny(connectTask, timeoutTask);
            if (completed == connectTask)
            {
                client.Close();
                return true;
            }
            return false;
        }
        catch
        {
            return false;
        }
    }
    
    public async Task<IPHostEntry?> GetDnsInfoAsync(string host)
    {
        try
        {
            return await Dns.GetHostEntryAsync(host);
        }
        catch
        {
            return null;
        }
    }
    
    public string GetAddressType(IPAddress address)
    {
        if (IPAddress.IsLoopback(address))
            return "Loopback (Локальный)";
        
        if (address.IsIPv6Multicast)
            return "Multicast";
        
        if (address.IsIPv6LinkLocal)
            return "Link-Local";
        
        // Проверка на частные IPv4 адреса
        if (address.AddressFamily == AddressFamily.InterNetwork)
        {
            var bytes = address.GetAddressBytes();
            
            // 10.0.0.0 - 10.255.255.255
            if (bytes[0] == 10)
                return "Private (Частный)";
            
            // 172.16.0.0 - 172.31.255.255
            if (bytes[0] == 172 && bytes[1] >= 16 && bytes[1] <= 31)
                return "Private (Частный)";
            
            // 192.168.0.0 - 192.168.255.255
            if (bytes[0] == 192 && bytes[1] == 168)
                return "Private (Частный)";
            
            // 127.0.0.0 - 127.255.255.255
            if (bytes[0] == 127)
                return "Loopback (Локальный)";
            
            return "Public (Публичный)";
        }
        
        return "Unknown";
    }
}
