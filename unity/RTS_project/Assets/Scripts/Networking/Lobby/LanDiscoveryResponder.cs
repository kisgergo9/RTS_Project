using System;
using System.Net;
using System.Net.Sockets;

// A host oldala: a felderítő kérdésekre visszaküldi a lobby adatait.
public sealed class LanDiscoveryResponder : IDisposable
{
    private readonly UdpClient _socket;
    private readonly Func<LanLobbyInfo> _getInfo;

    private LanDiscoveryResponder(UdpClient socket, Func<LanLobbyInfo> getInfo)
    {
        _socket = socket;
        _getInfo = getInfo;
    }

    // Foglalt port esetén nincs felderítés, de a kézi csatlakozás továbbra is működik.
    public static bool TryStart(Func<LanLobbyInfo> getInfo, out LanDiscoveryResponder responder,
        out string error, int port = LanDiscovery.DefaultPort)
    {
        if (getInfo == null)
            throw new ArgumentNullException(nameof(getInfo));

        responder = null;
        error = null;

        try
        {
            UdpClient socket = new UdpClient(new IPEndPoint(IPAddress.Any, port));
            LanDiscoverySockets.IgnoreConnectionReset(socket);
            responder = new LanDiscoveryResponder(socket, getInfo);
            return true;
        }
        catch (SocketException exception)
        {
            error = $"A LAN-felderítés nem indult el ({port}-es port): {exception.Message}";
            return false;
        }
    }

    public int Port => ((IPEndPoint)_socket.Client.LocalEndPoint).Port;

    // A beérkezett kérdések megválaszolása; a játék ciklusából hívandó.
    public void Poll()
    {
        while (LanDiscoverySockets.TryReceive(_socket, out byte[] data, out IPEndPoint sender))
        {
            if (!LanDiscoveryMessage.IsRequest(data))
                continue;

            byte[] response = LanDiscoveryMessage.CreateResponse(_getInfo());
            LanDiscoverySockets.TrySend(_socket, response, sender);
        }
    }

    public void Dispose()
    {
        _socket.Close();
    }
}

// Közös, hibatűrő UDP-műveletek a felderítéshez.
internal static class LanDiscoverySockets
{
    // Windows: egy elérhetetlen címre küldés után a következő Receive ne dobjon hibát.
    public static void IgnoreConnectionReset(UdpClient socket)
    {
        const int SioUdpConnReset = -1744830452;

        try
        {
            socket.Client.IOControl(SioUdpConnReset, new byte[] { 0 }, null);
        }
        catch (Exception)
        {
            // Nem Windows, vagy a futtatókörnyezet nem támogatja: a TryReceive ezt is kezeli.
        }
    }

    public static bool TryReceive(UdpClient socket, out byte[] data, out IPEndPoint sender)
    {
        data = null;
        sender = null;

        // Bezárt kapcsolatnál a Unity NullReferenceExceptiont dobna.
        if (socket.Client == null)
            return false;

        for (int attempt = 0; attempt < 64; attempt++)
        {
            try
            {
                if (socket.Available <= 0)
                    return false;

                IPEndPoint remote = new IPEndPoint(IPAddress.Any, 0);
                data = socket.Receive(ref remote);
                sender = remote;
                return true;
            }
            catch (SocketException)
            {
                // Pl. egy korábbi küldésre érkezett "port nem elérhető" jelzés: megyünk tovább.
            }
            catch (ObjectDisposedException)
            {
                return false;
            }
        }

        return false;
    }

    public static void TrySend(UdpClient socket, byte[] data, IPEndPoint target)
    {
        if (socket.Client == null)
            return;

        try
        {
            socket.Send(data, data.Length, target);
        }
        catch (SocketException)
        {
            // Az adott hálózat nem elérhető; a többi címre a küldés folytatódik.
        }
        catch (ObjectDisposedException)
        {
        }
    }
}
