using Godot;

// Builds the main menu and handles its buttons
public partial class MainMenu : Control
{
    private const string GameScene = "res://Scenes/main.tscn";

    private LineEdit _addressInput;
    private Label _messageLabel;
    private LineEdit _nameInput;
    private ColorPickerButton _colorPicker;
    private Label _leaderboardLabel;

    // Builds the menu controls and adds them to the screen
    public override void _Ready()
    {
        SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);

        var center = new CenterContainer();
        center.SetAnchorsAndOffsetsPreset(LayoutPreset.FullRect);
        AddChild(center);

        var box = new VBoxContainer
        {
            CustomMinimumSize = new Vector2(360, 0)
        };
        box.AddThemeConstantOverride("separation", 12);
        center.AddChild(box);

        var title = new Label
        {
            Text = "SOUNDBOUND",
            HorizontalAlignment = HorizontalAlignment.Center
        };
        title.AddThemeFontSizeOverride("font_size", 56);
        box.AddChild(title);

        box.AddChild(new Label
        {
            Text = "You can't see you listen.",
            HorizontalAlignment = HorizontalAlignment.Center
        });

        _nameInput = new LineEdit
        {
            Text = MenuState.PlayerName,
            PlaceholderText = "Your name",
            MaxLength = 12
        };
        box.AddChild(_nameInput);

        var colorRow = new HBoxContainer();
        colorRow.AddChild(new Label { Text = "Color" });

        _colorPicker = new ColorPickerButton
        {
            Color = MenuState.PlayerColor,
            EditAlpha = false,
            CustomMinimumSize = new Vector2(0, 32),
            SizeFlagsHorizontal = SizeFlags.ExpandFill
        };
        colorRow.AddChild(_colorPicker);

        box.AddChild(colorRow);

        _addressInput = new LineEdit
        {
            Text = MenuState.Address,
            PlaceholderText = "Server address"
        };
        box.AddChild(_addressInput);

        var hostButton = new Button { Text = "Host game" };
        hostButton.Pressed += OnHostPressed;
        box.AddChild(hostButton);

        var joinButton = new Button { Text = "Join game" };
        joinButton.Pressed += OnJoinPressed;
        box.AddChild(joinButton);

        var leaderboardButton = new Button { Text = "Leaderboard" };
        leaderboardButton.Pressed += OnLeaderboardPressed;
        box.AddChild(leaderboardButton);

        _leaderboardLabel = new Label
        {
            Visible = false,
            HorizontalAlignment = HorizontalAlignment.Center
        };
        box.AddChild(_leaderboardLabel);

        var quitButton = new Button { Text = "Quit" };
        quitButton.Pressed += OnQuitPressed;
        box.AddChild(quitButton);

        _messageLabel = new Label
        {
            HorizontalAlignment = HorizontalAlignment.Center
        };
        box.AddChild(_messageLabel);

        box.AddChild(new Label
        {
            Text = "WASD: move    Shift: sneak\n" + "Space: echo    F: attack\n" + "Esc: back to menu",
            HorizontalAlignment = HorizontalAlignment.Center
        });

        hostButton.GrabFocus();
    }

    // Starts hosting a new game
    private void OnHostPressed()
    {
        SaveProfile();

        MenuState.Pending = MenuState.Mode.Host;
        GetTree().ChangeSceneToFile(GameScene);
    }

    // Joins the server address entered by the player
    private void OnJoinPressed()
    {
        string address = _addressInput.Text.Trim();

        if (string.IsNullOrEmpty(address))
        {
            _messageLabel.Text = "Enter a server address.";
            return;
        }

        SaveProfile();

        MenuState.Address = address;
        MenuState.Pending = MenuState.Mode.Join;
        GetTree().ChangeSceneToFile(GameScene);
    }

    // Closes the game
    private void OnQuitPressed()
    {
        GetTree().Quit();
    }

    // Updates and saves the player's profile settings
    private void SaveProfile()
    {
        string name = _nameInput.Text.Trim();

        MenuState.PlayerName = string.IsNullOrEmpty(name) ? "Player" : name;
        MenuState.PlayerColor = MenuState.EnsureVisible(_colorPicker.Color);
        MenuState.Save();
    }

    // Shows or hides the top five saved players
    private void OnLeaderboardPressed()
    {
        if (_leaderboardLabel.Visible)
        {
            _leaderboardLabel.Visible = false;
            return;
        }

        var top = Leaderboard.GetTop(5);

        if (top.Count == 0)
        {
            _leaderboardLabel.Text = "No matches played yet.";
        }
        else
        {
            string text = "Top players\n";

            for (int i = 0; i < top.Count; i++)
            {
                text += $"{i + 1}. {top[i].Name}   " + $"{top[i].Wins}W - {top[i].Losses}L\n";
            }

            _leaderboardLabel.Text = text;
        }

        _leaderboardLabel.Visible = true;
    }
}