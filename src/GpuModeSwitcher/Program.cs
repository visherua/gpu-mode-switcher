using System.Diagnostics;
using System.Drawing;
using System.Reflection;
using System.Windows.Forms;

internal static class Program
{
    [STAThread]
    private static void Main()
    {
        ApplicationConfiguration.Initialize();
        using var mutex = new Mutex(true, "Local\\GpuModeSwitcher", out bool first);
        if (!first) return;
        try { using var app = new GpuTray(); Application.Run(app); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "GPU Mode Switcher", MessageBoxButtons.OK, MessageBoxIcon.Error); }
    }
}

internal sealed class GpuTray : ApplicationContext
{
    private readonly string smi;
    private readonly string gpu;
    private readonly NotifyIcon tray;
    private readonly ContextMenuStrip menu = new();
    private readonly ToolStripMenuItem work = new("Working Mode - 1400 MHz");
    private readonly ToolStripMenuItem game = new("Gaming Mode - GPU Boost");
    private readonly Icon workIcon = LoadIcon("working.ico");
    private readonly Icon gameIcon = LoadIcon("gaming.ico");
    private bool? working;

    public GpuTray()
    {
        smi = FindSmi();
        var matches = Run("--query-gpu=uuid,name", "--format=csv,noheader")
            .Split('\n', StringSplitOptions.RemoveEmptyEntries)
            .Select(line => line.Trim().Split(',', 2))
            .Where(p => p.Length == 2 && p[1].Trim() == "NVIDIA GeForce RTX 5070 Ti")
            .ToArray();
        if (matches.Length != 1) throw new InvalidOperationException("Expected exactly one NVIDIA GeForce RTX 5070 Ti. Found: " + matches.Length);
        gpu = matches[0][0].Trim();
        work.Click += (_, _) => Apply(true);
        game.Click += (_, _) => Apply(false);
        var status = new ToolStripMenuItem("Show current GPU clock");
        status.Click += (_, _) => ShowClock();
        var exit = new ToolStripMenuItem("Exit and restore GPU Boost");
        exit.Click += (_, _) => { if (Apply(false)) ExitThread(); };
        menu.Items.AddRange(new ToolStripItem[] { work, game, new ToolStripSeparator(), status, exit });
        tray = new NotifyIcon { Icon = SystemIcons.Application, Text = "GPU Mode Switcher - unknown", ContextMenuStrip = menu, Visible = true };
        tray.MouseClick += (_, e) => { if (e.Button == MouseButtons.Left) Apply(working != true); };
        Apply(true);
    }

    private bool Apply(bool target)
    {
        try
        {
            if (target) Run("-i", gpu, "-lgc", "0,1400");
            else Run("-i", gpu, "-rgc");
            working = target;
            tray.Icon = target ? workIcon : gameIcon;
            tray.Text = target ? "Working Mode - requested 1400 MHz limit" : "Gaming Mode - GPU Boost restored";
            work.Checked = target;
            game.Checked = !target;
            return true;
        }
        catch (Exception ex)
        {
            working = null;
            tray.Icon = SystemIcons.Warning;
            tray.Text = "GPU Mode Switcher - state unknown";
            work.Checked = game.Checked = false;
            MessageBox.Show(ex.Message, "GPU mode change failed", MessageBoxButtons.OK, MessageBoxIcon.Error);
            return false;
        }
    }

    private void ShowClock()
    {
        try { MessageBox.Show(Run("-i", gpu, "--query-gpu=name,clocks.gr,utilization.gpu,power.draw", "--format=csv"), "GPU status"); }
        catch (Exception ex) { MessageBox.Show(ex.Message, "GPU status error"); }
    }

    private static string FindSmi()
    {
        string[] candidates = {
            Path.Combine(Environment.SystemDirectory, "nvidia-smi.exe"),
            Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ProgramFiles), "NVIDIA Corporation", "NVSMI", "nvidia-smi.exe")
        };
        return candidates.FirstOrDefault(File.Exists) ?? throw new FileNotFoundException("nvidia-smi.exe not found in the standard NVIDIA driver locations.");
    }

    private string Run(params string[] args)
    {
        var info = new ProcessStartInfo(smi) { UseShellExecute = false, RedirectStandardOutput = true, RedirectStandardError = true, CreateNoWindow = true };
        foreach (var arg in args) info.ArgumentList.Add(arg);
        using var p = Process.Start(info) ?? throw new InvalidOperationException("Unable to start nvidia-smi.");
        var output = p.StandardOutput.ReadToEndAsync();
        var error = p.StandardError.ReadToEndAsync();
        if (!p.WaitForExit(10000)) { p.Kill(); throw new TimeoutException("nvidia-smi timed out; GPU mode is unknown."); }
        var stdout = output.GetAwaiter().GetResult().Trim();
        var stderr = error.GetAwaiter().GetResult().Trim();
        if (p.ExitCode != 0) throw new InvalidOperationException($"nvidia-smi exit code {p.ExitCode}\n{stdout}\n{stderr}");
        return stdout;
    }

    private static Icon LoadIcon(string name)
    {
        using var stream = Assembly.GetExecutingAssembly().GetManifestResourceStream(name) ?? throw new InvalidOperationException("Missing icon: " + name);
        using var icon = new Icon(stream);
        return (Icon)icon.Clone();
    }

    protected override void Dispose(bool disposing)
    {
        if (disposing) { tray.Visible = false; tray.Dispose(); menu.Dispose(); workIcon.Dispose(); gameIcon.Dispose(); }
        base.Dispose(disposing);
    }
}
