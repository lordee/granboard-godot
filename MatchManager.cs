using Godot;
using System;
using System.Collections.Generic;

public partial class MatchManager : Node
{
    public MatchManager()
    {
        GD.Print("MatchManager: Constructor called");
    }

    [Signal] public delegate void PlayerTurnChangedEventHandler(int playerId);
    [Signal] public delegate void RoundChangedEventHandler(int roundNum);
    [Signal] public delegate void ScoreUpdatedEventHandler(int playerId, int score);
    [Signal] public delegate void DartThrownEventHandler(int dartNum, string result);
    [Signal] public delegate void GameFinishedEventHandler(string winnerName);

    private List<Player> _players = new List<Player>();
    private Dictionary<int, long> _playerToPeerMap = new Dictionary<int, long>();
    private int _currentPlayerIdx = 0;
    private int _dartsThrownThisRound = 0;
    private int _roundNumber = 1;
    private GameRules _rules;

    public override void _EnterTree()
    {
        GD.Print("MatchManager: _EnterTree");
    }

    private bool _initialized = false;

    public override void _Process(double delta)
    {
        if (!_initialized)
        {
            _initialized = true;
            GD.Print("MatchManager: Initializing via _Process");
            DeferredStart();
        }
    }

    private void DeferredStart()
    {
        GD.Print("MatchManager: DeferredStart");
        if (_rules != null) return; // Already started
        
        var config = GlobalConfig.Instance;
        if (config == null)
        {
            GD.PrintErr("MatchManager: GlobalConfig.Instance is NULL!");
            return;
        }
            List<string> players = new List<string> { config.AutodartsUsername ?? "Player 1" };
            if (Multiplayer.MultiplayerPeer != null)
            {
                foreach (var id in Multiplayer.GetPeers())
                {
                    players.Add($"Peer {id}");
                }
            }
            StartMatch(config.GameType ?? "501", players);
        }
    }

    public void StartMatch(string type, List<string> playerNames)
    {
        GD.Print($"MatchManager: Starting match of type {type} with {playerNames.Count} players");
        if (Multiplayer.MultiplayerPeer != null && !Multiplayer.IsServer()) return;

        _players.Clear();
        _playerToPeerMap.Clear();
        
        for (int i = 0; i < playerNames.Count; i++)
        {
            _players.Add(new Player(i, playerNames[i]));
        }

        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
        {
            GD.Print("MatchManager: Server-side match start, syncing to peers");
            _playerToPeerMap[0] = 1; // Host
            var peers = Multiplayer.GetPeers();
            for (int i = 0; i < peers.Length && i + 1 < _players.Count; i++)
            {
                _playerToPeerMap[i + 1] = peers[i];
            }
            
            Rpc(nameof(SyncStartMatch), type, playerNames.ToArray());
        }
        
        LocalStartMatch(type);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SyncStartMatch(string type, string[] playerNames)
    {
        _players.Clear();
        for (int i = 0; i < playerNames.Length; i++)
        {
            _players.Add(new Player(i, playerNames[i]));
        }
        LocalStartMatch(type);
    }

    private void LocalStartMatch(string type)
    {
        GD.Print($"MatchManager: Local match setup for {type}");
        switch (type)
        {
            case "301": _rules = new ZeroOneRules(301); break;
            case "501": _rules = new ZeroOneRules(501); break;
            case "701": _rules = new ZeroOneRules(701); break;
            case "Cricket": _rules = new CricketRules(); break;
            default: _rules = new ZeroOneRules(501); break;
        }

        _rules.Initialize(_players);
        _currentPlayerIdx = 0;
        _dartsThrownThisRound = 0;
        _roundNumber = 1;

        UpdateUI();
    }

    private void UpdateUI()
    {
        var ui = GlobalConfig.Instance.CurrentUI;
        if (ui == null)
        {
            // Try searching the tree if reference is not yet set
            ui = GetTree().Root.FindChild("GameUI", true, false) as GameUI;
        }

        if (ui != null)
        {
            GD.Print("MatchManager: Updating UI with current state");
            List<string> names = new List<string>();
            foreach (var p in _players) names.Add(p.Name);
            ui.SetupPlayers(names);
            ui.SetRound(_roundNumber);
            
            foreach (var p in _players)
            {
                ui.UpdateScore(p.Id, p.Score);
            }
            ui.SetActivePlayer(_players[_currentPlayerIdx].Id);
        }
        else
        {
            GD.PrintErr("MatchManager: Failed to find GameUI for update!");
        }

        // Also emit signals for anyone else listening
        foreach (var p in _players)
        {
            EmitSignal(SignalName.ScoreUpdated, p.Id, p.Score);
        }
        EmitSignal(SignalName.PlayerTurnChanged, _players[_currentPlayerIdx].Id);
    }

    public bool IsValidThrower(long peerId)
    {
        if (_playerToPeerMap.TryGetValue(_currentPlayerIdx, out long activePeerId))
        {
            return activePeerId == peerId;
        }
        return true; // Fallback for local play
    }

    public void ProcessHit(GranBoardCodes code)
    {
        GD.Print($"MatchManager: Processing hit {code}");
        if (_rules == null) 
        {
            GD.PrintErr("MatchManager: _rules is NULL!");
            return;
        }
        
        // Handle Button press to end turn
        if (code == GranBoardCodes.BUTTON)
        {
            if (_dartsThrownThisRound > 0)
            {
                GD.Print("MatchManager: Button pressed, ending turn");
                NextTurn();
            }
            else
            {
                GD.Print("MatchManager: Button pressed but no darts thrown, ignoring");
            }
            return;
        }

        // Only accept 3 darts per round
        if (_dartsThrownThisRound >= 3) 
        {
            GD.Print("MatchManager: Already thrown 3 darts, ignoring hit until button press");
            return;
        }

        var currentPlayer = _players[_currentPlayerIdx];
        string message;
        
        bool valid = _rules.HandleThrow(currentPlayer, code, out message);
        string dartDisplay = valid ? code.ToString() : "BUST!";
        
        _dartsThrownThisRound++;
        GD.Print($"MatchManager: Dart {_dartsThrownThisRound}, result: {dartDisplay} ({message})");
        
        // Direct UI update to ensure visibility
        if (GlobalConfig.Instance.CurrentUI != null)
        {
            GD.Print($"MatchManager: Calling UI to set dart result and update score");
            GlobalConfig.Instance.CurrentUI.SetDartResult(_dartsThrownThisRound, dartDisplay);
            GlobalConfig.Instance.CurrentUI.UpdateScore(currentPlayer.Id, currentPlayer.Score);
        }
        else
        {
            GD.PrintErr("MatchManager: CurrentUI is null during hit processing!");
        }

        EmitSignal(SignalName.DartThrown, _dartsThrownThisRound, dartDisplay);
        EmitSignal(SignalName.ScoreUpdated, currentPlayer.Id, currentPlayer.Score);

        if (_rules.IsFinished(_players, out Player winner))
        {
            EmitSignal(SignalName.GameFinished, winner.Name);
            _rules = null; // Stop processing
            return;
        }

        if (!valid)
        {
            // Bust logic: stop accepting darts for this round
            _dartsThrownThisRound = 3; 
        }
    }

    private void NextTurn()
    {
        _dartsThrownThisRound = 0;
        _currentPlayerIdx++;
        if (_currentPlayerIdx >= _players.Count)
        {
            _currentPlayerIdx = 0;
            _roundNumber++;
            EmitSignal(SignalName.RoundChanged, _roundNumber);
            GlobalConfig.Instance.CurrentUI?.SetRound(_roundNumber);
        }
        
        EmitSignal(SignalName.PlayerTurnChanged, _players[_currentPlayerIdx].Id);
        GlobalConfig.Instance.CurrentUI?.SetActivePlayer(_players[_currentPlayerIdx].Id);
        
        // Reset dart display for new round
        for (int i = 1; i <= 3; i++)
        {
            EmitSignal(SignalName.DartThrown, i, "-");
            GlobalConfig.Instance.CurrentUI?.SetDartResult(i, "-");
        }
    }
}
