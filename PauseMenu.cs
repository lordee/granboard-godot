using Godot;
using System;

public partial class PauseMenu : Control
{
    private Button _resumeButton;
    private Button _quitButton;

    public override void _Ready()
    {
        _resumeButton = GetNode<Button>("%ResumeButton");
        _quitButton = GetNode<Button>("%QuitButton");

        _resumeButton.Pressed += OnResumePressed;
        _quitButton.Pressed += OnQuitPressed;

        // Hide by default
        Hide();
        ProcessMode = ProcessModeEnum.Always;
    }

    public override void _Input(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            TogglePause();
        }
    }

    private void TogglePause()
    {
        bool isPaused = !GetTree().Paused;
        GetTree().Paused = isPaused;
        Visible = isPaused;
        
        if (isPaused)
        {
            _resumeButton.GrabFocus();
        }
    }

    private void OnResumePressed()
    {
        GetTree().Paused = false;
        Hide();
    }

    private void OnQuitPressed()
    {
        GetTree().Paused = false;
        if (Multiplayer.MultiplayerPeer != null)
        {
            Multiplayer.MultiplayerPeer.Close();
            Multiplayer.MultiplayerPeer = null;
        }
        GlobalConfig.Instance.PopScene();
    }
}
