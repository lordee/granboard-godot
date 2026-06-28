using Godot;
using System;
using System.Collections.Generic;

public partial class GameUI : Control
{
    private VBoxContainer _playerList;
    private Label _roundLabel;
    private Label _activePlayerLabel;
    private Label _activeThrowerLabel;
    private Label _bigScoreLabel;
    private Label[] _dartLabels = new Label[3];
    private Label _statusLabel;
    private Dictionary<int, Label> _playerScoreLabels = new Dictionary<int, Label>();
    private Dictionary<int, PanelContainer> _playerPanels = new Dictionary<int, PanelContainer>();
    private Dictionary<int, Dictionary<int, Label>> _playerCricketLabels = new Dictionary<int, Dictionary<int, Label>>();
    private List<string> _playerNames = new List<string>();
    private int _activePlayerId = -1;
    private Label _celebrationLabel;
    private Timer _celebrationTimer;
    private HBoxContainer _cricketContainer;
    private bool _isCricket = false;

    private readonly int[] _cricketNumbers = { 20, 19, 18, 17, 16, 15, 25 };

    public override void _Ready()
    {
        GlobalConfig.Instance.CurrentUI = this;
        _playerList = GetNode<VBoxContainer>("%PlayerList");
        _roundLabel = GetNodeOrNull<Label>("%RoundLabel");
        _activePlayerLabel = GetNodeOrNull<Label>("%ActivePlayerLabel");
        _activeThrowerLabel = GetNodeOrNull<Label>("%ActiveThrowerLabel");
        _bigScoreLabel = GetNodeOrNull<Label>("%BigScoreLabel");

        _dartLabels[0] = GetNode<Label>("%Dart1");
        _dartLabels[1] = GetNode<Label>("%Dart2");
        _dartLabels[2] = GetNode<Label>("%Dart3");
        _statusLabel = GetNode<Label>("%StatusLabel");

        _celebrationLabel = new Label();
        _celebrationLabel.HorizontalAlignment = HorizontalAlignment.Center;
        _celebrationLabel.VerticalAlignment = VerticalAlignment.Center;
        _celebrationLabel.AddThemeFontSizeOverride("font_size", 64);
        _celebrationLabel.AddThemeColorOverride("font_outline_color", Colors.Black);
        _celebrationLabel.AddThemeConstantOverride("outline_size", 12);
        _celebrationLabel.SetAnchorsAndOffsetsPreset(LayoutPreset.Center);
        _celebrationLabel.Hide();
        AddChild(_celebrationLabel);

        _celebrationTimer = new Timer();
        _celebrationTimer.OneShot = true;
        _celebrationTimer.WaitTime = 2.5f;
        _celebrationTimer.Timeout += () => _celebrationLabel.Hide();
        AddChild(_celebrationTimer);

        _cricketContainer = new HBoxContainer();
        _cricketContainer.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _cricketContainer.SizeFlagsVertical = SizeFlags.ExpandFill;
        _cricketContainer.Alignment = BoxContainer.AlignmentMode.Center;
        _cricketContainer.Hide();
        
        // Find the HBoxContainer that contains PlayerList and RoundInfo
        var hbox = GetNode<HBoxContainer>("MarginContainer/VBoxContainer/HBoxContainer");
        // Insert cricket container in the middle
        hbox.AddChild(_cricketContainer);
        hbox.MoveChild(_cricketContainer, 1);
    }

    public void SetupPlayers(List<string> names)
    {
        GD.Print($"UI: Setting up {names.Count} players");
        _playerNames = new List<string>(names);
        foreach (Node child in _playerList.GetChildren()) child.QueueFree();
        foreach (Node child in _cricketContainer.GetChildren()) child.QueueFree();
        
        _playerScoreLabels.Clear();
        _playerPanels.Clear();
        _playerCricketLabels.Clear();

        _isCricket = GlobalConfig.Instance.GameType == "Cricket";
        _cricketContainer.Visible = _isCricket;
        var dartboard = GlobalConfig.Instance.CurrentDartboard as Node2D;
        if (dartboard != null) dartboard.Visible = !_isCricket;

        if (_isCricket)
        {
            SetupCricketUI(names);
        }

        for (int i = 0; i < names.Count; i++)
        {
            var panel = new PanelContainer();
            var margin = new MarginContainer();
            margin.AddThemeConstantOverride("margin_left", 10);
            margin.AddThemeConstantOverride("margin_right", 10);
            panel.AddChild(margin);
            
            var hbox = new HBoxContainer();
            margin.AddChild(hbox);

            var nameLabel = new Label();
            nameLabel.Text = names[i];
            nameLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            hbox.AddChild(nameLabel);

            var scoreLabel = new Label();
            scoreLabel.Text = "0";
            scoreLabel.AddThemeFontSizeOverride("font_size", 24);
            hbox.AddChild(scoreLabel);

            _playerList.AddChild(panel);
            _playerScoreLabels[i] = scoreLabel;
            _playerPanels[i] = panel;
        }
    }

    private void SetupCricketUI(List<string> names)
    {
        // Header column with numbers
        var labelCol = new VBoxContainer();
        labelCol.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        _cricketContainer.AddChild(labelCol);
        
        var spacer = new Control();
        spacer.CustomMinimumSize = new Vector2(0, 30);
        labelCol.AddChild(spacer);

        foreach (var num in _cricketNumbers)
        {
            var l = new Label();
            l.Text = num == 25 ? "BULL" : num.ToString();
            l.HorizontalAlignment = HorizontalAlignment.Center;
            l.AddThemeFontSizeOverride("font_size", 32);
            l.SizeFlagsVertical = SizeFlags.ExpandFill;
            labelCol.AddChild(l);
        }

        // Columns for each player
        for (int pIdx = 0; pIdx < names.Count; pIdx++)
        {
            var pCol = new VBoxContainer();
            pCol.SizeFlagsHorizontal = SizeFlags.ExpandFill;
            _cricketContainer.AddChild(pCol);

            var nameLabel = new Label();
            nameLabel.Text = names[pIdx];
            nameLabel.HorizontalAlignment = HorizontalAlignment.Center;
            nameLabel.ClipText = true;
            pCol.AddChild(nameLabel);

            _playerCricketLabels[pIdx] = new Dictionary<int, Label>();

            foreach (var num in _cricketNumbers)
            {
                var l = new Label();
                l.Text = "0";
                l.HorizontalAlignment = HorizontalAlignment.Center;
                l.AddThemeFontSizeOverride("font_size", 32);
                l.SizeFlagsVertical = SizeFlags.ExpandFill;
                pCol.AddChild(l);
                _playerCricketLabels[pIdx][num] = l;
                UpdateCricketLabel(pIdx, num, 0);
            }
        }
    }

    public void UpdateCricketScore(int playerId, int number, int hits)
    {
        if (_playerCricketLabels.ContainsKey(playerId) && _playerCricketLabels[playerId].ContainsKey(number))
        {
            UpdateCricketLabel(playerId, number, hits);
        }
    }

    private void UpdateCricketLabel(int playerId, int number, int hits)
    {
        // First update the specific label's text so we can check it
        var targetLabel = _playerCricketLabels[playerId][number];
        if (hits == 0) targetLabel.Text = "0";
        else if (hits == 1) targetLabel.Text = "/";
        else if (hits == 2) targetLabel.Text = "X";
        else targetLabel.Text = "ⓧ";

        // Now check all players for this number to see if it's closed by everyone
        int closedCount = 0;
        foreach (var pDict in _playerCricketLabels.Values)
        {
            if (pDict.ContainsKey(number) && pDict[number].Text == "ⓧ")
            {
                closedCount++;
            }
        }

        bool isFullyClosed = closedCount >= 2 && closedCount == _playerNames.Count;
        // The requirement says "2 or more players have 3 hits and have closed the number"
        // In darts, a number is "closed" globally when everyone has hit it.
        // I will follow the user's specific "2 or more" instruction for the color change.
        bool shouldShowGlobalClosed = closedCount >= 2;

        foreach (var pDict in _playerCricketLabels.Values)
        {
            if (pDict.ContainsKey(number))
            {
                var label = pDict[number];
                string txt = label.Text;

                if (txt == "0")
                {
                    label.Modulate = shouldShowGlobalClosed ? new Color(0.3f, 0.1f, 0.1f) : new Color(0.4f, 0.4f, 0.4f);
                }
                else if (txt == "/" || txt == "X")
                {
                    label.Modulate = shouldShowGlobalClosed ? new Color(0.8f, 0.4f, 0.4f) : Colors.White;
                }
                else // ⓧ
                {
                    label.Modulate = shouldShowGlobalClosed ? Colors.Red : Colors.Green;
                }
            }
        }
    }

    public void UpdateScore(int playerId, int score)
    {
        GD.Print($"UI: Updating score for player {playerId} to {score}");
        if (_playerScoreLabels.ContainsKey(playerId))
        {
            _playerScoreLabels[playerId].Text = score.ToString();
        }
        
        if (playerId == _activePlayerId && _bigScoreLabel != null)
        {
            _bigScoreLabel.Text = score.ToString();
        }
    }

    public void SetActivePlayer(int playerId)
    {
        GD.Print($"UI: Setting active player to {playerId}");
        _activePlayerId = playerId;
        if (playerId >= 0 && playerId < _playerNames.Count)
        {
            string name = _playerNames[playerId].ToUpper();
            if (_activePlayerLabel != null) _activePlayerLabel.Text = name;
            if (_activeThrowerLabel != null) _activeThrowerLabel.Text = $"THROWER: {name}";
        }

        foreach (var kvp in _playerPanels)
        {
            var style = new StyleBoxFlat();
            style.ContentMarginLeft = 10;
            style.ContentMarginRight = 10;
            style.ContentMarginTop = 5;
            style.ContentMarginBottom = 5;

            if (kvp.Key == playerId)
            {
                style.BgColor = new Color(0.2f, 0.6f, 0.2f);
                if (_bigScoreLabel != null && _playerScoreLabels.ContainsKey(playerId))
                {
                    _bigScoreLabel.Text = _playerScoreLabels[playerId].Text;
                }
            }
            else
            {
                style.BgColor = new Color(0.1f, 0.1f, 0.1f, 0.7f);
            }
            kvp.Value.AddThemeStyleboxOverride("panel", style);
        }
    }

    public void SetRound(int round)
    {
        GD.Print($"UI: Round set to {round}");
        if (_roundLabel != null) _roundLabel.Text = $"ROUND {round}";
    }

    public void SetDartResult(int dartNum, string result)
    {
        GD.Print($"UI: Dart {dartNum} result: {result}");
        if (dartNum >= 1 && dartNum <= 3)
        {
            _dartLabels[dartNum - 1].Text = result;
            _dartLabels[dartNum - 1].Modulate = result == "BUST!" ? Colors.Red : Colors.White;
        }
    }

    public void ShowWinner(string name)
    {
        if (_statusLabel != null)
        {
            _statusLabel.Text = $"WINNER: {name}!";
            _statusLabel.AddThemeColorOverride("font_color", Colors.Yellow);
        }
    }

    public void SetStatus(string text)
    {
        if (_statusLabel != null)
        {
            _statusLabel.Text = text;
            _statusLabel.AddThemeColorOverride("font_color", Colors.White);
        }
    }

    public void ShowCelebration(string text)
    {
        _celebrationLabel.Text = text;
        _celebrationLabel.Show();
        _celebrationTimer.Start();
        
        // Simple scale effect
        var tween = CreateTween();
        _celebrationLabel.Scale = new Vector2(0.5f, 0.5f);
        _celebrationLabel.PivotOffset = _celebrationLabel.Size / 2;
        tween.TweenProperty(_celebrationLabel, "scale", new Vector2(1.2f, 1.2f), 0.2f).SetTrans(Tween.TransitionType.Back);
        tween.TweenProperty(_celebrationLabel, "scale", new Vector2(1.0f, 1.0f), 0.1f);
    }
}
