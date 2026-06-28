using Godot;
using System;
using System.Linq;

public partial class ProfileEdit : Control
{
    private LineEdit _profileNameInput;
    private LineEdit _usernameInput;
    private LineEdit _passwordInput;
    private Label _statusLabel;
    private Label _titleLabel;
    
    private UserProfile _profile;

    public override void _Ready()
    {
        _profileNameInput = GetNode<LineEdit>("%ProfileNameInput");
        _usernameInput = GetNode<LineEdit>("%UsernameInput");
        _passwordInput = GetNode<LineEdit>("%PasswordInput");
        _statusLabel = GetNode<Label>("%StatusLabel");
        _titleLabel = GetNode<Label>("%Title");

        GetNode<Button>("%SaveButton").Pressed += OnSavePressed;
        GetNode<Button>("%CancelButton").Pressed += OnCancelPressed;
        GetNode<Button>("%LoginButton").Pressed += OnLoginPressed;

        NetdartsService.Instance.LoginSuccess += OnLoginSuccess;
        NetdartsService.Instance.LoginFailed += OnLoginFailed;

        LoadProfile();
    }

    public override void _ExitTree()
    {
        NetdartsService.Instance.LoginSuccess -= OnLoginSuccess;
        NetdartsService.Instance.LoginFailed -= OnLoginFailed;
    }

    private void LoadProfile()
    {
        // We use ActiveProfileId as a "pointer" to which profile we are editing
        string profileId = GlobalConfig.Instance.ActiveProfileId;
        _profile = GlobalConfig.Instance.Profiles.FirstOrDefault(p => p.Id == profileId);

        if (_profile != null)
        {
            _titleLabel.Text = $"Editing: {_profile.Name}";
            _profileNameInput.Text = _profile.Name;
            _usernameInput.Text = _profile.NetdartsUsername;
            _passwordInput.Text = _profile.NetdartsPassword;
            
            if (!string.IsNullOrEmpty(_profile.NetdartsToken))
            {
                _statusLabel.Text = "Token Active";
                _statusLabel.Modulate = Colors.Green;
            }
        }
    }

    private void OnLoginPressed()
    {
        string server = GlobalConfig.Instance.NetdartsServerUrl;
        string user = _usernameInput.Text.Trim();
        string pass = _passwordInput.Text;

        if (string.IsNullOrEmpty(user) || string.IsNullOrEmpty(pass))
        {
            _statusLabel.Text = "Enter credentials";
            _statusLabel.Modulate = Colors.Orange;
            return;
        }

        _statusLabel.Text = "Authenticating...";
        _statusLabel.Modulate = Colors.White;
        NetdartsService.Instance.Login(user, pass, server);
    }

    private void OnLoginSuccess(string token, int userId)
    {
        _statusLabel.Text = "Login successful!";
        _statusLabel.Modulate = Colors.Green;
        
        // Temporarily store in fields, will be saved to profile on Save
        if (_profile != null)
        {
            _profile.NetdartsToken = token;
            _profile.BackendId = userId;
        }

        NetdartsService.Instance.ConnectWs(token);
    }

    private void OnLoginFailed(string error)
    {
        _statusLabel.Text = $"Failed: {error}";
        _statusLabel.Modulate = Colors.Red;
    }

    private void OnSavePressed()
    {
        if (_profile != null)
        {
            _profile.Name = _profileNameInput.Text.Trim();
            _profile.NetdartsUsername = _usernameInput.Text.Trim();
            _profile.NetdartsPassword = _passwordInput.Text;
            
            GlobalConfig.Instance.SaveProfiles();
        }
        GlobalConfig.Instance.PopScene();
    }

    private void OnCancelPressed()
    {
        GlobalConfig.Instance.PopScene();
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            OnCancelPressed();
        }
    }
}
