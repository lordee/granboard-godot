using Godot;
using System;
using System.Collections.Generic;

public partial class Menu : Control
{
    private OptionButton _gameTypeSelect;
    private ItemList _playerList;
    private Button _startButton;
    private LineEdit _newPlayerName;
    private Button _addPlayerButton;

    public override void _Ready()
    {
        _gameTypeSelect = GetNode<OptionButton>("%GameTypeSelect");
        _playerList = GetNode<ItemList>("%PlayerList");
        _startButton = GetNode<Button>("%StartButton");
        _newPlayerName = GetNode<LineEdit>("%NewPlayerName");
        _addPlayerButton = GetNode<Button>("%AddPlayerButton");

        // Populate Game Types
        _gameTypeSelect.Clear();
        _gameTypeSelect.AddItem("301");
        _gameTypeSelect.AddItem("501");
        _gameTypeSelect.AddItem("701");
        _gameTypeSelect.AddItem("Cricket");

        // Set current selection from config
        for (int i = 0; i < _gameTypeSelect.ItemCount; i++)
        {
            if (_gameTypeSelect.GetItemText(i) == GlobalConfig.Instance.GameType)
            {
                _gameTypeSelect.Select(i);
                break;
            }
        }

        GetNode<Button>("%SettingsButton").Pressed += OnSettingsPressed;
        _startButton.Pressed += OnStartPressed;
        GetNode<Button>("%ConnectButton").Pressed += OnConnectPressed;
        _addPlayerButton.Pressed += OnAddPlayerPressed;
        _newPlayerName.TextSubmitted += (text) => OnAddPlayerPressed();

        NetworkManager.Instance.LobbyUpdated += RefreshPlayerList;
        
        RefreshPlayerList();
    }

    private void OnAddPlayerPressed()
    {
        string name = _newPlayerName.Text.Trim();
        if (string.IsNullOrEmpty(name)) return;

        GlobalConfig.Instance.LocalPlayers.Add(name);
        _newPlayerName.Clear();
        
        SyncLocalPlayers();
        RefreshPlayerList();
    }

    private void SyncLocalPlayers()
    {
        var config = GlobalConfig.Instance;
        var names = new List<string>();
        names.Add(config.AutodartsUsername ?? "Host");
        names.AddRange(config.LocalPlayers);
        
        NetworkManager.Instance.UpdateLocalPlayers(names.ToArray());
    }

    private void OnConnectPressed()
    {
        var config = GlobalConfig.Instance;
        if (config.IsHost)
        {
            NetworkManager.Instance.Host(config.ServerPort);
        }
        else
        {
            NetworkManager.Instance.Join(config.ServerIp, config.ServerPort);
        }
        
        SyncLocalPlayers();
        RefreshPlayerList();
    }

    private void RefreshPlayerList()
    {
        _playerList.Clear();
        
        if (Multiplayer.MultiplayerPeer == null)
        {
            _playerList.AddItem(GlobalConfig.Instance.AutodartsUsername ?? "Me (You)");
            foreach (var p in GlobalConfig.Instance.LocalPlayers)
            {
                _playerList.AddItem(p + " (Local)");
            }
        }
        else
        {
            foreach (var id in NetworkManager.Instance.LobbyPlayers.Keys)
            {
                var names = NetworkManager.Instance.LobbyPlayers[id];
                foreach (var name in names)
                {
                    string suffix = (id == Multiplayer.GetUniqueId()) ? " (You)" : $" (Peer {id})";
                    _playerList.AddItem(name + suffix);
                }
            }
        }
        
        _startButton.Disabled = (Multiplayer.MultiplayerPeer != null && !Multiplayer.IsServer());
    }

    private void OnSettingsPressed()
    {
        GetTree().ChangeSceneToFile("res://Settings.tscn");
    }

    private void OnStartPressed()
    {
        GlobalConfig.Instance.GameType = _gameTypeSelect.GetItemText(_gameTypeSelect.Selected);
        
        // Start match will sync to clients
        GetTree().ChangeSceneToFile("res://main.tscn");
    }
}
