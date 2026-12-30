using System.Net;
using System.Net.Sockets;

namespace Infrastructure.Agents;

/// <summary>Distingue las direcciones de internet de las internas, locales y reservadas.</summary>
public static class PublicAddress
{
    private static readonly IPNetwork[] BlockedV4 =
    [
        IPNetwork.Parse("0.0.0.0/8"), IPNetwork.Parse("10.0.0.0/8"), IPNetwork.Parse("100.64.0.0/10"),
        IPNetwork.Parse("127.0.0.0/8"), IPNetwork.Parse("169.254.0.0/16"), IPNetwork.Parse("172.16.0.0/12"),
        IPNetwork.Parse("192.0.0.0/24"), IPNetwork.Parse("192.0.2.0/24"), IPNetwork.Parse("192.88.99.0/24"),
        IPNetwork.Parse("192.168.0.0/16"), IPNetwork.Parse("198.18.0.0/15"), IPNetwork.Parse("198.51.100.0/24"),
        IPNetwork.Parse("203.0.113.0/24"), IPNetwork.Parse("224.0.0.0/3")
    ];

    // Solo se acepta el unicast global (2000::/3), sin los túneles que esconden una IPv4 ni el de documentación.
    private static readonly IPNetwork GlobalV6 = IPNetwork.Parse("2000::/3");

    private static readonly IPNetwork[] BlockedV6 =
        [IPNetwork.Parse("2001::/23"), IPNetwork.Parse("2001:db8::/32"), IPNetwork.Parse("2002::/16")];

    /// <summary>
    /// Abre la conexión solo con direcciones públicas. La IP se comprueba aquí, no antes de pedir: así, un cambio de DNS entre medias no
    /// sirve para llegar a la red interna.
    /// </summary>
    /// <param name="allowLoopback">También este equipo: solo en desarrollo, donde el sitio está en <c>localhost</c>.</param>
    public static async ValueTask<Stream> ConnectAsync(DnsEndPoint target, bool allowLoopback, CancellationToken ct)
    {
        var addresses = await Dns.GetHostAddressesAsync(target.Host, ct);
        IPAddress[] allowed = [.. addresses.Where(a => IsPublic(a) || (allowLoopback && IPAddress.IsLoopback(a)))];
        if (allowed.Length == 0)
            throw new HttpRequestException("La dirección no es pública.");

        var socket = new Socket(SocketType.Stream, ProtocolType.Tcp) { NoDelay = true };
        try
        {
            await socket.ConnectAsync(allowed, target.Port, ct);
            return new NetworkStream(socket, ownsSocket: true);
        }
        catch
        {
            socket.Dispose();
            throw;
        }
    }

    public static bool IsPublic(IPAddress address)
    {
        if (address.IsIPv4MappedToIPv6)
            address = address.MapToIPv4();

        return address.AddressFamily switch
        {
            AddressFamily.InterNetwork => !BlockedV4.Any(n => n.Contains(address)),
            AddressFamily.InterNetworkV6 => GlobalV6.Contains(address) && !BlockedV6.Any(n => n.Contains(address)),
            _ => false
        };
    }
}
