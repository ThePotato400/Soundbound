using System.Collections.Generic;
using Godot;
using GDDictionary = Godot.Collections.Dictionary;

// Reads and updates the saved match leaderboard
public static class Leaderboard
{
    private const string FilePath = "user://leaderboard.json";

    // Records one win and loss, but only once for each match
    public static void RecordMatch(int matchId, string winner, string loser)
    {
        GDDictionary root = Load();

        if (root["last_match"].AsInt32() == matchId)
        {
            return;
        }

        GDDictionary players = root["players"].AsGodotDictionary();

        Bump(players, winner, "wins");
        Bump(players, loser, "losses");

        root["players"] = players;
        root["last_match"] = matchId;

        Save(root);
    }

    // Gets the highest ranked players and limits the result
    public static List<(string Name, int Wins, int Losses)> GetTop(int count)
    {
        var result = new List<(string Name, int Wins, int Losses)>();

        GDDictionary players = Load()["players"].AsGodotDictionary();

        foreach (var pair in players)
        {
            GDDictionary entry = pair.Value.AsGodotDictionary();

            result.Add((
                pair.Key.AsString(),
                entry["wins"].AsInt32(),
                entry["losses"].AsInt32()));
        }

        result.Sort((a, b) =>
        {
            int compare = b.Wins.CompareTo(a.Wins);
            return compare != 0 ? compare : a.Losses.CompareTo(b.Losses);
        });

        if (result.Count > count)
        {
            result = result.GetRange(0, count);
        }

        return result;
    }

    // Adds one win or loss to a player's saved stats
    private static void Bump(GDDictionary players, string name, string field)
    {
        GDDictionary entry = players.ContainsKey(name) ? players[name].AsGodotDictionary() : new GDDictionary { { "wins", 0 }, { "losses", 0 } };

        entry[field] = entry[field].AsInt32() + 1;
        players[name] = entry;
    }

    // Loads the leaderboard file or creates a default result
    private static GDDictionary Load()
    {
        var root = new GDDictionary
        {
            { "players", new GDDictionary() },
            { "last_match", -1 }
        };

        if (!FileAccess.FileExists(FilePath))
        {
            return root;
        }

        using FileAccess file = FileAccess.Open(FilePath, FileAccess.ModeFlags.Read);

        if (file == null)
        {
            return root;
        }

        Variant parsed = Json.ParseString(file.GetAsText());

        if (parsed.VariantType != Variant.Type.Dictionary)
        {
            return root;
        }

        GDDictionary loaded = parsed.AsGodotDictionary();

        if (loaded.ContainsKey("players"))
        {
            root["players"] = loaded["players"];
        }

        if (loaded.ContainsKey("last_match"))
        {
            root["last_match"] = loaded["last_match"];
        }

        return root;
    }

    // Writes the leaderboard data to the local save file
    private static void Save(GDDictionary root)
    {
        using FileAccess file = FileAccess.Open(FilePath, FileAccess.ModeFlags.Write);

        file?.StoreString(Json.Stringify(root));
    }

    // Converts the saved leaderboard to JSON for network sync
    public static string ToJson()
    {
        return Json.Stringify(Load());
    }

    // Saves leaderboard data received from the server
    public static void SaveSnapshot(string json)
    {
        Variant parsed = Json.ParseString(json);

        if (parsed.VariantType != Variant.Type.Dictionary)
        {
            return;
        }

        GDDictionary loaded = parsed.AsGodotDictionary();

        if (!loaded.ContainsKey("players") || !loaded.ContainsKey("last_match"))
        {
            return;
        }

        Save(loaded);
    }

    // Builds readable leaderboard text for the end screen
    public static string FormatTop(int count)
    {
        var top = GetTop(count);

        if (top.Count == 0)
        {
            return "No matches yet.";
        }

        string text = "Leaderboard\n";

        for (int i = 0; i < top.Count; i++)
        {
            text += $"{i + 1}. {top[i].Name}   {top[i].Wins}W - {top[i].Losses}L\n";
        }

        return text.TrimEnd('\n');
    }
}