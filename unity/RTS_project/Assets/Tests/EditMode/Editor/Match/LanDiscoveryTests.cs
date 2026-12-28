using System;
using System.Net;
using System.Text;
using System.Threading;
using NUnit.Framework;

public sealed class LanDiscoveryTests
{
    // A tesztek saját portot használnak, hogy egy futó játék ne zavarja őket.
    private const int TestPort = 47901;

    [Test]
    public void Request_IsRecognized()
    {
        Assert.IsTrue(LanDiscoveryMessage.IsRequest(LanDiscoveryMessage.CreateRequest()));
        Assert.IsFalse(LanDiscoveryMessage.IsRequest(null));
        Assert.IsFalse(LanDiscoveryMessage.IsRequest(Encoding.ASCII.GetBytes("hello!")));
        Assert.IsFalse(LanDiscoveryMessage.IsRequest(LanDiscoveryMessage.CreateResponse(Info("Host"))));
    }

    [Test]
    public void Response_RoundTrip_PreservesInfo()
    {
        LanLobbyInfo info = new LanLobbyInfo(-123456789, "Játékos 1", 7777, 2, 4);

        Assert.IsTrue(LanDiscoveryMessage.TryReadResponse(LanDiscoveryMessage.CreateResponse(info), out LanLobbyInfo read));

        Assert.AreEqual(info.SessionId, read.SessionId);
        Assert.AreEqual("Játékos 1", read.HostName);
        Assert.AreEqual(7777, read.Port);
        Assert.AreEqual(2, read.OccupiedSlots);
        Assert.AreEqual(4, read.SlotCount);
        Assert.IsFalse(read.IsFull);
    }

    [Test]
    public void Response_RejectsInvalidData()
    {
        byte[] valid = LanDiscoveryMessage.CreateResponse(Info("Host"));

        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(null, out _));
        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(LanDiscoveryMessage.CreateRequest(), out _));
        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(Modified(valid, 0, (byte)'X'), out _), "rossz azonosító");
        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(Modified(valid, 4, 99), out _), "más protokollverzió");
        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(Truncated(valid, valid.Length - 1), out _), "csonka");
        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(Extended(valid), out _), "túl hosszú");
        Assert.IsFalse(LanDiscoveryMessage.TryReadResponse(
            LanDiscoveryMessage.CreateResponse(new LanLobbyInfo(1, "Host", 0, 1, 2)), out _), "0-s port");
    }

    [Test]
    public void Response_TruncatesLongNameWithoutBreakingCharacters()
    {
        string longName = new string('é', 100);

        Assert.IsTrue(LanDiscoveryMessage.TryReadResponse(
            LanDiscoveryMessage.CreateResponse(Info(longName)), out LanLobbyInfo read));

        Assert.LessOrEqual(Encoding.UTF8.GetByteCount(read.HostName), LanLobbyInfo.MaxHostNameBytes);
        StringAssert.StartsWith(read.HostName, longName);
        Assert.AreEqual(LanLobbyInfo.MaxHostNameBytes / 2, read.HostName.Length);
    }

    [Test]
    public void IsFull_WhenEverySlotIsOccupied()
    {
        Assert.IsTrue(new LanLobbyInfo(1, "Host", 7777, 3, 3).IsFull);
        Assert.IsFalse(new LanLobbyInfo(1, "Host", 7777, 2, 3).IsFull);
    }

    [Test]
    public void Browser_FindsLocalHost_AndForgetsItWhenItStops()
    {
        LanLobbyInfo info = new LanLobbyInfo(42, "Játékos 1", 7777, 1, 2);
        Assert.IsTrue(LanDiscoveryResponder.TryStart(() => info, out LanDiscoveryResponder responder, out string error, TestPort), error);

        using LanDiscoveryBrowser browser = new LanDiscoveryBrowser(TestPort, new[] { IPAddress.Loopback });

        try
        {
            Assert.IsTrue(WaitFor(() =>
            {
                browser.Poll(0f);
                responder.Poll();
                return browser.Lobbies.Count == 1;
            }), "A kereső nem találta meg a helyi hostot.");

            LanLobby lobby = browser.Lobbies[0];
            Assert.AreEqual("127.0.0.1", lobby.Address);
            Assert.AreEqual("Játékos 1", lobby.Info.HostName);
            Assert.AreEqual(7777, lobby.Info.Port);
            Assert.AreEqual(1, lobby.Info.OccupiedSlots);
            Assert.AreEqual(2, lobby.Info.SlotCount);
        }
        finally
        {
            responder.Dispose();
        }

        Assert.IsTrue(browser.Poll(LanDiscovery.LobbyTimeoutSeconds + 1f));
        Assert.AreEqual(0, browser.Lobbies.Count);
    }

    [Test]
    public void Browser_UpdatesChangedLobby()
    {
        int occupied = 1;
        Assert.IsTrue(LanDiscoveryResponder.TryStart(() => new LanLobbyInfo(7, "Host", 7777, occupied, 3),
            out LanDiscoveryResponder responder, out string error, TestPort), error);

        using (responder)
        using (LanDiscoveryBrowser browser = new LanDiscoveryBrowser(TestPort, new[] { IPAddress.Loopback }))
        {
            Assert.IsTrue(WaitFor(() => { browser.Poll(0f); responder.Poll(); return browser.Lobbies.Count == 1; }));

            occupied = 3;
            float now = LanDiscovery.QueryIntervalSeconds;

            Assert.IsTrue(WaitFor(() =>
            {
                browser.Poll(now);
                responder.Poll();
                now += 0.01f;
                return browser.Lobbies.Count == 1 && browser.Lobbies[0].Info.IsFull;
            }), "A lobby új állapota nem jelent meg.");
        }
    }

    [Test]
    public void Responder_ReportsBusyPort()
    {
        Assert.IsTrue(LanDiscoveryResponder.TryStart(() => Info("A"), out LanDiscoveryResponder first, out string error, TestPort), error);

        using (first)
        {
            Assert.IsFalse(LanDiscoveryResponder.TryStart(() => Info("B"), out LanDiscoveryResponder second, out string busyError, TestPort));
            Assert.IsNull(second);
            StringAssert.Contains(TestPort.ToString(), busyError);
        }
    }

    [Test]
    public void Responder_IgnoresForeignPackets()
    {
        Assert.IsTrue(LanDiscoveryResponder.TryStart(() => Info("Host"), out LanDiscoveryResponder responder, out string error, TestPort), error);

        using (responder)
        using (System.Net.Sockets.UdpClient other = new System.Net.Sockets.UdpClient(new IPEndPoint(IPAddress.Loopback, 0)))
        {
            byte[] garbage = Encoding.ASCII.GetBytes("not an RTS packet");
            other.Send(garbage, garbage.Length, new IPEndPoint(IPAddress.Loopback, TestPort));

            Thread.Sleep(50);
            responder.Poll();
            Thread.Sleep(50);

            Assert.AreEqual(0, other.Available, "Idegen csomagra nem szabad válaszolni.");
        }
    }

    [Test]
    public void Poll_AfterDispose_DoesNothing()
    {
        Assert.IsTrue(LanDiscoveryResponder.TryStart(() => Info("Host"), out LanDiscoveryResponder responder, out string error, TestPort), error);
        LanDiscoveryBrowser browser = new LanDiscoveryBrowser(TestPort, new[] { IPAddress.Loopback });

        responder.Dispose();
        browser.Dispose();

        Assert.DoesNotThrow(() => responder.Poll());
        Assert.DoesNotThrow(() => browser.Poll(0f));
    }

    [Test]
    public void FormatLobby_ShowsNameStateAndAddress()
    {
        Assert.AreEqual("Játékos 1 lobbyja – 1/3 játékos – 192.168.0.12",
            MatchJoinController.FormatLobby(new LanLobby("192.168.0.12", new LanLobbyInfo(1, "Játékos 1", 7777, 1, 3), 0f)));
        Assert.AreEqual("Játékos 1 lobbyja – megtelt – 192.168.0.12",
            MatchJoinController.FormatLobby(new LanLobby("192.168.0.12", new LanLobbyInfo(1, "Játékos 1", 7777, 3, 3), 0f)));
        Assert.AreEqual("Ismeretlen host lobbyja – 1/2 játékos – 10.0.0.5",
            MatchJoinController.FormatLobby(new LanLobby("10.0.0.5", new LanLobbyInfo(1, "", 7777, 1, 2), 0f)));
    }

    [Test]
    public void CreateDiscoveryInfo_ReflectsLobbyState()
    {
        LobbyState lobby = new LobbyState(
            new WorldSizingRules(WorldGenerationTestConfigs.Default()),
            LobbyState.GetDefaultPlayerName(LobbyState.HostPlayerId));
        lobby.SetPlayerCount(3);
        lobby.TryOccupyFreeSlot(out _);

        LanLobbyInfo info = LobbyNetwork.CreateDiscoveryInfo(lobby, 99, 7777);

        Assert.AreEqual(99, info.SessionId);
        Assert.AreEqual("Játékos 1", info.HostName);
        Assert.AreEqual(7777, info.Port);
        Assert.AreEqual(2, info.OccupiedSlots);
        Assert.AreEqual(3, info.SlotCount);
        Assert.IsFalse(info.IsFull);
    }

    [Test]
    public void HostLobby_StartsDiscoveryWhileAttached()
    {
        if (!LanDiscoveryResponder.TryStart(() => Info("probe"), out LanDiscoveryResponder probe, out _))
            Assert.Ignore("A felderítés portja foglalt (fut egy játék?), a teszt kimarad.");

        probe.Dispose();

        UnityEngine.GameObject go = new UnityEngine.GameObject("LobbyNetworkTest");

        try
        {
            LobbyNetwork network = go.AddComponent<LobbyNetwork>();
            LobbyState lobby = new LobbyState(
                new WorldSizingRules(WorldGenerationTestConfigs.Default()),
                LobbyState.GetDefaultPlayerName(LobbyState.HostPlayerId));

            network.AttachHostLobby(lobby);
            Assert.IsFalse(LanDiscoveryResponder.TryStart(() => Info("x"), out _, out _), "A lobby megnyitása után a felderítésnek futnia kell.");

            network.DetachHostLobby(lobby);
            Assert.IsTrue(LanDiscoveryResponder.TryStart(() => Info("x"), out LanDiscoveryResponder after, out string error), error);
            after.Dispose();
        }
        finally
        {
            UnityEngine.Object.DestroyImmediate(go);
        }
    }

    private static LanLobbyInfo Info(string name)
    {
        return new LanLobbyInfo(1, name, 7777, 1, 2);
    }

    private static bool WaitFor(Func<bool> condition)
    {
        for (int i = 0; i < 200; i++)
        {
            if (condition())
                return true;

            Thread.Sleep(10);
        }

        return false;
    }

    private static byte[] Modified(byte[] data, int index, byte value)
    {
        byte[] copy = (byte[])data.Clone();
        copy[index] = value;
        return copy;
    }

    private static byte[] Truncated(byte[] data, int length)
    {
        byte[] copy = new byte[length];
        Array.Copy(data, copy, length);
        return copy;
    }

    private static byte[] Extended(byte[] data)
    {
        byte[] copy = new byte[data.Length + 1];
        Array.Copy(data, copy, data.Length);
        return copy;
    }
}
