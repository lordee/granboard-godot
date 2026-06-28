using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class NetworkManager : Node
{
    public static NetworkManager Instance { get; private set; }

    [Signal] public delegate void ConnectionSuccessEventHandler();
    [Signal] public delegate void ConnectionFailedEventHandler();
    [Signal] public delegate void PeerConnectedEventHandler(long id);
    [Signal] public delegate void LobbyUpdatedEventHandler();

    private Dictionary<long, UserProfile[]> _lobbyProfiles = new Dictionary<long, UserProfile[]>();
    public Dictionary<long, UserProfile[]> LobbyProfiles => _lobbyProfiles;

    // Mapping of original names to count to handle collisions
    private Dictionary<string, int> _nameOccurrences = new Dictionary<string, int>();

    public override void _Ready()
    {
        Instance = this;
        Multiplayer.ConnectedToServer += OnConnectedToServer;
        Multiplayer.ConnectionFailed += OnConnectionFailed;
        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;

        if (NetdartsService.Instance != null)
        {
            NetdartsService.Instance.PunchStart += OnPunchStart;
        }
        else
        {
            GD.PrintErr("NetworkManager: NetdartsService.Instance is NULL in _Ready!");
        }
    }

    private void OnPunchStart(string peerAddr)
    {
        GD.Print($"NetworkManager: Received punch_start for {peerAddr}. Attempting NAT punch...");
        // In a real P2P scenario with ENet, we might need a separate UDP peer to just "ping" the target.
        // Or ENet might handle it if we knew how to trigger it.
        // For now, we'll just log it. True NAT punching usually requires more low-level control.
    }

    private void OnPeerDisconnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            _lobbyProfiles.Remove(id);
            SyncLobby();
        }
    }

    public void UpdateLocalProfiles(UserProfile[] profiles)
    {
        if (Multiplayer.MultiplayerPeer == null) return;
        
        var data = new Godot.Collections.Array();
        foreach (var p in profiles)
        {
            data.Add(p.ToGodotDictionary());
        }

        if (Multiplayer.IsServer())
        {
            _lobbyProfiles[1] = profiles;
            SyncLobby();
        }
        else
        {
            RpcId(1, nameof(RegisterProfiles), data);
        }
    }

    [Rpc(MultiplayerApi.RpcMode.AnyPeer, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void RegisterProfiles(Godot.Collections.Array data)
    {
        if (!Multiplayer.IsServer()) return;
        long id = Multiplayer.GetRemoteSenderId();
        
        var profiles = new List<UserProfile>();
        foreach (var item in data)
        {
            profiles.Add(UserProfile.FromGodotDictionary((Godot.Collections.Dictionary)item));
        }

        _lobbyProfiles[id] = profiles.ToArray();
        SyncLobby();
    }

    private void SyncLobby()
    {
        if (!Multiplayer.IsServer()) return;

        // Apply name collision logic before broadcasting
        _nameOccurrences.Clear();
        var allProfilesRaw = new List<(long peerId, UserProfile p)>();
        
        // Priority: Server first
        if (_lobbyProfiles.ContainsKey(1))
        {
            foreach(var p in _lobbyProfiles[1]) allProfilesRaw.Add((1, p));
        }
        foreach(var kvp in _lobbyProfiles)
        {
            if (kvp.Key == 1) continue;
            foreach(var p in kvp.Value) allProfilesRaw.Add((kvp.Key, p));
        }

        var processedData = new Godot.Collections.Dictionary<string, Godot.Collections.Array>();
        
        foreach (var (peerId, profile) in allProfilesRaw)
        {
            string originalName = profile.Name;
            // Basic regex to remove existing suffix if any (e.g. "Chris 2" -> "Chris")
            string baseName = System.Text.RegularExpressions.Regex.Replace(originalName, @" \d+$", "");
            
            if (!_nameOccurrences.ContainsKey(baseName))
            {
                _nameOccurrences[baseName] = 1;
                // Keep original name for the first one
            }
            else
            {
                _nameOccurrences[baseName]++;
                profile.Name = $"{baseName} {_nameOccurrences[baseName]}";
            }

            if (!processedData.ContainsKey(peerId.ToString()))
                processedData[peerId.ToString()] = new Godot.Collections.Array();
            
            processedData[peerId.ToString()].Add(profile.ToGodotDictionary());
        }

        Rpc(nameof(BroadcastLobby), processedData);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, CallLocal = true, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void BroadcastLobby(Godot.Collections.Dictionary data)
    {
        _lobbyProfiles.Clear();
        foreach (var key in data.Keys)
        {
            long id = long.Parse(key.ToString());
            var profilesArr = (Godot.Collections.Array)data[key];
            
            var profileList = new List<UserProfile>();
            foreach (var pObj in profilesArr)
            {
                profileList.Add(UserProfile.FromGodotDictionary((Godot.Collections.Dictionary)pObj));
            }
            _lobbyProfiles[id] = profileList.ToArray();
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
