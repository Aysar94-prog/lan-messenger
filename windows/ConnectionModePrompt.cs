namespace LanMessenger;

// Small modal chooser shown when the user clicks "Go offline"/"Messages only" while connected.
// Three-way (offline / messages-only / cancel, or offline / back-to-fully-online / cancel), which a
// message box with fixed button texts cannot express.
static class ConnectionModePrompt
{
    public enum Choice { Cancel, Offline, MessagesOnly, FullOnline }

    // currentlyMessagesOnly: whether the user is already in "Messages only" (changes the second
    // option from "switch to Messages only" to "go back to fully online").
    public static Choice Show(IWin32Window owner, bool currentlyMessagesOnly)
    {
        using var form = new ThemedForm
        {
            Text = "Go offline",
            FormBorderStyle = FormBorderStyle.FixedDialog,
            StartPosition = FormStartPosition.CenterParent,
            MinimizeBox = false, MaximizeBox = false, Font = Theme.Font(10.5f),
            AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink,
        };
        var result = Choice.Cancel;
        var panel = new TableLayoutPanel { AutoSize = true, AutoSizeMode = AutoSizeMode.GrowAndShrink, ColumnCount = 1, Padding = new Padding(20, 16, 20, 16) };
        panel.Controls.Add(new Label { Text = "Stay reachable for messages, or go fully offline?", AutoSize = true, Margin = new Padding(0, 0, 0, 12) });
        void Add(string text, Choice choice, bool primary = false, bool plain = false)
        {
            var button = new RoundButton { Text = text, Primary = primary, Plain = plain, Size = new Size(340, 40), Anchor = AnchorStyles.Left | AnchorStyles.Right, Margin = new Padding(0, 4, 0, 4) };
            button.Click += (_, _) => { result = choice; form.Close(); };
            panel.Controls.Add(button);
            if (choice == Choice.Cancel) form.CancelButton = button;
        }
        if (currentlyMessagesOnly) Add("Allow calls again (fully online)", Choice.FullOnline, primary: true);
        else Add("Messages only (no calls)", Choice.MessagesOnly, primary: true);
        Add("Offline (everything)", Choice.Offline);
        Add("Cancel", Choice.Cancel, plain: true);
        form.Controls.Add(panel);
        form.ShowDialog(owner);
        return result;
    }
}
