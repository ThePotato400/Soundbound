using Godot;

public partial class MultiplayerUI : CanvasLayer
{
    private const int Port = 7000;
    private const int MaxClients = 1;

    private LineEdit _addressInput;
    private Button _hostButton;
    private Button _joinButton;
    private Label _statusLabel;

    public override void _Ready()
    {
        _addressInput = GetNode<LineEdit>("ConnectionPanel/AddressInput");
        _hostButton = GetNode<Button>("ConnectionPanel/HostButton");
        _joinButton = GetNode<Button>("ConnectionPanel/JoinButton");
        _statusLabel = GetNode<Label>("ConnectionPanel/StatusLabel");

        _hostButton.Pressed += OnHostPressed;
        _joinButton.Pressed += OnJoinPressed;

        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
        Multiplayer.ConnectedToServer += OnConnectedToServer;
        Multiplayer.ConnectionFailed += OnConnectionFailed;
        Multiplayer.ServerDisconnected += OnServerDisconnected;

        CallDeferred(MethodName.StartFromMenu);
    }

    private void OnHostPressed()
    {
        var peer = new ENetMultiplayerPeer();
        Error error = peer.CreateServer(Port, MaxClients);

        if (error != Error.Ok)
        {
            _statusLabel.Text = $"Could not host: {error}";
            peer.Dispose();
            return;
        }

        Multiplayer.MultiplayerPeer = peer;

        GetNode<NetworkPlayers>("../MultiplayerSpawner").SpawnHost();

        SetButtonsDisabled(true);
        _statusLabel.Text = "Hosting. Waiting for player...";
    }

    private void OnJoinPressed()
    {
        string address = _addressInput.Text.Trim();

        if (string.IsNullOrEmpty(address))
        {
            _statusLabel.Text = "Enter a server address.";
            return;
        }

        var peer = new ENetMultiplayerPeer();
        Error error = peer.CreateClient(address, Port);

        if (error != Error.Ok)
        {
            _statusLabel.Text = $"Could not join: {error}";
            peer.Dispose();
            return;
        }

        Multiplayer.MultiplayerPeer = peer;

        SetButtonsDisabled(true);
        _statusLabel.Text = "Connecting...";
    }

    private void OnPeerConnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            _statusLabel.Text = $"Player connected! ID: {id}";
        }
    }

    private void OnPeerDisconnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            _statusLabel.Text = "Player left. Waiting for player...";
        }
    }

    private void OnConnectedToServer()
    {
        _statusLabel.Text =
            $"Connected! Your ID: {Multiplayer.GetUniqueId()}";
    }

    private void OnConnectionFailed()
    {
        ResetConnection("Connection failed. Try again.");
    }

    private void OnServerDisconnected()
    {
        ResetConnection("Server disconnected.");
    }

    private void ResetConnection(string message)
    {
        Multiplayer.MultiplayerPeer = null;
        SetButtonsDisabled(false);
        _statusLabel.Text = message;
    }

    private void SetButtonsDisabled(bool disabled)
    {
        _hostButton.Disabled = disabled;
        _joinButton.Disabled = disabled;
        _addressInput.Editable = !disabled;
    }

    public override void _ExitTree()
    {
        Multiplayer.PeerConnected -= OnPeerConnected;
        Multiplayer.PeerDisconnected -= OnPeerDisconnected;
        Multiplayer.ConnectedToServer -= OnConnectedToServer;
        Multiplayer.ConnectionFailed -= OnConnectionFailed;
        Multiplayer.ServerDisconnected -= OnServerDisconnected;
    }

    private void StartFromMenu()
    {
        if (MenuState.Pending == MenuState.Mode.None)
        {
            return;
        }

        MenuState.Mode mode = MenuState.Pending;
        MenuState.Pending = MenuState.Mode.None;

        _addressInput.Visible = false;
        _hostButton.Visible = false;
        _joinButton.Visible = false;

        GetNode<VBoxContainer>("ConnectionPanel").AddChild(new Label { Text = "Esc: back to menu" });

        if (mode == MenuState.Mode.Host)
        {
            OnHostPressed();
        }
        else
        {
            _addressInput.Text = MenuState.Address;
            OnJoinPressed();
        }
    }

    public override void _UnhandledInput(InputEvent @event)
    {
        if (@event.IsActionPressed("ui_cancel"))
        {
            LeaveToMenu();
        }
    }

    private void LeaveToMenu()
    {
        Multiplayer.MultiplayerPeer?.Close();

        GetTree().ChangeSceneToFile("res://Scenes/main_menu.tscn");
    }
}