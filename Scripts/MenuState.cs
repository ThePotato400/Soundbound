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
}