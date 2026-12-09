using System.Collections.Generic;
using Godot;

// Builds a random arena with border walls and safe spawn areas
public partial class MapGenerator : Node2D
{
    private static readonly Vector2 ArenaSize = new(1152, 648);

    private const float BorderThickness = 32.0f;
    private const float SpawnClearRadius = 140.0f;

    private const float WallGap = 30.0f;
    private const int MinWalls = 22;
    private const int MaxWalls = 35;
    private const int MaxAttempts = 600;

    private static readonly Vector2[] SpawnPoints =
    {
        Spawns.Host,
        Spawns.Client
    };

    // Clears the old arena and creates walls from the given seed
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

        float inset = BorderThickness / 2 + WallGap;

        var inner = new Rect2(new Vector2(inset, inset), ArenaSize - new Vector2(inset * 2, inset * 2));

        var rng = new RandomNumberGenerator { Seed = (ulong)seed };

        int target = rng.RandiRange(MinWalls, MaxWalls);
        var placedRects = new List<Rect2>();
        int attempts = 0;

        while (placedRects.Count < target && attempts < MaxAttempts)
        {
            attempts++;

            bool vertical = rng.RandiRange(0, 1) == 1;
            int length = rng.RandiRange(100, 260);
            int thickness = rng.RandiRange(32, 56);

            Vector2 size = vertical ? new Vector2(thickness, length) : new Vector2(length, thickness);

            var position = new Vector2(rng.RandiRange(0, (int)ArenaSize.X), rng.RandiRange(0, (int)ArenaSize.Y));

            var rect = new Rect2(position - size / 2, size);

            if (!inner.Encloses(rect))
            {
                continue;
            }

            if (TouchesSpawn(position, size))
            {
                continue;
            }

            if (TouchesOtherWall(rect, placedRects))
            {
                continue;
            }

            placedRects.Add(rect);
            AddWall(position, size);
        }
    }

    // Checks if a wall overlaps or is too close to another wall
    private bool TouchesOtherWall(Rect2 rect, List<Rect2> others)
    {
        foreach (Rect2 other in others)
        {
            if (other.Grow(WallGap).Intersects(rect))
            {
                return true;
            }
        }

        return false;
    }

    // Keeps walls away from both player spawn positions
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

    // Creates one visible wall with collision and outline shapes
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