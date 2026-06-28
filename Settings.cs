using Godot;
using System;

public partial class Settings : Control
{
    private LineEdit _serverUrlInput;
    private SpinBox _udpPortInput;
    private LineEdit _serverIpInput;
    private SpinBox _serverPortInput;
    private CheckBox _isHostCheck;
    private ItemList _profileList;
    private LineEdit _newProfileName;

    public override void _Ready()
    {
        _serverUrlInput = GetNode<LineEdit>("%ServerUrlInput");
        _udpPortInput = GetNode<SpinBox>("%UdpPortInput");
        _serverIpInput = GetNode<LineEdit>("%ServerIpInput");
        _serverPortInput = GetNode<SpinBox>("%ServerPortInput");
        _isHostCheck = GetNode<CheckBox>("%IsHostCheck");
        _profileList = GetNode<ItemList>("%ProfileList");
        _newProfileName = GetNode<LineEdit>("%NewProfileName");

        // Load current config
        var config = GlobalConfig.Instance;
        _serverUrlInput.Text = config.NetdartsServerUrl;
        _udpPortInput.Value = config.UdpPort;
        _serverIpInput.Text = config.ServerIp;
        _serverPortInput.Value = config.ServerPort;
        _isHostCheck.ButtonPressed = config.IsHost;

        GetNode<Button>("%SaveButton").Pressed += OnSavePressed;
        GetNode<Button>("%BackButton").Pressed += OnBackPressed;
        GetNode<Button>("%AddProfileButton").Pressed += OnAddProfilePressed;
        GetNode<Button>("%RemoveProfileButton").Pressed += OnRemoveProfilePressed;
        GetNode<Button>("%EditProfileButton").Pressed += OnEditProfilePressed;
        GetNode<Button>("%ViewStatsButton").Pressed += OnViewStatsPressed;
        _isHostCheck.Toggled += OnHostToggled;
        
        OnHostToggled(config.IsHost);
        RefreshProfileList();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            OnBackPressed();
        }
    }

    private void RefreshProfileList()
    {
        _profileList.Clear();
        foreach (var profile in GlobalConfig.Instance.Profiles)
        {
            _profileList.AddItem(profile.Name);
        }
    }

    private void OnAddProfilePressed()
    {
        string name = _newProfileName.Text.Trim();
        if (string.IsNullOrEmpty(name)) return;

        var newProfile = new UserProfile { Name = name };
        GlobalConfig.Instance.Profiles.Add(newProfile);
        GlobalConfig.Instance.SaveProfiles();
        
        _newProfileName.Clear();
        RefreshProfileList();
    }

    private void OnRemoveProfilePressed()
    {
        var selected = _profileList.GetSelectedItems();
        if (selected.Length == 0) return;

        int index = selected[0];
        if (GlobalConfig.Instance.Profiles.Count <= 1) return; // Keep at least one

        var profileToRemove = GlobalConfig.Instance.Profiles[index];
        GlobalConfig.Instance.Profiles.RemoveAt(index);
        
        // Also remove from selected profiles in the game lobby
        GlobalConfig.Instance.SelectedProfileIds.RemoveAll(id => id == profileToRemove.Id);
        
        GlobalConfig.Instance.SaveProfiles();
        RefreshProfileList();
    }

    private void OnEditProfilePressed()
    {
        var selected = _profileList.GetSelectedItems();
        if (selected.Length == 0) return;

        int index = selected[0];
        var profile = GlobalConfig.Instance.Profiles[index];
        
        // Use ActiveProfileId to signal which profile to edit
        GlobalConfig.Instance.ActiveProfileId = profile.Id;
        GlobalConfig.Instance.PushScene("res://ProfileEdit.tscn");
    }

    private void OnViewStatsPressed()
    {
        var selected = _profileList.GetSelectedItems();
        if (selected.Length == 0) return;

        int index = selected[0];
        var profile = GlobalConfig.Instance.Profiles[index];
        
        // Temporarily set active profile ID to view this profile's stats
        GlobalConfig.Instance.ActiveProfileId = profile.Id;
        GlobalConfig.Instance.PushScene("res://ProfileStats.tscn");
    }

    private void OnHostToggled(bool isHost)
    {
        _serverIpInput.Editable = !isHost;
    }

    private void OnSavePressed()
    {
        var config = GlobalConfig.Instance;
        config.NetdartsServerUrl = _serverUrlInput.Text.Trim();
        config.UdpPort = (int)_udpPortInput.Value;
        config.ServerIp = _serverIpInput.Text;
        config.ServerPort = (int)_serverPortInput.Value;
        config.IsHost = _isHostCheck.ButtonPressed;
        
        config.SaveConfig();
        GlobalConfig.Instance.PopScene();
    }

    private void OnBackPressed()
    {
        GlobalConfig.Instance.PopScene();
    }
}
