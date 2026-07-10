using System.Diagnostics;
using System.Runtime.InteropServices;

namespace ValorantPriorityTray;

internal static class Program
{
    private const string MutexName = @"Local\ValorantPriorityTray.SingleInstance";

    [STAThread]
    private static void Main()
    {
        using var mutex = new Mutex(true, MutexName, out bool firstInstance);
        if (!firstInstance)
        {
            MessageBox.Show(
                "Valorant Priority Tray est déjà actif dans la zone de notification.",
                "Valorant Priority Tray",
                MessageBoxButtons.OK,
                MessageBoxIcon.Information);
            return;
        }

        ApplicationConfiguration.Initialize();
        Application.Run(new TrayApplicationContext());
    }
}

internal sealed class TrayApplicationContext : ApplicationContext
{
    private const string ProcessName = "VALORANT-Win64-Shipping";
    private const string TaskName = "Valorant Priority Tray";
    private const int CheckIntervalMs = 2_000;

    private readonly NotifyIcon _trayIcon;
    private readonly ToolStripMenuItem _statusItem;
    private readonly ToolStripMenuItem _startupItem;
    private readonly System.Windows.Forms.Timer _timer;
    private int? _lastPid;
    private bool _priorityWasSet;
    private bool _isChecking;

    public TrayApplicationContext()
    {
        _statusItem = new ToolStripMenuItem("En attente de VALORANT…") { Enabled = false };
        _startupItem = new ToolStripMenuItem("Démarrer avec Windows") { CheckOnClick = true };
        _startupItem.Click += (_, _) => ToggleStartup();

        var checkNowItem = new ToolStripMenuItem("Vérifier maintenant");
        checkNowItem.Click += (_, _) => CheckValorantPriority(showNotificationOnSuccess: true);

        var quitItem = new ToolStripMenuItem("Quitter");
        quitItem.Click += (_, _) => ExitThread();

        var menu = new ContextMenuStrip();
        menu.Items.AddRange([
            _statusItem,
            new ToolStripSeparator(),
            checkNowItem,
            _startupItem,
            new ToolStripSeparator(),
            quitItem
        ]);

        _trayIcon = new NotifyIcon
        {
            Icon = SystemIcons.Shield,
            Text = "Valorant Priority Tray",
            ContextMenuStrip = menu,
            Visible = true
        };
        _trayIcon.DoubleClick += (_, _) => CheckValorantPriority(showNotificationOnSuccess: true);

        _startupItem.Checked = StartupTaskExists();
        if (!_startupItem.Checked)
        {
            _startupItem.Checked = CreateStartupTask();
            if (!_startupItem.Checked)
                ShowBalloon("Démarrage automatique non configuré", "Activez-le depuis le menu de l’icône.", ToolTipIcon.Warning);
        }

        _timer = new System.Windows.Forms.Timer { Interval = CheckIntervalMs };
        _timer.Tick += (_, _) => CheckValorantPriority(showNotificationOnSuccess: false);
        _timer.Start();

        CheckValorantPriority(showNotificationOnSuccess: false);
    }

    private void CheckValorantPriority(bool showNotificationOnSuccess)
    {
        if (_isChecking)
            return;

        _isChecking = true;
        try
        {
            Process? process = Process.GetProcessesByName(ProcessName).FirstOrDefault();
            if (process is null)
            {
                _lastPid = null;
                _priorityWasSet = false;
                SetStatus("En attente de VALORANT…", "Valorant Priority Tray — en attente");
                return;
            }

            using (process)
            {
                bool newProcess = _lastPid != process.Id;
                _lastPid = process.Id;

                if (!newProcess && _priorityWasSet && NativeMethods.IsAboveNormal(process.Id))
                {
                    SetStatus("Priorité : supérieure à la normale", "VALORANT — priorité supérieure à la normale");
                    if (showNotificationOnSuccess)
                        ShowBalloon("VALORANT détecté", "La priorité est déjà supérieure à la normale.", ToolTipIcon.Info);
                    return;
                }

                if (NativeMethods.SetAboveNormal(process.Id))
                {
                    _priorityWasSet = true;
                    SetStatus("Priorité : supérieure à la normale", "VALORANT — priorité supérieure à la normale");
                    if (newProcess || showNotificationOnSuccess)
                        ShowBalloon("Priorité appliquée", "VALORANT est en priorité supérieure à la normale.", ToolTipIcon.Info);
                }
                else
                {
                    _priorityWasSet = false;
                    SetStatus("VALORANT détecté — accès refusé", "VALORANT — impossible de modifier la priorité");
                }
            }
        }
        catch
        {
            _priorityWasSet = false;
            SetStatus("Erreur temporaire — nouvelle tentative…", "Valorant Priority Tray — nouvelle tentative");
        }
        finally
        {
            _isChecking = false;
        }
    }

    private void ToggleStartup()
    {
        bool wanted = _startupItem.Checked;
        bool success = wanted ? CreateStartupTask() : DeleteStartupTask();
        _startupItem.Checked = success ? wanted : !wanted;

        if (!success)
            ShowBalloon("Impossible de modifier le démarrage", "La tâche planifiée n’a pas pu être mise à jour.", ToolTipIcon.Error);
    }

    private static bool StartupTaskExists() => RunSchtasks("/Query", "/TN", TaskName) == 0;

    private static bool CreateStartupTask()
    {
        string executable = Environment.ProcessPath ?? Application.ExecutablePath;
        string taskCommand = $"\"{executable}\"";
        return RunSchtasks("/Create", "/TN", TaskName, "/TR", taskCommand, "/SC", "ONLOGON", "/RL", "HIGHEST", "/F") == 0;
    }

    private static bool DeleteStartupTask() =>
        !StartupTaskExists() || RunSchtasks("/Delete", "/TN", TaskName, "/F") == 0;

    private static int RunSchtasks(params string[] arguments)
    {
        try
        {
            var startInfo = new ProcessStartInfo
            {
                FileName = Path.Combine(Environment.SystemDirectory, "schtasks.exe"),
                UseShellExecute = false,
                CreateNoWindow = true,
                WindowStyle = ProcessWindowStyle.Hidden
            };
            foreach (string argument in arguments)
                startInfo.ArgumentList.Add(argument);

            using var process = Process.Start(startInfo);
            if (process is null)
                return -1;
            process.WaitForExit(5_000);
            return process.HasExited ? process.ExitCode : -1;
        }
        catch
        {
            return -1;
        }
    }

    private void SetStatus(string menuText, string tooltip)
    {
        _statusItem.Text = menuText;
        _trayIcon.Text = tooltip.Length <= 127 ? tooltip : tooltip[..127];
    }

    private void ShowBalloon(string title, string text, ToolTipIcon icon)
    {
        _trayIcon.BalloonTipTitle = title;
        _trayIcon.BalloonTipText = text;
        _trayIcon.BalloonTipIcon = icon;
        _trayIcon.ShowBalloonTip(3_000);
    }

    protected override void ExitThreadCore()
    {
        _timer.Stop();
        _timer.Dispose();
        _trayIcon.Visible = false;
        _trayIcon.Dispose();
        base.ExitThreadCore();
    }
}

internal static class NativeMethods
{
    private const uint ProcessSetInformation = 0x0200;
    private const uint ProcessQueryLimitedInformation = 0x1000;
    private const uint AboveNormalPriorityClass = 0x00008000;

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern nint OpenProcess(uint desiredAccess, bool inheritHandle, int processId);

    [DllImport("kernel32.dll", SetLastError = true)]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool SetPriorityClass(nint processHandle, uint priorityClass);

    [DllImport("kernel32.dll", SetLastError = true)]
    private static extern uint GetPriorityClass(nint processHandle);

    [DllImport("kernel32.dll")]
    [return: MarshalAs(UnmanagedType.Bool)]
    private static extern bool CloseHandle(nint handle);

    internal static bool SetAboveNormal(int processId)
    {
        nint handle = OpenProcess(ProcessSetInformation, false, processId);
        if (handle == 0)
            return false;

        try
        {
            return SetPriorityClass(handle, AboveNormalPriorityClass);
        }
        finally
        {
            CloseHandle(handle);
        }
    }

    internal static bool IsAboveNormal(int processId)
    {
        nint handle = OpenProcess(ProcessQueryLimitedInformation, false, processId);
        if (handle == 0)
            return false;

        try
        {
            return GetPriorityClass(handle) == AboveNormalPriorityClass;
        }
        finally
        {
            CloseHandle(handle);
        }
    }
}
