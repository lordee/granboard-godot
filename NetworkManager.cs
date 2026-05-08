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
            Rpc(nameof(SyncHit), codeInt);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    public void SyncHit(int codeInt)
    {
        var code = (GranBoardCodes)codeInt;
        // Search in the tree for the nodes
        var root = GetTree().Root;
        var matchManager = root.FindChild("MatchManager", true, false) as MatchManager;
        var dartboard = root.FindChild("Dartboard", true, false) as Dartboard;
        
        dartboard?.Highlight(code);
        matchManager?.ProcessHit(code);
    }
}
