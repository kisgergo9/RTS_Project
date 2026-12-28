using System;
using System.Text;

// A LAN-felderítés közös beállításai.
public static class LanDiscovery
{
    public const int DefaultPort = 47777;
    public const float QueryIntervalSeconds = 1.5f;
    public const float LobbyTimeoutSeconds = 4.5f;
}

// Egy nyitott lobby adatai, ahogy a host válaszában utaznak.
public readonly struct LanLobbyInfo
{
    public const int MaxHostNameBytes = 64;

    public LanLobbyInfo(int sessionId, string hostName, ushort port, int occupiedSlots, int slotCount)
    {
        SessionId = sessionId;
        HostName = hostName ?? string.Empty;
        Port = port;
        OccupiedSlots = occupiedSlots;
        SlotCount = slotCount;
    }

    // A host indításonként véletlen azonosítója (több úton érkező válaszok összevonásához).
    public int SessionId { get; }
    public string HostName { get; }
    public ushort Port { get; }
    public int OccupiedSlots { get; }
    public int SlotCount { get; }

    public bool IsFull => SlotCount > 0 && OccupiedSlots >= SlotCount;
}

// A felderítő üzenetek kódolása: "RTSL" + verzió + típus (+ a válasz adatai).
public static class LanDiscoveryMessage
{
    public const byte ProtocolVersion = 1;

    private const byte RequestType = 1;
    private const byte ResponseType = 2;
    private const int HeaderLength = 6;
    private const int ResponseFixedLength = HeaderLength + 4 + 2 + 1 + 1 + 1;

    private static readonly byte[] Magic = { (byte)'R', (byte)'T', (byte)'S', (byte)'L' };

    public static byte[] CreateRequest()
    {
        byte[] data = new byte[HeaderLength];
        WriteHeader(data, RequestType);
        return data;
    }

    public static bool IsRequest(byte[] data)
    {
        return data != null && data.Length == HeaderLength && HasHeader(data, RequestType);
    }

    public static byte[] CreateResponse(LanLobbyInfo info)
    {
        byte[] name = EncodeName(info.HostName);
        byte[] data = new byte[ResponseFixedLength + name.Length];
        WriteHeader(data, ResponseType);

        int offset = HeaderLength;
        WriteInt(data, ref offset, info.SessionId);
        data[offset++] = (byte)(info.Port & 0xFF);
        data[offset++] = (byte)(info.Port >> 8);
        data[offset++] = ClampToByte(info.OccupiedSlots);
        data[offset++] = ClampToByte(info.SlotCount);
        data[offset++] = (byte)name.Length;
        Buffer.BlockCopy(name, 0, data, offset, name.Length);

        return data;
    }

    public static bool TryReadResponse(byte[] data, out LanLobbyInfo info)
    {
        info = default;

        if (data == null || data.Length < ResponseFixedLength || !HasHeader(data, ResponseType))
            return false;

        int offset = HeaderLength;
        int sessionId = ReadInt(data, ref offset);
        ushort port = (ushort)(data[offset] | (data[offset + 1] << 8));
        offset += 2;
        int occupied = data[offset++];
        int slots = data[offset++];
        int nameLength = data[offset++];

        if (port == 0 || nameLength > LanLobbyInfo.MaxHostNameBytes || data.Length != offset + nameLength)
            return false;

        string name;

        try
        {
            name = new UTF8Encoding(false, true).GetString(data, offset, nameLength);
        }
        catch (ArgumentException)
        {
            return false;
        }

        info = new LanLobbyInfo(sessionId, name, port, occupied, slots);
        return true;
    }

    // A név legfeljebb MaxHostNameBytes bájt, karakter közepén nem vágjuk el.
    private static byte[] EncodeName(string name)
    {
        string text = name ?? string.Empty;

        while (Encoding.UTF8.GetByteCount(text) > LanLobbyInfo.MaxHostNameBytes)
            text = text.Substring(0, text.Length - 1);

        return Encoding.UTF8.GetBytes(text);
    }

    private static void WriteHeader(byte[] data, byte type)
    {
        Buffer.BlockCopy(Magic, 0, data, 0, Magic.Length);
        data[4] = ProtocolVersion;
        data[5] = type;
    }

    private static bool HasHeader(byte[] data, byte type)
    {
        for (int i = 0; i < Magic.Length; i++)
        {
            if (data[i] != Magic[i])
                return false;
        }

        return data[4] == ProtocolVersion && data[5] == type;
    }

    private static void WriteInt(byte[] data, ref int offset, int value)
    {
        for (int i = 0; i < 4; i++)
            data[offset++] = (byte)(value >> (8 * i));
    }

    private static int ReadInt(byte[] data, ref int offset)
    {
        int value = 0;

        for (int i = 0; i < 4; i++)
            value |= data[offset++] << (8 * i);

        return value;
    }

    private static byte ClampToByte(int value)
    {
        return (byte)Math.Max(0, Math.Min(byte.MaxValue, value));
    }
}
