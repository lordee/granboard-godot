using Godot;
using System;
using System.Collections.Generic;

public partial class NetworkManager : Node
{
    public static NetworkManager Instance { get; private set; }

    [Signal] public delegate void ConnectionSuccessEventHandler();
    [Signal] public delegate void ConnectionFailedEventHandler();
    [Signal] public delegate void PeerConnectedEventHandler(long id);

    public override void _Ready()
    {
        Instance = this;
        Multiplayer.ConnectedToServer += OnConnectedToServer;
        Multiplayer.ConnectionFailed += OnConnectionFailed;
        Multiplayer.PeerConnected += OnPeerConnected;
    }

    public Error Host(int port)
    {
        var peer = new ENetMultiplayerPeer();
        var err = peer.CreateServer(port);
        if (err == Error.Ok)
        {
            Multiplayer.MultiplayerPeer = peer;
            GD.Print($"Hosting on port {port}");
        }
        return err;
    }

    public Error Join(string ip, int port)
    {
        var peer = new ENetMultiplayerPeer();
        var err = peer.CreateClient(ip, port);
        if (err == Error.Ok)
        {
            Multiplayer.MultiplayerPeer = peer;
            GD.Print($"Connecting to {ip}:{port}");
        }
        return err;
    }

    private void OnConnectedToServer() => EmitSignal(SignalName.ConnectionSuccess);
    private void OnConnectionFailed() => EmitSignal(SignalName.ConnectionFailed);
    private void OnPeerConnected(long id) => EmitSignal(SignalName.PeerConnected, id);

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void SendHit(int codeInt)
    {
        if (Multiplayer.IsServer())
        {
            long senderId = Multiplayer.GetRemoteSenderId();
            if (senderId == 0) senderId = 1; // Local call from server

            var matchManager = GlobalConfig.Instance.CurrentMatchManager;
            if (matchManager != null && matchManager.IsValidThrower(senderId))
            {
                Rpc(nameof(SyncHit), codeInt);
            }
            else
            {
                GD.Print($"Ignored hit from peer {senderId} (not their turn)");
            }
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void SyncHit(int codeInt)
    {
        var code = (GranBoardCodes)codeInt;
        var dartboard = GlobalConfig.Instance.CurrentDartboard;
        var matchManager = GlobalConfig.Instance.CurrentMatchManager;
        
        dartboard?.Highlight(code);
        matchManager?.ProcessHit(code);
    }
}
