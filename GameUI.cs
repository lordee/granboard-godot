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
    private List<string> _playerNames = new List<string>();
    private int _activePlayerId = -1;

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
    }

    public void SetupPlayers(List<string> names)
    {
        GD.Print($"UI: Setting up {names.Count} players");
        _playerNames = new List<string>(names);
        foreach (Node child in _playerList.GetChildren()) child.QueueFree();
        _playerScoreLabels.Clear();
        _playerPanels.Clear();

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
}
