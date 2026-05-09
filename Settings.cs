using Godot;
using System;

public partial class Settings : Control
{
    private LineEdit _displayNameInput;
    private LineEdit _usernameInput;
    private LineEdit _passwordInput;
    private SpinBox _udpPortInput;
    private LineEdit _serverIpInput;
    private SpinBox _serverPortInput;
    private CheckBox _isHostCheck;

    private Label _authStatusLabel;

    public override void _Ready()
    {
        _displayNameInput = GetNode<LineEdit>("%DisplayNameInput");
        _usernameInput = GetNode<LineEdit>("%UsernameInput");
        _passwordInput = GetNode<LineEdit>("%PasswordInput");
        _udpPortInput = GetNode<SpinBox>("%UdpPortInput");
        _serverIpInput = GetNode<LineEdit>("%ServerIpInput");
        _serverPortInput = GetNode<SpinBox>("%ServerPortInput");
        _isHostCheck = GetNode<CheckBox>("%IsHostCheck");
        _authStatusLabel = GetNodeOrNull<Label>("%AuthStatusLabel");

        // Load current config
        var config = GlobalConfig.Instance;
        _displayNameInput.Text = config.DisplayName;
        _usernameInput.Text = config.AutodartsUsername;
        _passwordInput.Text = config.AutodartsPassword;
        _udpPortInput.Value = config.UdpPort;
        _serverIpInput.Text = config.ServerIp;
        _serverPortInput.Value = config.ServerPort;
        _isHostCheck.ButtonPressed = config.IsHost;

        GetNode<Button>("%SaveButton").Pressed += OnSavePressed;
        GetNode<Button>("%BackButton").Pressed += OnBackPressed;
        GetNode<Button>("%LoginButton").Pressed += OnLoginPressed;
        _isHostCheck.Toggled += OnHostToggled;
        
        AutodartsService.Instance.LoginSuccess += OnLoginSuccess;
        AutodartsService.Instance.LoginFailed += OnLoginFailed;

        OnHostToggled(config.IsHost);
    }

    private void OnLoginPressed()
    {
        string user = _usernameInput.Text;
        string pass = _passwordInput.Text;

        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
        {
            if (_authStatusLabel != null) _authStatusLabel.Text = "Enter credentials";
            return;
        }

        if (_authStatusLabel != null) _authStatusLabel.Text = "Authenticating...";
        AutodartsService.Instance.Login(user, pass);
    }

    private void OnLoginSuccess(string token)
    {
        GlobalConfig.Instance.AutodartsToken = token;
        if (_authStatusLabel != null) 
        {
            _authStatusLabel.Text = "Login successful!";
            _authStatusLabel.Modulate = Colors.Green;
        }
    }

    private void OnLoginFailed(string error)
    {
        if (_authStatusLabel != null)
        {
            _authStatusLabel.Text = "Login failed: " + error;
            _authStatusLabel.Modulate = Colors.Red;
        }
    }

    private void OnHostToggled(bool isHost)
    {
        _serverIpInput.Editable = !isHost;
    }

    private void OnSavePressed()
    {
        var config = GlobalConfig.Instance;
        config.DisplayName = _displayNameInput.Text;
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
