// Talk log: what it heard, what it said, what it did. Handy when it misunderstands you.
namespace SpaceSimPit;

sealed class LogForm : Form
{
    public LogForm(Copilot app)
    {
        Text = "SC Voice Copilot: talk log";
        Icon = Copilot.AppIcon;
        ClientSize = new Size(720, 420);
        var box = new TextBox { Dock = DockStyle.Fill, Multiline = true, ReadOnly = true, ScrollBars = ScrollBars.Vertical, Font = new Font("Consolas", 10f), BackColor = Color.FromArgb(16, 20, 26), ForeColor = Color.FromArgb(150, 220, 255) };
        lock (app.Log) box.Lines = [.. app.Log];
        Controls.Add(box);
        void Add(string l) { box.AppendText(Environment.NewLine + l); }
        app.Logged += Add;
        FormClosed += (_, _) => app.Logged -= Add;
        Shown += (_, _) => { box.SelectionStart = box.TextLength; box.ScrollToCaret(); };
    }
}
