using Godot;
using System;
using System.Collections.Generic;
using System.Text;
using System.Text.Json;

public partial class AutodartsService : Node
{
    public static AutodartsService Instance { get; private set; }

    private const string TokenUrl = "https://login.autodarts.io/realms/autodarts/protocol/openid-connect/token";
    
    // Some community tools use this specific client ID for board integration
    private const string ClientId = "autodarts-caller"; 

    [Signal] public delegate void LoginSuccessEventHandler(string token);
    [Signal] public delegate void LoginFailedEventHandler(string error);

    public override void _Ready()
    {
        Instance = this;
    }

    public void Login(string username, string password)
    {
        var http = new HttpRequest();
        AddChild(http);
        
        http.RequestCompleted += (result, responseCode, headers, body) => {
            OnLoginCompleted(http, result, responseCode, headers, body);
        };

        string bodyContent = $"client_id={ClientId}&username={Uri.EscapeDataString(username)}&password={Uri.EscapeDataString(password)}&grant_type=password&scope=openid";
        string[] headers = new string[] { "Content-Type: application/x-www-form-urlencoded" };

        GD.Print($"AutodartsService: Attempting login for {username}...");
        Error err = http.Request(TokenUrl, headers, HttpClient.Method.Post, bodyContent);
        if (err != Error.Ok)
        {
            EmitSignal(SignalName.LoginFailed, "Could not initialize request");
            http.QueueFree();
        }
    }

    private void OnLoginCompleted(HttpRequest http, long result, long responseCode, string[] headers, byte[] body)
    {
        http.QueueFree();

        if (result != (long)HttpRequest.Result.Success)
        {
            EmitSignal(SignalName.LoginFailed, "Network request failed");
            return;
        }

        string responseString = Encoding.UTF8.GetString(body);
        GD.Print($"AutodartsService: Response code {responseCode}");

        if (responseCode == 200)
        {
            try
            {
                using var doc = JsonDocument.Parse(responseString);
                string token = doc.RootElement.GetProperty("access_token").GetString();
                GD.Print("AutodartsService: Login successful!");
                EmitSignal(SignalName.LoginSuccess, token);
            }
            catch (Exception e)
            {
                EmitSignal(SignalName.LoginFailed, "Failed to parse token response");
                GD.PrintErr(e);
            }
        }
        else
        {
            GD.PrintErr($"AutodartsService: Login failed with response: {responseString}");
            EmitSignal(SignalName.LoginFailed, $"Auth failed ({responseCode})");
        }
    }
}
