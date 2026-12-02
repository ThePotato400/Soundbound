using Godot;

public static class Spawns
{
    public static readonly Vector2 Host = new(160, 324);
    public static readonly Vector2 Client = new(992, 324);

    public static Vector2 ForPeer(long peerId)
    {
        return peerId == 1 ? Host : Client;
    }
}