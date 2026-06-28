using Godot;
using System;
using System.Collections.Generic;

public partial class ProfileStats : Control
{
    private Label _profileNameLabel;
    private Label _gamesPlayedValue;
    private Label _winLossValue;
    private Label _abandonedValue;
    private Label _avgScoreValue;
    private Label _mprValue;
    private VBoxContainer _historyList;
    private Button _backButton;

    public override void _Ready()
    {
        _profileNameLabel = GetNode<Label>("%ProfileNameLabel");
        _gamesPlayedValue = GetNode<Label>("%GamesPlayedValue");
        _winLossValue = GetNode<Label>("%WinLossValue");
        _abandonedValue = GetNode<Label>("%AbandonedValue");
        _avgScoreValue = GetNode<Label>("%AvgScoreValue");
        _mprValue = GetNode<Label>("%MPRValue");
        _historyList = GetNode<VBoxContainer>("%HistoryList");
        _backButton = GetNode<Button>("%BackButton");

        _backButton.Pressed += () => GlobalConfig.Instance.PopScene();

        LoadProfileStats();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GlobalConfig.Instance.PopScene();
        }
    }

    private void LoadProfileStats()
    {
        string profileId = GlobalConfig.Instance.ActiveProfileId; // This is the profile we're viewing
        var profile = GlobalConfig.Instance.Profiles.Find(p => p.Id == profileId);

        if (profile == null) return;

        _profileNameLabel.Text = $"{profile.Name} Statistics";
        _gamesPlayedValue.Text = profile.TotalGames.ToString();
        _winLossValue.Text = $"{profile.Wins} / {profile.Losses}";
        _abandonedValue.Text = profile.Abandoned.ToString();
        _avgScoreValue.Text = profile.AverageScore01.ToString("F1");
        _mprValue.Text = profile.AverageMPR.ToString("F2");

        // Clear existing history
        foreach (Node child in _historyList.GetChildren())
        {
            child.QueueFree();
        }

        // Load history
        if (profile.MatchHistory != null)
        {
            foreach (var entry in profile.MatchHistory)
            {
                AddHistoryItem(entry);
            }
        }
    }

    private void AddHistoryItem(MatchHistoryEntry entry)
    {
        var panel = new PanelContainer();
        var margin = new MarginContainer();
        margin.AddThemeConstantOverride("margin_left", 10);
        margin.AddThemeConstantOverride("margin_right", 10);
        margin.AddThemeConstantOverride("margin_top", 5);
        margin.AddThemeConstantOverride("margin_bottom", 5);
        panel.AddChild(margin);

        var hbox = new HBoxContainer();
        margin.AddChild(hbox);

        var dateLabel = new Label();
        dateLabel.Text = entry.Date.ToString("yyyy-MM-dd HH:mm");
        dateLabel.CustomMinimumSize = new Vector2(150, 0);
        hbox.AddChild(dateLabel);

        var typeLabel = new Label();
        typeLabel.Text = entry.GameType;
        typeLabel.CustomMinimumSize = new Vector2(80, 0);
        hbox.AddChild(typeLabel);

        var resultLabel = new Label();
        if (entry.Abandoned)
        {
            resultLabel.Text = "ABANDONED";
            resultLabel.Modulate = Colors.Gray;
        }
        else
        {
            resultLabel.Text = entry.Won ? "WON" : "LOST";
            resultLabel.Modulate = entry.Won ? Colors.Green : Colors.Red;
        }
        resultLabel.CustomMinimumSize = new Vector2(100, 0);
        hbox.AddChild(resultLabel);

        var statLabel = new Label();
        string statType = entry.GameType == "Cricket" ? "Marks" : "Score";
        statLabel.Text = $"{statType}: {entry.ScoreOrMarks} (Rounds: {entry.Rounds})";
        statLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hbox.AddChild(statLabel);

        _historyList.AddChild(panel);
    }
}
