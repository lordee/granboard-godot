using Godot;
using System;
using System.Collections.Generic;

public partial class GameUI : Control
{
    private VBoxContainer _playerList;
    private Label[] _dartLabels = new Label[3];
    private Label _statusLabel;
    private Dictionary<int, Label> _playerScoreLabels = new Dictionary<int, Label>();
    private Dictionary<int, PanelContainer> _playerPanels = new Dictionary<int, PanelContainer>();

    public override void _Ready()
    {
        _playerList = GetNode<VBoxContainer>("%PlayerList");
        _dartLabels[0] = GetNode<Label>("%Dart1");
        _dartLabels[1] = GetNode<Label>("%Dart2");
        _dartLabels[2] = GetNode<Label>("%Dart3");
        _statusLabel = GetNode<Label>("%StatusLabel");
    }

    public void SetupPlayers(List<string> names)
    {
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
            scoreLabel.AddThemeFontSizeOverride("font_size", 32);
            hbox.AddChild(scoreLabel);

            _playerList.AddChild(panel);
            _playerScoreLabels[i] = scoreLabel;
            _playerPanels[i] = panel;
        }
    }

    public void UpdateScore(int playerId, int score)
    {
        if (_playerScoreLabels.ContainsKey(playerId))
        {
            _playerScoreLabels[playerId].Text = score.ToString();
        }
    }

    public void SetActivePlayer(int playerId)
    {
        foreach (var kvp in _playerPanels)
        {
            var style = new StyleBoxFlat();
            if (kvp.Key == playerId)
            {
                style.BgColor = new Color(0.2f, 0.4f, 0.2f);
            }
            else
            {
                style.BgColor = new Color(0.1f, 0.1f, 0.1f);
            }
            kvp.Value.AddThemeStyleboxOverride("panel", style);
        }
    }

    public void SetDartResult(int dartNum, string result)
    {
        if (dartNum >= 1 && dartNum <= 3)
        {
            _dartLabels[dartNum - 1].Text = result;
        }
    }

    public void ShowWinner(string name)
    {
        _statusLabel.Text = $"WINNER: {name}!";
        _statusLabel.AddThemeColorOverride("font_color", Colors.Yellow);
    }
}
