using Godot;
using System;
using System.Collections.Generic;
using System.Linq;

public partial class Menu : Control
{
    private OptionButton _gameTypeSelect;
    private ItemList _playerList;
    private Button _startButton;
    private OptionButton _profileSelect;
    private Button _addPlayerButton;
    private Button _removePlayerButton;
    private Button _addGuestButton;

    public override void _Ready()
    {
        _gameTypeSelect = GetNode<OptionButton>("%GameTypeSelect");
        _playerList = GetNode<ItemList>("%PlayerList");
        _startButton = GetNode<Button>("%StartButton");
        _profileSelect = GetNode<OptionButton>("%ProfileSelect");
        _addPlayerButton = GetNode<Button>("%AddPlayerButton");
        _addGuestButton = GetNodeOrNull<Button>("%AddGuestButton");
        _removePlayerButton = GetNodeOrNull<Button>("%RemovePlayerButton");

        var config = GlobalConfig.Instance;

        if (_removePlayerButton != null)
        {
            _removePlayerButton.Pressed += OnRemovePlayerPressed;
        }

        // Populate Profiles
        RefreshProfileSelect();

        // Populate Game Types
        _gameTypeSelect.Clear();
        _gameTypeSelect.AddItem("301");
        _gameTypeSelect.AddItem("501");
        _gameTypeSelect.AddItem("701");
        _gameTypeSelect.AddItem("Cricket");

        for (int i = 0; i < _gameTypeSelect.ItemCount; i++)
        {
            if (_gameTypeSelect.GetItemText(i) == config.GameType)
            {
                _gameTypeSelect.Select(i);
                break;
            }
        }

        GetNode<Button>("%SettingsButton").Pressed += OnSettingsPressed;
        _startButton.Pressed += OnStartPressed;
        GetNode<Button>("%ConnectButton").Pressed += OnConnectPressed;
        GetNode<Button>("%BrowseLobbiesButton").Pressed += OnBrowseLobbiesPressed;
        _addPlayerButton.Pressed += OnAddProfilePressed;
        if (_addGuestButton != null) _addGuestButton.Pressed += OnAddGuestPressed;

        NetworkManager.Instance.LobbyUpdated += RefreshPlayerList;
        
        RefreshPlayerList();
    }

    private void OnBrowseLobbiesPressed()
    {
        GlobalConfig.Instance.PushScene("res://LobbyBrowser.tscn");
    }

    public override void _ExitTree()
    {
        NetworkManager.Instance.LobbyUpdated -= RefreshPlayerList;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            GetTree().Quit();
        }
    }

    private void RefreshProfileSelect()
    {
        _profileSelect.Clear();
        foreach (var profile in GlobalConfig.Instance.Profiles)
        {
            _profileSelect.AddItem(profile.Name);
        }
    }

    private void OnRemovePlayerPressed()
    {
        var selected = _playerList.GetSelectedItems();
        if (selected.Length == 0) return;

        int index = selected[0];
        var config = GlobalConfig.Instance;

        if (Multiplayer.MultiplayerPeer == null)
        {
            if (index >= 0 && index < config.SelectedProfileIds.Count)
            {
                config.SelectedProfileIds.RemoveAt(index);
            }
        }
        else
        {
            long myId = Multiplayer.GetUniqueId();
            if (NetworkManager.Instance.LobbyProfiles.TryGetValue(myId, out var myProfiles))
            {
                int myStartIdx = 0;
                var peers = NetworkManager.Instance.LobbyProfiles.Keys.OrderBy(id => id).ToList();
                foreach (var id in peers)
                {
                    if (id == myId) break;
                    myStartIdx += NetworkManager.Instance.LobbyProfiles[id].Length;
                }

                if (index >= myStartIdx && index < myStartIdx + myProfiles.Length)
                {
                    int localIdx = index - myStartIdx;
                    if (localIdx >= 0 && localIdx < config.SelectedProfileIds.Count)
                    {
                        config.SelectedProfileIds.RemoveAt(localIdx);
                    }
                }
            }
        }

        SyncLocalPlayers();
        RefreshPlayerList();
    }

    private void OnAddProfilePressed()
    {
        int selectedIdx = _profileSelect.Selected;
        if (selectedIdx < 0) return;

        var profile = GlobalConfig.Instance.Profiles[selectedIdx];
        GlobalConfig.Instance.SelectedProfileIds.Add(profile.Id);

        SyncLocalPlayers();
        RefreshPlayerList();
    }

    private void OnAddGuestPressed()
    {
        GlobalConfig.Instance.SelectedProfileIds.Add("guest");
        SyncLocalPlayers();
        RefreshPlayerList();
    }

    private void SyncLocalPlayers()
    {
        var config = GlobalConfig.Instance;
        var toSync = new List<UserProfile>();
        
        int guestCount = 1;
        foreach (var id in config.SelectedProfileIds)
        {
            if (id == "guest")
            {
                toSync.Add(UserProfile.CreateGuest(guestCount++));
            }
            else
            {
                var p = config.Profiles.FirstOrDefault(prof => prof.Id == id);
                if (p != null) toSync.Add(p);
            }
        }
        
        NetworkManager.Instance.UpdateLocalProfiles(toSync.ToArray());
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
        var config = GlobalConfig.Instance;
        
        if (Multiplayer.MultiplayerPeer == null)
        {
            int guestCount = 1;
            foreach (var id in config.SelectedProfileIds)
            {
                if (id == "guest")
                {
                    _playerList.AddItem($"Guest {guestCount++} (Guest)");
                }
                else
                {
                    var p = config.Profiles.FirstOrDefault(prof => prof.Id == id);
                    if (p != null) _playerList.AddItem(p.Name + " (Local)");
                }
            }
        }
        else
        {
            var peers = NetworkManager.Instance.LobbyProfiles.Keys.OrderBy(id => id).ToList();
            foreach (var id in peers)
            {
                var profiles = NetworkManager.Instance.LobbyProfiles[id];
                for (int i = 0; i < profiles.Length; i++)
                {
                    var p = profiles[i];
                    string suffix = "";
                    if (id == Multiplayer.GetUniqueId())
                    {
                        suffix = (p.IsGuest ? " (Guest)" : " (You)");
                    }
                    else
                    {
                        suffix = (i == 0) ? $" (Peer {id})" : (p.IsGuest ? $" (Guest of {id})" : $" (Local of {id})");
                    }
                    _playerList.AddItem(p.Name + suffix);
                }
            }
        }
        
        _startButton.Disabled = (Multiplayer.MultiplayerPeer != null && !Multiplayer.IsServer()) || (Multiplayer.MultiplayerPeer == null && config.SelectedProfileIds.Count == 0);
    }

    private void OnSettingsPressed()
    {
        GlobalConfig.Instance.PushScene("res://Settings.tscn");
    }

    private void OnStartPressed()
    {
        GlobalConfig.Instance.GameType = _gameTypeSelect.GetItemText(_gameTypeSelect.Selected);
        GlobalConfig.Instance.SaveConfig();
        GlobalConfig.Instance.PushScene("res://main.tscn");
    }
}
