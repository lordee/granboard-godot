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
    private LineEdit _myNameInput;
    private Button _removePlayerButton;

    public override void _Ready()
    {
        _gameTypeSelect = GetNode<OptionButton>("%GameTypeSelect");
        _playerList = GetNode<ItemList>("%PlayerList");
        _startButton = GetNode<Button>("%StartButton");
        _newPlayerName = GetNode<LineEdit>("%NewPlayerName");
        _addPlayerButton = GetNode<Button>("%AddPlayerButton");
        _myNameInput = GetNodeOrNull<LineEdit>("%MyNameInput");
        _removePlayerButton = GetNodeOrNull<Button>("%RemovePlayerButton");

        if (_myNameInput != null)
        {
            _myNameInput.Text = GlobalConfig.Instance.DisplayName;
            _myNameInput.TextChanged += (text) => {
                GlobalConfig.Instance.DisplayName = text;
                SyncLocalPlayers();
                RefreshPlayerList();
            };
        }

        if (_removePlayerButton != null)
        {
            _removePlayerButton.Pressed += OnRemovePlayerPressed;
        }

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

    private void OnRemovePlayerPressed()
    {
        var selected = _playerList.GetSelectedItems();
        if (selected.Length == 0) return;

        int index = selected[0];
        string nameWithSuffix = _playerList.GetItemText(index);

        // We only allow removing our OWN local players.
        // If not networked, the list starts with DisplayName, then LocalPlayers.
        // If networked, it shows peer players too.

        if (Multiplayer.MultiplayerPeer == null)
        {
            if (index == 0) return; // Cannot remove self
            int localIdx = index - 1;
            if (localIdx >= 0 && localIdx < GlobalConfig.Instance.LocalPlayers.Count)
            {
                GlobalConfig.Instance.LocalPlayers.RemoveAt(localIdx);
            }
        }
        else
        {
            // Networked: find our own list in LobbyPlayers
            long myId = Multiplayer.GetUniqueId();
            if (NetworkManager.Instance.LobbyPlayers.TryGetValue(myId, out string[] myNames))
            {
                // Find where our names start in the ItemList
                int myStartIdx = -1;
                int currentItemIdx = 0;
                foreach (var id in NetworkManager.Instance.LobbyPlayers.Keys)
                {
                    if (id == myId) { myStartIdx = currentItemIdx; break; }
                    currentItemIdx += NetworkManager.Instance.LobbyPlayers[id].Length;
                }

                if (index > myStartIdx && index < myStartIdx + myNames.Length)
                {
                    // It's one of our local players (not index 0 of our names which is DisplayName)
                    int localIdx = index - myStartIdx - 1;
                    if (localIdx >= 0 && localIdx < GlobalConfig.Instance.LocalPlayers.Count)
                    {
                        GlobalConfig.Instance.LocalPlayers.RemoveAt(localIdx);
                    }
                }
            }
        }

        SyncLocalPlayers();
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
        names.Add(config.DisplayName ?? "Player");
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
            _playerList.AddItem(GlobalConfig.Instance.DisplayName ?? "Me (You)");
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
                for (int i = 0; i < names.Length; i++)
                {
                    string name = names[i];
                    string suffix = "";
                    if (id == Multiplayer.GetUniqueId())
                    {
                        suffix = (i == 0) ? " (You)" : " (Local)";
                    }
                    else
                    {
                        suffix = (i == 0) ? $" (Peer {id})" : $" (Guest of {id})";
                    }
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
