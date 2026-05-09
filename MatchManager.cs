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
    private int _scoreThisRound = 0;
    private GameRules _rules;
    private bool _initialized = false;

    public override void _Ready()
    {
        GD.Print("MatchManager: _Ready");
        GlobalConfig.Instance.CurrentMatchManager = this;
    }

    public override void _Process(double delta)
    {
        if (!_initialized)
        {
            if (GlobalConfig.Instance != null)
            {
                _initialized = true;
                GD.Print("MatchManager: Initializing match via _Process...");
                DeferredStart();
            }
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

        if (Multiplayer.MultiplayerPeer == null || Multiplayer.IsServer())
        {
            List<string> players = new List<string> { config.DisplayName ?? config.AutodartsUsername ?? "Player 1" };
            players.AddRange(config.LocalPlayers);
            
            StartMatch(config.GameType ?? "501", players);
        }
    }

    public void StartMatch(string type, List<string> playerNames)
    {
        GD.Print($"MatchManager: Starting match of type {type} with {playerNames.Count} players");
        if (Multiplayer.MultiplayerPeer != null && !Multiplayer.IsServer()) return;

        _players.Clear();
        _playerToPeerMap.Clear();
        
        // This method is called with a flat list of names on the server.
        // We need to rebuild the playerToPeerMap based on the lobby.
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
        {
            var aggregatedNames = new List<string>();
            int playerIdx = 0;
            
            // Iterate lobby players to maintain peer ordering
            foreach (var peerId in NetworkManager.Instance.LobbyPlayers.Keys)
            {
                var names = NetworkManager.Instance.LobbyPlayers[peerId];
                foreach (var name in names)
                {
                    _players.Add(new Player(playerIdx, name));
                    _playerToPeerMap[playerIdx] = peerId;
                    aggregatedNames.Add(name);
                    playerIdx++;
                }
            }
            
            Rpc(nameof(SyncStartMatch), type, aggregatedNames.ToArray());
        }
        else
        {
            // Local play
            for (int i = 0; i < playerNames.Count; i++)
            {
                _players.Add(new Player(i, playerNames[i]));
            }
        }
        
        LocalStartMatch(type);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SyncStartMatch(string type, string[] playerNames)
    {
        GD.Print("MatchManager: SyncStartMatch received from server");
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
        return true; // Fallback
    }

    public bool IsFinished()
    {
        return _rules == null && _initialized;
    }

    public void ProcessHit(GranBoardCodes code)
    {
        GD.Print($"MatchManager: Processing hit {code}");
        if (_rules == null) 
        {
            GD.PrintErr("MatchManager: _rules is NULL!");
            return;
        }
        
        if (code == GranBoardCodes.BUTTON)
        {
            if (_dartsThrownThisRound > 0)
            {
                GD.Print("MatchManager: Button pressed, ending turn");
                NextTurn();
            }
            return;
        }

        if (_dartsThrownThisRound >= 3) 
        {
            GD.Print("MatchManager: Already thrown 3 darts, ignoring hit until button press");
            return;
        }

        var currentPlayer = _players[_currentPlayerIdx];
        int previousScore = currentPlayer.Score;
        string message;
        
        bool valid = _rules.HandleThrow(currentPlayer, code, out message);
        string dartDisplay = valid ? code.ToString() : "BUST!";
        
        if (valid)
        {
            if (_rules is ZeroOneRules)
            {
                _scoreThisRound += (previousScore - currentPlayer.Score);
            }
            else // Cricket or others
            {
                _scoreThisRound += (currentPlayer.Score - previousScore);
            }
        }
        else
        {
            _scoreThisRound = 0; // Reset round score on bust
        }
        
        _dartsThrownThisRound++;
        GD.Print($"MatchManager: Dart {_dartsThrownThisRound}, result: {dartDisplay} ({message}), Round Score: {_scoreThisRound}");
        
        if (GlobalConfig.Instance.CurrentUI != null)
        {
            GlobalConfig.Instance.CurrentUI.SetDartResult(_dartsThrownThisRound, dartDisplay);
            GlobalConfig.Instance.CurrentUI.UpdateScore(currentPlayer.Id, currentPlayer.Score);
            // I'll update the status label with round score for now
            GlobalConfig.Instance.CurrentUI.SetStatus($"Round Score: {_scoreThisRound}");
        }

        EmitSignal(SignalName.DartThrown, _dartsThrownThisRound, dartDisplay);
        EmitSignal(SignalName.ScoreUpdated, currentPlayer.Id, currentPlayer.Score);

        if (_rules.IsFinished(_players, out Player winner))
        {
            EmitSignal(SignalName.GameFinished, winner.Name);
            GlobalConfig.Instance.CurrentUI?.ShowWinner(winner.Name);
            _rules = null;
            return;
        }

        if (!valid)
        {
            _dartsThrownThisRound = 3; 
        }
    }

    private void NextTurn()
    {
        _dartsThrownThisRound = 0;
        _scoreThisRound = 0;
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
        GlobalConfig.Instance.CurrentUI?.SetStatus(""); // Clear round score for next player
        
        for (int i = 1; i <= 3; i++)
        {
            EmitSignal(SignalName.DartThrown, i, "-");
            GlobalConfig.Instance.CurrentUI?.SetDartResult(i, "-");
        }
    }
}
