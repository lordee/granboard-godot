using Godot;
using System;
using System.Collections.Generic;

public partial class Menu : Control
{
    private LineEdit _usernameInput;
    private LineEdit _passwordInput;
    private Label _statusLabel;
    private Button _loginButton;
    private OptionButton _gameTypeSelect;
    private SpinBox _portInput;

    public override void _Ready()
    {
        _usernameInput = GetNode<LineEdit>("%UsernameInput");
        _passwordInput = GetNode<LineEdit>("%PasswordInput");
        _statusLabel = GetNode<Label>("%StatusLabel");
        _loginButton = GetNode<Button>("%LoginButton");
        _gameTypeSelect = GetNode<OptionButton>("%GameTypeSelect");
        _portInput = GetNode<SpinBox>("%PortInput");

        // Set default port
        _portInput.Value = 1234;

        // Populate Game Types
        _gameTypeSelect.AddItem("301");
        _gameTypeSelect.AddItem("501");
        _gameTypeSelect.AddItem("701");
        _gameTypeSelect.AddItem("Cricket");

        _loginButton.Pressed += OnLoginPressed;
        GetNode<Button>("%StartButton").Pressed += OnStartPressed;
    }

    private void OnLoginPressed()
    {
        string user = _usernameInput.Text;
        string pass = _passwordInput.Text;

        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
        {
            _statusLabel.Text = "Please enter username and password.";
            return;
        }

        _statusLabel.Text = "Authenticating...";
        // Authentication logic would go here
        // For now, we'll just simulate a success after a short delay
        var timer = GetTree().CreateTimer(1.0);
        timer.Timeout += () => {
            _statusLabel.Text = "Authenticated as " + user;
            _statusLabel.AddThemeColorOverride("font_color", Colors.Green);
        };
    }

    private void OnStartPressed()
    {
        // Store config in global
        GlobalConfig.Instance.AutodartsUsername = _usernameInput.Text;
        GlobalConfig.Instance.GameType = _gameTypeSelect.GetItemText(_gameTypeSelect.Selected);
        GlobalConfig.Instance.UdpPort = (int)_portInput.Value;

        GetTree().ChangeSceneToFile("res://main.tscn");
    }
}
