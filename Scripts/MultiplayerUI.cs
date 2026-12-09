using Godot;

// Handles hosting, joining, connection messages and leaving multiplayer
public partial class MultiplayerUI : CanvasLayer
{
    private const int Port = 7000;
    private const int MaxClients = 1;

    private LineEdit _addressInput;
    private Button _hostButton;
    private Button _joinButton;
    private Label _statusLabel;

    // Finds UI controls and connects their events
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

    // Starts a local game server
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

    // Connects to the entered server address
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

    // Shows a status message when another player connects
    private void OnPeerConnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            _statusLabel.Text = $"Player connected! ID: {id}";
        }
    }

    // Shows a status message when a connected player leaves
    private void OnPeerDisconnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            _statusLabel.Text = "Player left. Waiting for player...";
        }
    }

    // Confirms a successful connection and shows the local ID
    private void OnConnectedToServer()
    {
        _statusLabel.Text =
            $"Connected! Your ID: {Multiplayer.GetUniqueId()}";
    }

    // Returns the connection controls after a failed join
    private void OnConnectionFailed()
    {
        ResetConnection("Connection failed. Try again.");
    }

    // Returns the connection controls after the server disconnects
    private void OnServerDisconnected()
    {
        ResetConnection("Server disconnected.");
    }

    // Stops the network peer and restores the connection controls
    private void ResetConnection(string message)
    {
        Multiplayer.MultiplayerPeer = null;
        SetButtonsDisabled(false);
        _statusLabel.Text = message;
    }

    // Enables or disables the connection controls
    private void SetButtonsDisabled(bool disabled)
    {
        _hostButton.Disabled = disabled;
        _joinButton.Disabled = disabled;
        _addressInput.Editable = !disabled;
    }

    // Unregisters multiplayer events before this UI closes
    public override void _ExitTree()
    {
        Multiplayer.PeerConnected -= OnPeerConnected;
        Multiplayer.PeerDisconnected -= OnPeerDisconnected;
        Multiplayer.ConnectedToServer -= OnConnectedToServer;
        Multiplayer.ConnectionFailed -= OnConnectionFailed;
        Multiplayer.ServerDisconnected -= OnServerDisconnected;
    }

    // Applies the hosting or joining choice made on the main menu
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

    // Closes the network connection and returns to the main menu
    private void LeaveToMenu()
    {
        Multiplayer.MultiplayerPeer?.Close();

        GetTree().ChangeSceneToFile("res://Scenes/MainMenu.tscn");
    }
}