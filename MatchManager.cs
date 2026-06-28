using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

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

    private List<UserProfile> _playerProfiles = new List<UserProfile>();
    private List<Player> _players = new List<Player>();
    private Dictionary<int, long> _playerToPeerMap = new Dictionary<int, long>();
    private int _currentPlayerIdx = 0;
    private int _dartsThrownThisRound = 0;
    private int _roundNumber = 1;
    private int _scoreThisRound = 0;
    private int _marksThisRound = 0;
    private List<GranBoardCodes> _hitsThisRound = new List<GranBoardCodes>();
    private List<NetdartsThrow> _matchThrows = new List<NetdartsThrow>();
    private GameRules _rules;
    private bool _initialized = false;
    private bool _gameEndedNormally = false;

    // Turn-based stats for averages
    private Dictionary<int, int> _playerRoundsCount = new Dictionary<int, int>();
    private Dictionary<int, long> _playerTotalMarksOrPoints = new Dictionary<int, long>();

    public override void _Ready()
    {
        GD.Print("MatchManager: _Ready");
        GlobalConfig.Instance.CurrentMatchManager = this;
        CallDeferred(nameof(DeferredStart));
    }

    public override void _ExitTree()
    {
        if (!_gameEndedNormally && _initialized && _rules != null)
        {
            RecordMatchResult(null, true); // Abandoned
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
            var selectedProfiles = new List<UserProfile>();
            // Add my profile
            var myProfile = config.GetActiveProfile();
            if (myProfile != null) selectedProfiles.Add(myProfile);

            // Add other selected local profiles/guests
            int guestCount = 1;
            foreach (var id in config.SelectedProfileIds)
            {
                if (id == "guest")
                {
                    selectedProfiles.Add(UserProfile.CreateGuest(guestCount++));
                }
                else
                {
                    var p = config.Profiles.FirstOrDefault(prof => prof.Id == id);
                    if (p != null) selectedProfiles.Add(p);
                }
            }
            
            StartMatch(config.GameType ?? "501", selectedProfiles);
        }
    }

    public void StartMatch(string type, List<UserProfile> profiles)
    {
        GD.Print($"MatchManager: Starting match of type {type} with {profiles.Count} players");
        if (Multiplayer.MultiplayerPeer != null && !Multiplayer.IsServer()) return;

        _playerProfiles.Clear();
        _playerToPeerMap.Clear();
        
        if (Multiplayer.MultiplayerPeer != null && Multiplayer.IsServer())
        {
            var aggregatedProfiles = new List<UserProfile>();
            int playerIdx = 0;
            
            foreach (var peerId in NetworkManager.Instance.LobbyProfiles.Keys)
            {
                var peerProfs = NetworkManager.Instance.LobbyProfiles[peerId];
                foreach (var p in peerProfs)
                {
                    _playerProfiles.Add(p);
                    _playerToPeerMap[playerIdx] = peerId;
                    aggregatedProfiles.Add(p);
                    playerIdx++;
                }
            }
            
            var data = new Godot.Collections.Array();
            foreach (var p in aggregatedProfiles)
            {
                data.Add(p.ToGodotDictionary());
            }
            Rpc(nameof(SyncStartMatch), type, data);
        }
        else
        {
            _playerProfiles = profiles;
        }
        
        LocalStartMatch(type);
    }

    [Rpc(MultiplayerApi.RpcMode.Authority, TransferMode = MultiplayerPeer.TransferModeEnum.Reliable)]
    private void SyncStartMatch(string type, Godot.Collections.Array profileData)
    {
        GD.Print("MatchManager: SyncStartMatch received from server");
        _playerProfiles.Clear();
        foreach (var item in profileData)
        {
            _playerProfiles.Add(UserProfile.FromGodotDictionary((Godot.Collections.Dictionary)item));
        }
        LocalStartMatch(type);
    }

    private void LocalStartMatch(string type)
    {
        GD.Print($"MatchManager: Local match setup for {type}");
        _players.Clear();
        _playerRoundsCount.Clear();
        _playerTotalMarksOrPoints.Clear();
        _matchThrows.Clear();

        for (int i = 0; i < _playerProfiles.Count; i++)
        {
            _players.Add(new Player(i, _playerProfiles[i].Name, _playerProfiles[i].BackendId));
            _playerRoundsCount[i] = 0;
            _playerTotalMarksOrPoints[i] = 0;
        }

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
        _gameEndedNormally = false;
        _initialized = true;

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
        
        // Record throw for backend stats
        var (val, mult) = DartUtils.GetPoints(code);
        _matchThrows.Add(new NetdartsThrow
        {
            user_id = currentPlayer.BackendId,
            value = val,
            multiplier = mult,
            round_number = _roundNumber,
            dart_number = _dartsThrownThisRound + 1,
            is_bust = !valid
        });
        
        if (valid)
        {
            if (_rules is ZeroOneRules)
            {
                _scoreThisRound += (previousScore - currentPlayer.Score);
            }
            else // Cricket
            {
                _marksThisRound += mult;
                _scoreThisRound += (currentPlayer.Score - previousScore);
            }
        }
        else
        {
            _scoreThisRound = 0; 
            _marksThisRound = 0;
        }
        
        _dartsThrownThisRound++;
        _hitsThisRound.Add(code);
        
        if (GlobalConfig.Instance.CurrentUI != null)
        {
            GlobalConfig.Instance.CurrentUI.SetDartResult(_dartsThrownThisRound, dartDisplay);
            GlobalConfig.Instance.CurrentUI.UpdateScore(currentPlayer.Id, currentPlayer.Score);
            GlobalConfig.Instance.CurrentUI.SetStatus(_rules is CricketRules ? $"Marks: {_marksThisRound}" : $"Round Score: {_scoreThisRound}");
        }

        EmitSignal(SignalName.DartThrown, _dartsThrownThisRound, dartDisplay);
        EmitSignal(SignalName.ScoreUpdated, currentPlayer.Id, currentPlayer.Score);

        if (_rules.IsFinished(_players, out Player winner))
        {
            _gameEndedNormally = true;
            EmitSignal(SignalName.GameFinished, winner.Name);
            GlobalConfig.Instance.CurrentUI?.ShowWinner(winner.Name);
            
            RecordMatchResult(winner.Id, false);
            _rules = null;
            return;
        }

        if (!valid)
        {
            _dartsThrownThisRound = 3; 
        }
    }

    private void RecordMatchResult(int? winnerId, bool abandoned)
    {
        GD.Print($"MatchManager: Recording match result. Winner: {winnerId}, Abandoned: {abandoned}");
        string gameType = _rules is CricketRules ? "Cricket" : "01";

        List<int> winners = new List<int>();
        List<int> losers = new List<int>();
        string scoreDisplay = "";

        if (_players.Count >= 2)
        {
            scoreDisplay = $"{_players[0].Score} - {_players[1].Score}";
        }

        for (int i = 0; i < _playerProfiles.Count; i++)
        {
            var profile = _playerProfiles[i];
            
            if (winnerId.HasValue && winnerId.Value == i)
            {
                if (profile.BackendId > 0) winners.Add(profile.BackendId);
            }
            else
            {
                if (profile.BackendId > 0) losers.Add(profile.BackendId);
            }

            if (profile.IsGuest) continue;

            bool won = winnerId.HasValue && winnerId.Value == i;
            int rounds = _playerRoundsCount[i];
            long pointsOrMarks = _playerTotalMarksOrPoints[i];

            var localProfile = GlobalConfig.Instance.Profiles.FirstOrDefault(p => p.Id == profile.Id);
            if (localProfile != null)
            {
                localProfile.AddMatchResult(won, abandoned, gameType, rounds, pointsOrMarks);
            }
        }

        GlobalConfig.Instance.SaveProfiles();

        // Submit to backend if we are host and have a token
        if (Multiplayer.MultiplayerPeer == null || Multiplayer.IsServer())
        {
            var activeProfile = GlobalConfig.Instance.GetActiveProfile();
            if (activeProfile != null && !string.IsNullOrEmpty(activeProfile.NetdartsToken))
            {
                NetdartsService.Instance.SubmitMatchResult(
                    activeProfile.NetdartsToken,
                    winners,
                    losers,
                    gameType,
                    scoreDisplay,
                    _matchThrows
                );
            }
        }
    }

    private void NextTurn()
    {
        CheckForCelebrations();

        // Accumulate stats for the player who just finished
        _playerRoundsCount[_currentPlayerIdx]++;
        _playerTotalMarksOrPoints[_currentPlayerIdx] += (_rules is CricketRules ? _marksThisRound : _scoreThisRound);

        _dartsThrownThisRound = 0;
        _scoreThisRound = 0;
        _marksThisRound = 0;
        _hitsThisRound.Clear();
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
        GlobalConfig.Instance.CurrentUI?.SetStatus(""); 
        
        for (int i = 1; i <= 3; i++)
        {
            EmitSignal(SignalName.DartThrown, i, "-");
            GlobalConfig.Instance.CurrentUI?.SetDartResult(i, "-");
        }
    }

    private void CheckForCelebrations()
    {
        if (_hitsThisRound.Count < 3) return;

        bool isCricket = _rules is CricketRules;
        var currentPlayer = _players[_currentPlayerIdx];

        // 1. Hat Trick & Black Hat
        int bulls = 0;
        int doubleBulls = 0;
        foreach (var h in _hitsThisRound)
        {
            if (h == GranBoardCodes.DB) { bulls++; doubleBulls++; }
            else if (h == GranBoardCodes.SB) { bulls++; }
        }

        if (doubleBulls == 3) ShowCelebration("BLACK HAT");
        else if (bulls == 3) ShowCelebration("HAT TRICK");

        // 2. Tons (for 01 games)
        if (!isCricket)
        {
            if (_scoreThisRound >= 151 && _scoreThisRound <= 180) ShowCelebration("HIGH TON");
            else if (_scoreThisRound >= 100 && _scoreThisRound <= 150) ShowCelebration("LOW TON");
        }

        // 3. Three in a Bed
        var firstHit = DartUtils.GetPoints(_hitsThisRound[0]);
        bool sameSegment = true;
        foreach (var h in _hitsThisRound)
        {
            var p = DartUtils.GetPoints(h);
            if (p.value != firstHit.value || p.value == 0 || p.value == 25) { sameSegment = false; break; }
        }
        if (sameSegment) ShowCelebration("THREE IN A BED");

        // 4. Cricket specific
        if (isCricket)
        {
            int marks = 0;
            HashSet<int> triplesHit = new HashSet<int>();
            
            // We need to know what was closed BEFORE this turn to detect White Horse correctly
            // But for simplicity, we'll check if they are triples and different
            int differentTriples = 0;
            foreach (var h in _hitsThisRound)
            {
                var (val, mult) = DartUtils.GetPoints(h);
                marks += mult;
                if (mult == 3 && val != 25)
                {
                    if (!triplesHit.Contains(val))
                    {
                        differentTriples++;
                        triplesHit.Add(val);
                    }
                }
            }

            if (differentTriples == 3) ShowCelebration("WHITE HORSE");
            else if (marks >= 9) ShowCelebration("9-COUNT");
            else if (marks >= 7) ShowCelebration("7-COUNT");
        }
    }

    private void ShowCelebration(string text)
    {
        GD.Print($"CELEBRATION: {text}");
        GlobalConfig.Instance.CurrentUI?.ShowCelebration(text);
    }
}
