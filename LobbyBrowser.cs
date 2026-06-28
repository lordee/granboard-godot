using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class LobbyBrowser : Control
{
    private VBoxContainer _lobbyList;
    private LineEdit _lobbyNameInput;
    private Button _createButton;
    private Button _refreshButton;
    private Button _backButton;
    private Label _statusLabel;

    private string _publicIp = "";

    public override void _Ready()
    {
        _lobbyList = GetNode<VBoxContainer>("%LobbyList");
        _lobbyNameInput = GetNode<LineEdit>("%LobbyNameInput");
        _createButton = GetNode<Button>("%CreateButton");
        _refreshButton = GetNode<Button>("%RefreshButton");
        _backButton = GetNode<Button>("%BackButton");
        _statusLabel = GetNode<Label>("%StatusLabel");

        _createButton.Pressed += OnCreatePressed;
        _refreshButton.Pressed += OnRefreshPressed;
        _backButton.Pressed += () => GlobalConfig.Instance.PopScene();

        NetdartsService.Instance.LobbiesReceived += OnLobbiesReceived;
        NetdartsService.Instance.LobbyCreated += OnLobbyCreated;
        NetdartsService.Instance.LobbyJoinReceived += OnLobbyJoinReceived;
        NetdartsService.Instance.PublicIpReceived += (ip) => {
            _publicIp = ip;
            _statusLabel.Text = $"Public IP: {_publicIp}";
            OnRefreshPressed();
        };

        NetdartsService.Instance.FetchPublicIp();
    }

    public override void _ExitTree()
    {
        NetdartsService.Instance.LobbiesReceived -= OnLobbiesReceived;
        NetdartsService.Instance.LobbyCreated -= OnLobbyCreated;
        NetdartsService.Instance.LobbyJoinReceived -= OnLobbyJoinReceived;
    }

    private void OnRefreshPressed()
    {
        _statusLabel.Text = "Refreshing lobbies...";
        NetdartsService.Instance.ListLobbies();
    }

    private void OnLobbiesReceived(Godot.Collections.Array lobbies)
    {
        _statusLabel.Text = $"Found {lobbies.Count} lobbies.";
        foreach (Node child in _lobbyList.GetChildren()) child.QueueFree();

        foreach (var item in lobbies)
        {
            var lobby = (Godot.Collections.Dictionary)item;
            AddLobbyItem(lobby);
        }
    }

    private void AddLobbyItem(Godot.Collections.Dictionary lobby)
    {
        var panel = new PanelContainer();
        var hbox = new HBoxContainer();
        hbox.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        panel.AddChild(hbox);

        var nameLabel = new Label();
        nameLabel.Text = lobby["name"].AsString();
        nameLabel.SizeFlagsHorizontal = SizeFlags.ExpandFill;
        hbox.AddChild(nameLabel);

        var typeLabel = new Label();
        typeLabel.Text = lobby["game_type"].AsString();
        typeLabel.CustomMinimumSize = new Vector2(80, 0);
        hbox.AddChild(typeLabel);

        var playersLabel = new Label();
        playersLabel.Text = $"{lobby["current_players"].AsInt32()}/{lobby["max_players"].AsInt32()}";
        playersLabel.CustomMinimumSize = new Vector2(60, 0);
        hbox.AddChild(playersLabel);

        var joinBtn = new Button();
        joinBtn.Text = "Join";
        int id = lobby["id"].AsInt32();
        joinBtn.Pressed += () => JoinLobby(id);
        hbox.AddChild(joinBtn);

        _lobbyList.AddChild(panel);
    }

    private void OnCreatePressed()
    {
        var activeProfile = GlobalConfig.Instance.GetActiveProfile();
        if (activeProfile == null || string.IsNullOrEmpty(activeProfile.NetdartsToken))
        {
            _statusLabel.Text = "You must be logged in to NetDarts to create a lobby!";
            _statusLabel.Modulate = Colors.Red;
            return;
        }

        string name = _lobbyNameInput.Text.Trim();
        if (string.IsNullOrEmpty(name)) return;

        string publicAddr = $"{_publicIp}:{GlobalConfig.Instance.ServerPort}";
        NetdartsService.Instance.CreateLobby(
            activeProfile.NetdartsToken,
            name,
            GlobalConfig.Instance.GameType,
            publicAddr,
            2 // Default max players
        );
        _statusLabel.Text = "Creating lobby...";
    }

    private void OnLobbyCreated(int lobbyId)
    {
        _statusLabel.Text = $"Lobby {lobbyId} created! Starting host...";
        NetworkManager.Instance.Host(GlobalConfig.Instance.ServerPort);
        GlobalConfig.Instance.PopScene();
    }

    private void JoinLobby(int lobbyId)
    {
        var activeProfile = GlobalConfig.Instance.GetActiveProfile();
        if (activeProfile == null || string.IsNullOrEmpty(activeProfile.NetdartsToken))
        {
            _statusLabel.Text = "You must be logged in to NetDarts to join!";
            _statusLabel.Modulate = Colors.Red;
            return;
        }

        string myAddr = $"{_publicIp}:{GlobalConfig.Instance.ServerPort}"; // Use same port for punch-back
        NetdartsService.Instance.JoinLobby(activeProfile.NetdartsToken, lobbyId, myAddr);
        _statusLabel.Text = "Joining lobby...";
    }

    private void OnLobbyJoinReceived(string hostAddr)
    {
        _statusLabel.Text = $"Received host address: {hostAddr}. Connecting...";
        string[] parts = hostAddr.Split(':');
        if (parts.Length == 2)
        {
            string ip = parts[0];
            int port = int.Parse(parts[1]);
            NetworkManager.Instance.Join(ip, port);
            GlobalConfig.Instance.PopScene();
        }
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GlobalConfig.Instance.PopScene();
        }
    }
}
