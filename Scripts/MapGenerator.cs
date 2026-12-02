using Godot;

public partial class MapGenerator : Node2D
{
    private static readonly Vector2 ArenaSize = new(1152, 648);

    private const float BorderThickness = 32.0f;
    private const float SpawnClearRadius = 140.0f;

    private static readonly Vector2[] SpawnPoints =
    {
        new(256, 256),
        new(352, 256)
    };

    public void Generate(int seed)
    {
        foreach (Node child in GetChildren())
        {
            child.QueueFree();
        }

        AddWall(
            new Vector2(ArenaSize.X / 2, 0),
            new Vector2(ArenaSize.X, BorderThickness));
        AddWall(
            new Vector2(ArenaSize.X / 2, ArenaSize.Y),
            new Vector2(ArenaSize.X, BorderThickness));
        AddWall(
            new Vector2(0, ArenaSize.Y / 2),
            new Vector2(BorderThickness, ArenaSize.Y));
        AddWall(
            new Vector2(ArenaSize.X, ArenaSize.Y / 2),
            new Vector2(BorderThickness, ArenaSize.Y));

        var rng = new RandomNumberGenerator { Seed = (ulong)seed };

        int target = rng.RandiRange(5, 8);
        int placed = 0;
        int attempts = 0;

        while (placed < target && attempts < 100)
        {
            attempts++;

            bool vertical = rng.RandiRange(0, 1) == 1;
            int length = rng.RandiRange(100, 260);
            int thickness = rng.RandiRange(32, 56);

            Vector2 size = vertical
                ? new Vector2(thickness, length)
                : new Vector2(length, thickness);

            var position = new Vector2(
                rng.RandiRange(120, (int)ArenaSize.X - 120),
                rng.RandiRange(120, (int)ArenaSize.Y - 120));

            if (TouchesSpawn(position, size))
            {
                continue;
            }

            AddWall(position, size);
            placed++;
        }
    }

    private bool TouchesSpawn(Vector2 position, Vector2 size)
    {
        Vector2 half = size / 2;

        foreach (Vector2 spawn in SpawnPoints)
        {
            var closest = new Vector2(
                Mathf.Clamp(spawn.X, position.X - half.X, position.X + half.X),
                Mathf.Clamp(spawn.Y, position.Y - half.Y, position.Y + half.Y));

            if (spawn.DistanceTo(closest) < SpawnClearRadius)
            {
                return true;
            }
        }

        return false;
    }

    private void AddWall(Vector2 position, Vector2 size)
    {
        var body = new StaticBody2D { Position = position };

        body.AddChild(new CollisionShape2D
        {
            Shape = new RectangleShape2D { Size = size }
        });

        Vector2 half = size / 2;

        body.AddChild(new Line2D
        {
            Points = new[]
            {
                new Vector2(-half.X, -half.Y),
                new Vector2(half.X, -half.Y),
                new Vector2(half.X, half.Y),
                new Vector2(-half.X, half.Y)
            },
            Closed = true,
            Width = 2.0f
        });

        AddChild(body);
    }
}