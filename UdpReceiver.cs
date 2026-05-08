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
        InitializeMapping();
        _dartboard = GetParent().GetNodeOrNull<Dartboard>("Dartboard");
        _matchManager = GetParent().GetNodeOrNull<MatchManager>("MatchManager");
        _ui = GetParent().GetNode<GameUI>("%GameUI");

        if (_dartboard == null) _dartboard = GetNodeOrNull<Dartboard>("Dartboard");
        if (_matchManager == null) _matchManager = GetNodeOrNull<MatchManager>("MatchManager");

        // Start the match if we are host or local
        var config = GlobalConfig.Instance;
        if (_matchManager != null && config != null)
        {
            _matchManager.ScoreUpdated += _ui.UpdateScore;
            _matchManager.PlayerTurnChanged += _ui.SetActivePlayer;
            _matchManager.DartThrown += _ui.SetDartResult;
            _matchManager.GameFinished += _ui.ShowWinner;

            if (Multiplayer.MultiplayerPeer == null || Multiplayer.IsServer())
            {
                List<string> players = new List<string> { config.AutodartsUsername ?? "Player 1" };
                if (Multiplayer.MultiplayerPeer != null)
                {
                    foreach (var id in Multiplayer.GetPeers())
                    {
                        players.Add($"Peer {id}");
                    }
                }
                _matchManager.StartMatch(config.GameType, players);
            }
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
                if (Multiplayer.MultiplayerPeer == null)
                {
                    _dartboard?.Highlight(code);
                    _matchManager?.ProcessHit(code);
                }
                else
                {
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
