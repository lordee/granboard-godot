using Godot;
using System;
using System.Collections.Generic;

public partial class Menu : Control
{
    private OptionButton _gameTypeSelect;
    private ItemList _playerList;
    private Button _startButton;

    public override void _Ready()
    {
        _gameTypeSelect = GetNode<OptionButton>("%GameTypeSelect");
        _playerList = GetNode<ItemList>("%PlayerList");
        _startButton = GetNode<Button>("%StartButton");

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

        NetworkManager.Instance.PeerConnected += OnPeerConnected;
        
        RefreshPlayerList();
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
        RefreshPlayerList();
    }

    private void OnPeerConnected(long id)
    {
        RefreshPlayerList();
    }

    private void RefreshPlayerList()
    {
        _playerList.Clear();
        _playerList.AddItem(GlobalConfig.Instance.AutodartsUsername ?? "Me (You)");
        
        // In a real app we'd sync names, for now just show peer IDs
        if (Multiplayer.MultiplayerPeer != null)
        {
            foreach (var id in Multiplayer.GetPeers())
            {
                _playerList.AddItem($"Peer {id}");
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
