using Godot;

// Stores fixed spawn positions for both sides of the arena
public static class Spawns
{
    public static readonly Vector2 Host = new(160, 324);
    public static readonly Vector2 Client = new(992, 324);

    // The server player uses the host side, which then every client uses the other side
    public static Vector2 ForPeer(long peerId)
    {
        return peerId == 1 ? Host : Client;
    }
}