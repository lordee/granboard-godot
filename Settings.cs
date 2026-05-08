using Godot;
using System;

public partial class Settings : Control
{
    private LineEdit _usernameInput;
    private LineEdit _passwordInput;
    private SpinBox _udpPortInput;
    private LineEdit _serverIpInput;
    private SpinBox _serverPortInput;
    private CheckBox _isHostCheck;

    public override void _Ready()
    {
        _usernameInput = GetNode<LineEdit>("%UsernameInput");
        _passwordInput = GetNode<LineEdit>("%PasswordInput");
        _udpPortInput = GetNode<SpinBox>("%UdpPortInput");
        _serverIpInput = GetNode<LineEdit>("%ServerIpInput");
        _serverPortInput = GetNode<SpinBox>("%ServerPortInput");
        _isHostCheck = GetNode<CheckBox>("%IsHostCheck");

        // Load current config
        var config = GlobalConfig.Instance;
        _usernameInput.Text = config.AutodartsUsername;
        _passwordInput.Text = config.AutodartsPassword;
        _udpPortInput.Value = config.UdpPort;
        _serverIpInput.Text = config.ServerIp;
        _serverPortInput.Value = config.ServerPort;
        _isHostCheck.ButtonPressed = config.IsHost;

        GetNode<Button>("%SaveButton").Pressed += OnSavePressed;
        GetNode<Button>("%BackButton").Pressed += OnBackPressed;
        _isHostCheck.Toggled += OnHostToggled;
        
        OnHostToggled(config.IsHost);
    }

    private void OnHostToggled(bool isHost)
    {
        _serverIpInput.Editable = !isHost;
    }

    private void OnSavePressed()
    {
        var config = GlobalConfig.Instance;
        config.AutodartsUsername = _usernameInput.Text;
        config.AutodartsPassword = _passwordInput.Text;
        config.UdpPort = (int)_udpPortInput.Value;
        config.ServerIp = _serverIpInput.Text;
        config.ServerPort = (int)_serverPortInput.Value;
        config.IsHost = _isHostCheck.ButtonPressed;
        
        GetTree().ChangeSceneToFile("res://Menu.tscn");
    }

    private void OnBackPressed()
    {
        GetTree().ChangeSceneToFile("res://Menu.tscn");
    }
}
