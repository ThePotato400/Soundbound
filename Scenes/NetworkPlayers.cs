using Godot;

public partial class NetworkPlayers : MultiplayerSpawner
{
    private PackedScene _playerScene;
    private Node2D _players;

    public override void _Ready()
    {
        _playerScene = GD.Load<PackedScene>("res://Scenes/player.tscn");

        _players = GetNode<Node2D>("../Players");

        SpawnFunction = Callable.From<Variant, Node>(CreatePlayer);

        Multiplayer.PeerConnected += OnPeerConnected;
        Multiplayer.PeerDisconnected += OnPeerDisconnected;
    }

    public void SpawnHost()
    {
        if (Multiplayer.IsServer())
        {
            Spawn(Multiplayer.GetUniqueId());
        }
    }

    private void OnPeerConnected(long id)
    {
        if (Multiplayer.IsServer())
        {
            Spawn(id);
        }
    }

    private Node CreatePlayer(Variant data)
    {
        int peerId = data.AsInt32();

        var player = _playerScene.Instantiate<CharacterBody2D>();

        player.Name = peerId.ToString();
        player.SetMultiplayerAuthority(peerId);

        player.Position = peerId == 1 ? new Vector2(256, 256) : new Vector2(352, 256);

        return player;
    }

    private void OnPeerDisconnected(long id)
    {
        if (!Multiplayer.IsServer())
        {
            return;
        }

        Node player = _players.GetNodeOrNull<Node>(id.ToString());
        player?.QueueFree();
    }

    public override void _ExitTree()
    {
        Multiplayer.PeerConnected -= OnPeerConnected;
        Multiplayer.PeerDisconnected -= OnPeerDisconnected;
    }
}