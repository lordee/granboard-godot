using Godot;
using System;
using System.Collections.Generic;

public partial class NetworkManager : Node
{
    public static NetworkManager Instance { get; private set; }

    [Signal] public delegate void ConnectionSuccessEventHandler();
    [Signal] public delegate void ConnectionFailedEventHandler();
    [Signal] public delegate void PeerConnectedEventHandler(long id);
    [Signal] public delegate void LobbyUpdatedEventHandler();

    private Dictionary<long, string[]> _lobbyPlayers = new Dictionary<long, string[]>();
    public Dictionary<long, string[]> LobbyPlayers => _lobbyPlayers;

    public override void _Ready()
    {
        Instance = this;
        Multiplayer.ConnectedToServer += OnConnectedToServer;
        Multiplayer.ConnectionFailed += OnConnectionFailed;
        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
    }

    private void OnPeerDisconnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            _lobbyPlayers.Remove(id);
            SyncLobby();
        }
    }

    public void UpdateLocalPlayers(string[] names)
    {
        if (Multiplayer.MultiplayerPeer == null) return;
        
        if (Multiplayer.IsServer())
        {
            _lobbyPlayers[1] = names;
            SyncLobby();
        }
        else
        {
            RpcId(1, nameof(RegisterPlayers), names);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RegisterPlayers(string[] names)
    {
        if (!Multiplayer.IsServer()) return;
        long id = Multiplayer.GetRemoteSenderId();
        _lobbyPlayers[id] = names;
        SyncLobby();
    }

    private void SyncLobby()
    {
        if (!Multiplayer.IsServer()) return;

        // Flatten the dictionary to something RPC-able
        // We'll use a Dictionary<string, string[]> where key is peer ID as string
        var data = new Godot.Collections.Dictionary<string, string[]>();
        foreach (var kvp in _lobbyPlayers)
        {
            data[kvp.Key.ToString()] = kvp.Value;
        }
        Rpc(nameof(BroadcastLobby), data);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BroadcastLobby(Godot.Collections.Dictionary data)
    {
        _lobbyPlayers.Clear();
        foreach (var key in data.Keys)
        {
            long id = long.Parse(key.ToString());
            var namesVar = data[key];
            
            if (namesVar.VariantType == Variant.Type.PackedStringArray)
            {
                _lobbyPlayers[id] = namesVar.AsStringArray();
            }
            else if (namesVar.VariantType == Variant.Type.Array)
            {
                var gArray = namesVar.AsGodotArray();
                string[] sArr = new string[gArray.Count];
                for (int i = 0; i < gArray.Count; i++) sArr[i] = gArray[i].ToString();
                _lobbyPlayers[id] = sArr;
            }
            else
            {
                GD.PrintErr($"Unexpected variant type for lobby players: {namesVar.VariantType}");
            }
        }
        EmitSignal(SignalName.LobbyUpdated);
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
