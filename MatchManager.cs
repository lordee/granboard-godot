using Godot;
using System;
using System.Collections.Generic;

public partial class MatchManager : Node
{
    [Signal] public delegate void PlayerTurnChangedEventHandler(int playerId);
    [Signal] public delegate void ScoreUpdatedEventHandler(int playerId, int score);
    [Signal] public delegate void DartThrownEventHandler(int dartNum, string result);
    [Signal] public delegate void GameFinishedEventHandler(string winnerName);

    private List<Player> _players = new List<Player>();
    private int _currentPlayerIdx = 0;
    private int _dartsThrownThisRound = 0;
    private GameRules _rules;

    public void StartMatch(string type, List<string> playerNames)
    {
        if (Multiplayer.MultiplayerPeer != null && !Multiplayer.IsServer()) return;

        _players.Clear();
        for (int i = 0; i < playerNames.Count; i++)
        {
            _players.Add(new Player(i, playerNames[i]));
        }

        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
        {
            Rpc(nameof(SyncStartMatch), type, playerNames.ToArray());
        }
        else
        {
            LocalStartMatch(type);
        }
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

        var ui = GetTree().Root.FindChild("GameUI", true, false) as GameUI;
        if (ui != null)
        {
            List<string> names = new List<string>();
            foreach (var p in _players) names.Add(p.Name);
            ui.SetupPlayers(names);
        }

        UpdateUI();
    }

    private void UpdateUI()
    {
        foreach (var p in _players)
        {
            EmitSignal(SignalName.ScoreUpdated, p.Id, p.Score);
        }
        EmitSignal(SignalName.PlayerTurnChanged, _players[_currentPlayerIdx].Id);
    }

    public void ProcessHit(GranBoardCodes code)
    {
        if (_rules == null) return;
        
        var currentPlayer = _players[_currentPlayerIdx];
        string message;
        bool valid = _rules.HandleThrow(currentPlayer, code, out message);
        
        _dartsThrownThisRound++;
        EmitSignal(SignalName.DartThrown, _dartsThrownThisRound, message);
        EmitSignal(SignalName.ScoreUpdated, currentPlayer.Id, currentPlayer.Score);

        if (_rules.IsFinished(_players, out Player winner))
        {
            EmitSignal(SignalName.GameFinished, winner.Name);
            _rules = null; // Stop processing
            return;
        }

        if (_dartsThrownThisRound >= 3 || !valid)
        {
            // Wait a bit before next turn so people can see the last dart? 
            // For now just immediate
            NextTurn();
        }
    }

    private void NextTurn()
    {
        _dartsThrownThisRound = 0;
        _currentPlayerIdx = (_currentPlayerIdx + 1) % _players.Count;
        EmitSignal(SignalName.PlayerTurnChanged, _players[_currentPlayerIdx].Id);
        
        // Reset dart display for new round
        for (int i = 1; i <= 3; i++)
        {
            EmitSignal(SignalName.DartThrown, i, "-");
        }
    }
}
