using Godot;

public static class MenuState
{
    public enum Mode
    {
        None,
        Host,
        Join
    }

    public static Mode Pending = Mode.None;
    public static string Address = "127.0.0.1";
    public static string PlayerName = "Player";
    public static Color PlayerColor = new Color(0.3f, 0.8f, 1.0f);

    private const string ProfilePath = "user://profile.cfg";

    static MenuState()
    {
        Load();
    }

    public static Color EnsureVisible(Color color)
    {
        return Color.FromHsv(color.H, color.S, Mathf.Max(color.V, 0.55f));
    }

    public static void Load()
    {
        var config = new ConfigFile();

        if (config.Load(ProfilePath) != Error.Ok)
        {
            return;
        }

        PlayerName = config.GetValue("profile", "name", PlayerName).AsString();
        PlayerColor = config.GetValue("profile", "color", PlayerColor).AsColor();
    }

    public static void Save()
    {
        var config = new ConfigFile();

        config.SetValue("profile", "name", PlayerName);
        config.SetValue("profile", "color", PlayerColor);
        config.Save(ProfilePath);
    }
}