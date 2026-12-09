using Godot;

// Creates and removes players for every peer in the multiplayer session
public partial class NetworkPlayers : MultiplayerSpawner
{
    private PackedScene _playerScene;
    private Node2D _players;

    // Loads the player scene and connects multiplayer events
    public override void _Ready()
    {
        _playerScene = GD.Load<PackedScene>("res://Scenes/player.tscn");

        _players = GetNode<Node2D>("../Players");

        SpawnFunction = Callable.From<Variant, Node>(CreatePlayer);

        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
    }

    // Spawns the host player when hosting starts
    public void SpawnHost()
    {
        if (Multiplayer.IsServer())
        {
            Spawn(Multiplayer.GetUniqueId());
        }
    }

    // Spawns a player when a new peer connects
    private void OnPeerConnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            Spawn(id);
        }
    }

    // Creates the player node and gives it the peer's identity and position
    private Node CreatePlayer(Variant data)
    {
        int peerId = data.AsInt32();

        var player = _playerScene.Instantiate<CharacterBody2D>();

        player.Name = peerId.ToString();
        player.SetMultiplayerAuthority(peerId);

        player.Position = Spawns.ForPeer(peerId);

        return player;
    }

    // Removes the disconnected peer's player node
    private void OnPeerDisconnected(long id)
    {
        if (!Multiplayer.IsServer())
        {
            return;
        }

        Node player = _players.GetNodeOrNull<Node>(id.ToString());
        player?.QueueFree();
    }

    // Unregisters multiplayer events before this node closes
    public override void _ExitTree()
    {
        Multiplayer.PeerConnected -= OnPeerConnected;
        Multiplayer.PeerDisconnected -= OnPeerDisconnected;
    }
}