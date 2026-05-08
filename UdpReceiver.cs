using Godot;
using System;
using System.Collections.Generic;
using System.ComponentModel;
using System.Reflection;
using System.Text;

public partial class UdpReceiver : Node
{
    private PacketPeerUdp _udp = new PacketPeerUdp();
    private Dictionary<string, GranBoardCodes> _codeToEnum = new Dictionary<string, GranBoardCodes>();
    private Dartboard _dartboard;
    private MatchManager _matchManager;
    private GameUI _ui;

    public override void _Ready()
    {
        GD.Print("UdpReceiver: _Ready started");
        InitializeMapping();
        _dartboard = GetParent().GetNodeOrNull<Dartboard>("Dartboard");
        _matchManager = GetParent().GetNodeOrNull<MatchManager>("MatchManager");
        _ui = GetParent().GetNodeOrNull<GameUI>("%GameUI");

        if (_dartboard == null) _dartboard = GetNodeOrNull<Dartboard>("Dartboard");
        if (_matchManager == null) _matchManager = GetNodeOrNull<MatchManager>("MatchManager");

        GD.Print($"UdpReceiver: Found dartboard: {_dartboard != null}, matchManager: {_matchManager != null}, ui: {_ui != null}");

        // MatchManager will handle its own start via DeferredStart
        if (_matchManager != null && _ui != null)
        {
            _matchManager.ScoreUpdated += _ui.UpdateScore;
            _matchManager.PlayerTurnChanged += _ui.SetActivePlayer;
            _matchManager.RoundChanged += _ui.SetRound;
            _matchManager.DartThrown += _ui.SetDartResult;
            _matchManager.GameFinished += _ui.ShowWinner;
        }


        int port = GlobalConfig.Instance?.UdpPort ?? 1234;
        Error err = _udp.Bind(port);
        if (err == Error.Ok)
        {
            GD.Print($"Listening for UDP packets on port {port}...");
        }
        else
        {
            GD.Print($"Failed to bind to port {port}. Error code: {err}");
        }
    }

    private void InitializeMapping()
    {
        var type = typeof(GranBoardCodes);
        foreach (var field in type.GetFields(BindingFlags.Public | BindingFlags.Static))
        {
            var attribute = field.GetCustomAttribute<DescriptionAttribute>();
            if (attribute != null)
            {
                _codeToEnum[attribute.Description] = (GranBoardCodes)field.GetValue(null);
            }
        }
    }

    public override void _Process(double delta)
    {
        while (_udp.GetAvailablePacketCount() > 0)
        {
            byte[] packet = _udp.GetPacket();
            string data = Encoding.UTF8.GetString(packet);
            
            if (_codeToEnum.TryGetValue(data, out GranBoardCodes code))
            {
                GD.Print($"Received: {code}");
                
                if (_matchManager != null && _matchManager.IsFinished())
                {
                    GD.Print("Match is finished, ignoring hit.");
                    return;
                }
                
                // Safety check: Only process local hits if it's our turn 
                // (or if we are playing solo/locally)
                if (Multiplayer.MultiplayerPeer != null && _matchManager != null)
                {
                    // For now, we assume Peer 1 is the first player, etc.
                    // A better way is to check the player name or a mapping.
                    // For this simple implementation, we'll allow all hits to be sent to the server,
                    // and the server will decide if it's valid.
                }

                if (Multiplayer.MultiplayerPeer == null)
                {
                    _dartboard?.Highlight(code);
                    _matchManager?.ProcessHit(code);
                }
                else
                {
                    // Always send to server (peer 1)
                    if (Multiplayer.IsServer())
                    {
                        NetworkManager.Instance.SendHit((int)code);
                    }
                    else
                    {
                        NetworkManager.Instance.RpcId(1, nameof(NetworkManager.SendHit), (int)code);
                    }
                }
            }
            else
            {
                GD.Print($"Received unknown: {data}");
            }
        }
    }
}
