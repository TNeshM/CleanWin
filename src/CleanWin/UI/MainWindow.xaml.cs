using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.ComponentModel;
using System.Diagnostics;
using System.IO;
using System.Linq;
using System.Runtime.CompilerServices;
using System.Text;
using System.Threading.Tasks;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;
using CleanWin.Core;
using CleanWin.Models;
using Microsoft.Win32;

namespace CleanWin.UI;

public sealed class TweakViewModel : INotifyPropertyChanged
{
    private bool _isSelected;
    private bool _isExpanded;
    private TweakStatus _status = TweakStatus.Unknown;
    private string _scanDetails = string.Empty;

    public required TweakDefinition Definition { get; init; }

    public bool IsSelected
    {
        get => _isSelected;
        set { _isSelected = value; OnPropertyChanged(); }
    }

    public bool IsExpanded
    {
        get => _isExpanded;
        set { _isExpanded = value; OnPropertyChanged(); }
    }

    public TweakStatus Status
    {
        get => _status;
        set { _status = value; OnPropertyChanged(); }
    }

    public string ScanDetails
    {
        get => _scanDetails;
        set { _scanDetails = value; OnPropertyChanged(); OnPropertyChanged(nameof(TechnicalSummary)); }
    }

    public bool HasOnlineHostsSource =>
        Definition.HostsActions.Any(h => !string.IsNullOrEmpty(h.OnlineSourceUrl));

    public string TechnicalSummary
    {
        get
        {
            var sb = new StringBuilder();
            if (!string.IsNullOrWhiteSpace(ScanDetails))
            {
                sb.AppendLine("Текущее состояние:");
                sb.AppendLine(ScanDetails);
                sb.AppendLine();
            }

            if (Definition.RegistryActions.Count > 0)
            {
                sb.AppendLine("Реестр:");
                foreach (var r in Definition.RegistryActions)
                    sb.AppendLine($"  {r.Hive}\\{r.SubKey} [{r.ValueName}] = {r.DesiredValue}");
            }
            if (Definition.ServiceActions.Count > 0)
            {
                sb.AppendLine("Службы:");
                foreach (var s in Definition.ServiceActions)
                    sb.AppendLine($"  {s.ServiceName} -> StartType={s.DesiredStartType}");
            }
            if (Definition.TaskActions.Count > 0)
            {
                sb.AppendLine("Задачи планировщика:");
                foreach (var t in Definition.TaskActions)
                    sb.AppendLine($"  {t.FolderPath}\\{t.TaskName}");
            }
            if (Definition.HostsActions.Count > 0)
            {
                sb.AppendLine("Блокировка hosts:");
                foreach (var h in Definition.HostsActions)
                    sb.AppendLine($"  Блок '{h.BlockId}': {h.Domains.Count} доменов");
            }
            return sb.ToString().TrimEnd();
        }
    }

    public event PropertyChangedEventHandler? PropertyChanged;

    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class AuditChannelViewModel
{
    public required PrivacyChannelItem Item { get; init; }
    public string ProgressLabel => $"({Item.ProtectedCount} из {Item.TotalCount} мер отключено)";
    public bool CanDisable => Item.Status != PrivacyChannelStatus.Protected;
}

public sealed class StartupItemViewModel
{
    public required StartupItem Item { get; init; }
    public string StatusText => Item.IsEnabled ? "Включён в автозагрузку" : "Отключён";
    public Brush StatusBg => Item.IsEnabled
        ? new SolidColorBrush(Color.FromRgb(0x4E, 0x23, 0x27))
        : new SolidColorBrush(Color.FromRgb(0x16, 0x43, 0x2E));
    public Brush StatusFg => Item.IsEnabled
        ? new SolidColorBrush(Color.FromRgb(0xFF, 0x7B, 0x72))
        : new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50));
    public string ActionButtonText => Item.IsSystemCritical
        ? "Защищено"
        : Item.IsEnabled ? "Отключить" : "Включить";
    public bool CanToggle => !Item.IsSystemCritical;
    public bool CanOpenFolder => !string.IsNullOrEmpty(Item.ExecutablePath) || File.Exists(Item.Command);
    public bool CanCheckVt => !string.IsNullOrEmpty(Item.ExecutablePath) && File.Exists(Item.ExecutablePath);
    public bool HasSignatureBadge => Item.Signature.Status != SignatureStatus.Unknown;
    public string SigText => FormatSignatureText(Item.Signature);
    public Brush SigBg => FormatSignatureBg(Item.Signature.Status);
    public Brush SigFg => FormatSignatureFg(Item.Signature.Status);

    internal static string FormatSignatureText(SignatureInfo sig) => sig.Status switch
    {
        SignatureStatus.Valid => string.IsNullOrEmpty(sig.SignerName)
            ? "Подписан ✓"
            : $"Подпись: {sig.SignerName}",
        SignatureStatus.Unsigned => "⚠ Без подписи",
        SignatureStatus.Invalid => "✕ Подпись невалидна",
        _ => string.Empty
    };

    internal static Brush FormatSignatureBg(SignatureStatus st) => st switch
    {
        SignatureStatus.Valid => new SolidColorBrush(Color.FromRgb(0x16, 0x43, 0x2E)),
        SignatureStatus.Unsigned => new SolidColorBrush(Color.FromRgb(0x5A, 0x43, 0x18)),
        SignatureStatus.Invalid => new SolidColorBrush(Color.FromRgb(0x4E, 0x23, 0x27)),
        _ => new SolidColorBrush(Color.FromRgb(0x23, 0x29, 0x38))
    };

    internal static Brush FormatSignatureFg(SignatureStatus st) => st switch
    {
        SignatureStatus.Valid => new SolidColorBrush(Color.FromRgb(0x3F, 0xB9, 0x50)),
        SignatureStatus.Unsigned => new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41)),
        SignatureStatus.Invalid => new SolidColorBrush(Color.FromRgb(0xFF, 0x7B, 0x72)),
        _ => new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8))
    };
}

public sealed class ProcessGroupViewModel : INotifyPropertyChanged
{
    private bool _isTrusted;

    public required BackgroundAppGroup Group { get; init; }

    public bool IsTrusted
    {
        get => _isTrusted;
        set
        {
            _isTrusted = value;
            OnPropertyChanged();
            OnPropertyChanged(nameof(TrustButtonText));
        }
    }

    public string TrustButtonText => IsTrusted ? "Не своё" : "Доверять";
    public bool CanTrust => !Group.IsProtectedSystem;

    public Brush BadgeBg => Group.IsProtectedSystem
        ? new SolidColorBrush(Color.FromRgb(0x2B, 0x30, 0x3A))
        : Group.HasVisibleWindow
            ? new SolidColorBrush(Color.FromRgb(0x1E, 0x3A, 0x5F))
            : new SolidColorBrush(Color.FromRgb(0x5A, 0x43, 0x18));
    public Brush BadgeFg => Group.IsProtectedSystem
        ? new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8))
        : Group.HasVisibleWindow
            ? new SolidColorBrush(Color.FromRgb(0x93, 0xC5, 0xFD))
            : new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41));
    public string RamText => $"ОЗУ: {Group.MemoryMb:0.#} МБ";
    public Brush RamBg => Group.MemoryMb >= 350
        ? new SolidColorBrush(Color.FromRgb(0x4E, 0x23, 0x27))
        : Group.MemoryMb >= 150
            ? new SolidColorBrush(Color.FromRgb(0x4C, 0x39, 0x16))
            : new SolidColorBrush(Color.FromRgb(0x23, 0x29, 0x38));
    public Brush RamFg => Group.MemoryMb >= 350
        ? new SolidColorBrush(Color.FromRgb(0xFF, 0x7B, 0x72))
        : Group.MemoryMb >= 150
            ? new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41))
            : new SolidColorBrush(Color.FromRgb(0xCB, 0xD5, 0xE1));
    public string MetricsText => $"Процессов: {Group.InstanceCount}  •  TCP-соединений: {Group.ActiveTcpConnections}";
    public string NetworkText => Group.ActiveTcpConnections > 0
        ? $"Активная сеть: {DnsResolveEngine.FormatEndpointsSummary(Group.RemoteEndpointsSummary)}"
        : "Активных внешних соединений сейчас нет";
    public Brush NetworkFg => Group.ActiveTcpConnections > 0
        ? new SolidColorBrush(Color.FromRgb(0xF8, 0x71, 0x71))
        : new SolidColorBrush(Color.FromRgb(0x94, 0xA3, 0xB8));
    public string PathText => !string.IsNullOrEmpty(Group.ExecutablePath)
        ? Group.ExecutablePath!
        : $"Процесс: {Group.ProcessName}.exe (путь скрыт системой — запустите от Администратора)";
    public bool CanOpenFolder => !string.IsNullOrEmpty(Group.ExecutablePath);
    public bool HasSignatureBadge => Group.Signature.Status != SignatureStatus.Unknown;
    public string SigText => StartupItemViewModel.FormatSignatureText(Group.Signature);
    public Brush SigBg => StartupItemViewModel.FormatSignatureBg(Group.Signature.Status);
    public Brush SigFg => StartupItemViewModel.FormatSignatureFg(Group.Signature.Status);
    public bool CanKill => !Group.IsProtectedSystem;
    public bool CanToggleFirewall => !Group.IsProtectedSystem && !string.IsNullOrEmpty(Group.ExecutablePath);
    public string FirewallButtonText => Group.IsFirewallBlocked ? "Разблокировать сеть" : "Заблокировать сеть";

    public void NotifyNetworkUpdated() => OnPropertyChanged(nameof(NetworkText));

    public event PropertyChangedEventHandler? PropertyChanged;
    private void OnPropertyChanged([CallerMemberName] string? name = null) =>
        PropertyChanged?.Invoke(this, new PropertyChangedEventArgs(name));
}

public sealed class BackupItemViewModel
{
    public required BackupSnapshot Snapshot { get; init; }
    public string Label => Snapshot.Label;
    public string SummaryLine =>
        $"{Snapshot.CreatedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm:ss}  •  " +
        $"Твиков: {Snapshot.TweakIds.Count}, Реестр: {Snapshot.RegistryEntries.Count}, " +
        $"Служб: {Snapshot.ServiceEntries.Count}, Задач: {Snapshot.TaskEntries.Count}, hosts: {Snapshot.HostsEntries.Count}";
}

public partial class MainWindow : Window
{
    private readonly List<TweakViewModel> _allTweaks = [];
    private readonly ObservableCollection<TweakViewModel> _visibleTweaks = [];
    private readonly ObservableCollection<AuditChannelViewModel> _auditChannels = [];
    private readonly List<StartupItem> _allStartupItems = [];
    private readonly ObservableCollection<StartupItemViewModel> _visibleStartupItems = [];
    private readonly List<BackgroundAppGroup> _allProcessGroups = [];
    private readonly ObservableCollection<ProcessGroupViewModel> _visibleProcessGroups = [];
    private readonly ObservableCollection<FirewallRuleItem> _firewallRules = [];
    private readonly ObservableCollection<BloatAppItem> _bloatApps = [];
    private readonly ObservableCollection<BackupItemViewModel> _backups = [];
    private Dictionary<string, TweakScanResult> _lastScan = new(StringComparer.OrdinalIgnoreCase);

    private UserConfig _config;
    private TrayIconHost? _trayHost;
    private DispatcherTimer? _guardTimer;
    private string _activeSection = "All";
    private string _processSortMode = "ram";
    private bool _isBusy;
    private bool _forceExit;
    private bool _startInTray;

    public MainWindow() : this(false) { }

    public MainWindow(bool startInTray)
    {
        _startInTray = startInTray;
        _config = UserConfigStore.Load();

        InitializeComponent();
        SourceInitialized += (_, _) => DwmHelper.EnableDarkTitleBar(this);

        foreach (var def in TweakCatalog.GetAll())
            _allTweaks.Add(new TweakViewModel { Definition = def });

        TweaksItemsControl.ItemsSource = _visibleTweaks;
        AuditItemsControl.ItemsSource = _auditChannels;
        StartupItemsControl.ItemsSource = _visibleStartupItems;
        ProcessesItemsControl.ItemsSource = _visibleProcessGroups;
        FirewallItemsControl.ItemsSource = _firewallRules;
        BloatItemsControl.ItemsSource = _bloatApps;
        BackupsItemsControl.ItemsSource = _backups;

        AutoStartCheck.IsChecked = UserConfigStore.IsAutoStartEnabled();
        StartupGuardCheck.IsChecked = _config.StartupGuardEnabled || startInTray;
        if (startInTray && !_config.StartupGuardEnabled)
        {
            _config.StartupGuardEnabled = true;
            UserConfigStore.Save(_config);
        }

        InitTrayAndGuard();
        UpdateAdminBadge();
        UpdateCategoryCounts();
        RefreshFilteredTweaks();
        RefreshBackupsList();

        Loaded += async (_, _) =>
        {
            AppendLog("CleanWin запущен. Выполняется начальное сканирование системы...");
            await RunScanAsync();
        };

        if (_startInTray)
        {
            _ = RunBackgroundStartupCheckAsync(notifyOnFirstScan: false);
            _ = RunScanAsync();
        }
    }

    private void InitTrayAndGuard()
    {
        _trayHost = new TrayIconHost(_config.StartupGuardEnabled);
        _trayHost.OpenRequested += () => Dispatcher.Invoke(RestoreFromTray);
        _trayHost.ScanStartupRequested += () => Dispatcher.Invoke(() => _ = RunBackgroundStartupCheckAsync(notifyOnFirstScan: true));
        _trayHost.ToggleGuardRequested += () => Dispatcher.Invoke(() =>
        {
            StartupGuardCheck.IsChecked = !(_config.StartupGuardEnabled);
            StartupGuardCheck_Click(StartupGuardCheck, new RoutedEventArgs());
        });
        _trayHost.ExitRequested += () => Dispatcher.Invoke(() =>
        {
            _forceExit = true;
            Close();
        });

        _trayHost.SetVisible(_config.StartupGuardEnabled || _startInTray);

        _guardTimer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(60) };
        _guardTimer.Tick += async (_, _) =>
        {
            if (_config.StartupGuardEnabled)
                await RunBackgroundStartupCheckAsync(notifyOnFirstScan: false);
        };
        if (_config.StartupGuardEnabled)
            _guardTimer.Start();
    }

    private void RestoreFromTray()
    {
        Show();
        if (WindowState == WindowState.Minimized)
            WindowState = WindowState.Normal;
        Activate();
    }

    protected override void OnClosing(CancelEventArgs e)
    {
        if (!_forceExit && _config.StartupGuardEnabled && _config.MinimizeToTrayWhenGuardEnabled)
        {
            e.Cancel = true;
            Hide();
            _trayHost?.SetVisible(true);
            _trayHost?.ShowBalloon("CleanWin работает в трее", "Страж автозагрузки активен. Нажмите правой кнопкой по иконке для выхода.");
            return;
        }

        _guardTimer?.Stop();
        _trayHost?.Dispose();
        base.OnClosing(e);
    }

    private async Task RunBackgroundStartupCheckAsync(bool notifyOnFirstScan)
    {
        try
        {
            var items = await StartupEngine.ScanAllAsync();
            var enabledIds = items.Where(i => i.IsEnabled).Select(i => i.Id).ToHashSet(StringComparer.OrdinalIgnoreCase);

            if (_config.KnownStartupIds.Count == 0)
            {
                _config.KnownStartupIds = enabledIds;
                UserConfigStore.Save(_config);
                if (notifyOnFirstScan)
                    _trayHost?.ShowBalloon("Страж автозагрузки", $"Базовый снимок сохранён ({enabledIds.Count} элементов).");
                return;
            }

            var newItems = items.Where(i => i.IsEnabled && !_config.KnownStartupIds.Contains(i.Id)).ToList();
            if (newItems.Count > 0)
            {
                foreach (var ni in newItems)
                    _config.KnownStartupIds.Add(ni.Id);
                UserConfigStore.Save(_config);

                var names = string.Join(", ", newItems.Take(3).Select(i => i.Name));
                _trayHost?.ShowBalloon(
                    "Обнаружен новый автозапуск!",
                    $"В автозагрузку добавлено: {names}. Откройте CleanWin → Автозагрузка, чтобы отключить.",
                    System.Windows.Forms.ToolTipIcon.Warning);

                AppendLog($"[Страж] Обнаружен новый автозапуск: {names}");
            }
            else if (notifyOnFirstScan)
            {
                _trayHost?.ShowBalloon("Страж автозагрузки", "Новых программ в автозагрузке не обнаружено.");
            }
        }
        catch
        {
            // Ignore transient background errors
        }
    }

    private void AutoStartCheck_Click(object sender, RoutedEventArgs e)
    {
        bool enable = AutoStartCheck.IsChecked == true;
        try
        {
            UserConfigStore.SetAutoStartEnabled(enable);
            AppendLog(enable
                ? "CleanWin добавлен в автозапуск Windows (тихий запуск в трей)."
                : "CleanWin удалён из автозапуска Windows.");

            if (enable && !_config.StartupGuardEnabled)
            {
                _config.StartupGuardEnabled = true;
                StartupGuardCheck.IsChecked = true;
                UserConfigStore.Save(_config);
                _trayHost?.SetVisible(true);
                _trayHost?.UpdateGuardState(true);
                _guardTimer?.Start();
            }
        }
        catch (Exception ex)
        {
            AutoStartCheck.IsChecked = !enable;
            AppendLog($"Ошибка настройки автозапуска: {ex.Message}");
        }
    }

    private void StartupGuardCheck_Click(object sender, RoutedEventArgs e)
    {
        bool enable = StartupGuardCheck.IsChecked == true;
        _config.StartupGuardEnabled = enable;
        UserConfigStore.Save(_config);

        _trayHost?.UpdateGuardState(enable);
        _trayHost?.SetVisible(enable);

        if (enable)
        {
            _guardTimer?.Start();
            _ = RunBackgroundStartupCheckAsync(notifyOnFirstScan: false);
            AppendLog("Страж автозагрузки включён (при закрытии окна программа свернётся в трей).");
        }
        else
        {
            _guardTimer?.Stop();
            AppendLog("Страж автозагрузки отключён.");
        }
    }

    private void UpdateAdminBadge()
    {
        if (AdminHelper.IsAdministrator())
        {
            AdminStatusText.Text = "Права: Администратор (полный доступ)";
            AdminStatusText.Foreground = new SolidColorBrush(Color.FromRgb(0x56, 0xD3, 0x64));
            ElevateButton.Visibility = Visibility.Collapsed;
        }
        else
        {
            AdminStatusText.Text = "Права: Обычный пользователь";
            AdminStatusText.Foreground = new SolidColorBrush(Color.FromRgb(0xE3, 0xB3, 0x41));
            ElevateButton.Visibility = Visibility.Visible;
        }
    }

    private void UpdateCategoryCounts()
    {
        NavAllText.Text = $"Все твики ({_allTweaks.Count})";
        NavAdsText.Text = $"Реклама и подсказки ({_allTweaks.Count(t => t.Definition.Category == TweakCategory.Ads)})";
        NavTelemetryText.Text = $"Телеметрия и приватность ({_allTweaks.Count(t => t.Definition.Category == TweakCategory.Telemetry)})";
        NavServicesText.Text = $"Фоновые службы ({_allTweaks.Count(t => t.Definition.Category == TweakCategory.Services)})";
        NavTasksText.Text = $"Задачи планировщика ({_allTweaks.Count(t => t.Definition.Category == TweakCategory.Tasks)})";
        NavAppsAndAIText.Text = $"Приложения, Edge и ИИ ({_allTweaks.Count(t => t.Definition.Category == TweakCategory.AppsAndAI)})";
        NavNetworkText.Text = $"Блокировка доменов ({_allTweaks.Count(t => t.Definition.Category == TweakCategory.Network)})";
    }

    private void RefreshFilteredTweaks()
    {
        _visibleTweaks.Clear();
        var query = SearchBox?.Text?.Trim() ?? string.Empty;
        if (SearchPlaceholder is not null)
            SearchPlaceholder.Visibility = string.IsNullOrEmpty(SearchBox?.Text) ? Visibility.Visible : Visibility.Collapsed;

        foreach (var vm in _allTweaks)
        {
            if (_activeSection != "All" &&
                Enum.TryParse<TweakCategory>(_activeSection, out var cat) &&
                vm.Definition.Category != cat)
            {
                continue;
            }

            if (!string.IsNullOrEmpty(query) &&
                !vm.Definition.Title.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !vm.Definition.Description.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !vm.Definition.Id.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }

            _visibleTweaks.Add(vm);
        }

        UpdateStats();
    }

    private void RefreshAuditView()
    {
        if (_lastScan.Count == 0) return;

        var channels = PrivacyAuditEngine.Evaluate(_lastScan);
        _auditChannels.Clear();
        foreach (var ch in channels)
            _auditChannels.Add(new AuditChannelViewModel { Item = ch });

        int totalMeasures = channels.Sum(c => c.TotalCount);
        int protectedMeasures = channels.Sum(c => c.ProtectedCount);
        int pct = totalMeasures > 0 ? (int)Math.Round(100.0 * protectedMeasures / totalMeasures) : 0;
        int activeChannels = channels.Count(c => c.Status != PrivacyChannelStatus.Protected);

        AuditScoreTitle.Text = $"Защита приватности: {pct}% ({protectedMeasures} из {totalMeasures} мер отключены)";
        AuditScoreSubtitle.Text = activeChannels == 0
            ? "Отлично: все основные каналы сбора данных и рекламы Windows заблокированы."
            : $"Обнаружено каналов со сбором данных или рекламой: {activeChannels} из {channels.Count}. Вы можете отключить их ниже в один клик.";
        AuditScoreBar.Value = pct;
        NavAuditText.Text = activeChannels > 0
            ? $"Что собирает Windows ({activeChannels})"
            : "Что собирает Windows ✓";

        // Anti-rollback profile status
        if (_config.SavedProfileTweakIds.Count == 0)
        {
            ProfileStatusTitle.Text = "Анти-откат после обновлений Windows (профиль не сохранён)";
            ProfileStatusSubtitle.Text = "Нажмите «Сохранить текущий профиль», чтобы зафиксировать свои отключённые твики и потом восстанавливать их в один клик.";
            RestoreProfileButton.IsEnabled = false;
        }
        else
        {
            var drifted = UserConfigStore.GetDriftedTweakIds(_config, _lastScan);
            if (drifted.Count == 0)
            {
                ProfileStatusTitle.Text = $"Анти-откат: профиль защищён ✓ ({_config.SavedProfileTweakIds.Count} твиков)";
                ProfileStatusSubtitle.Text = "Все сохранённые настройки на месте — Windows ничего не сбросила.";
                RestoreProfileButton.IsEnabled = false;
            }
            else
            {
                ProfileStatusTitle.Text = $"Анти-откат: обнаружен сброс ({drifted.Count} твиков снова активны!)";
                ProfileStatusSubtitle.Text = "Вероятно, обновление Windows вернуло часть настроек обратно. Нажмите «Восстановить мой профиль».";
                RestoreProfileButton.IsEnabled = true;

                if (_startInTray)
                    _trayHost?.ShowBalloon("CleanWin: сброс настроек", $"Обнаружено {drifted.Count} сброшенных твиков. Нажмите «Восстановить мой профиль».", System.Windows.Forms.ToolTipIcon.Warning);
            }
        }
    }

    private void SaveProfile_Click(object sender, RoutedEventArgs e)
    {
        var disabledIds = _allTweaks
            .Where(t => t.Status == TweakStatus.Disabled)
            .Select(t => t.Definition.Id)
            .ToList();

        if (disabledIds.Count == 0)
        {
            MessageBox.Show(this, "Сначала отключите нужные твики, затем сохраните профиль.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        _config.SavedProfileTweakIds = disabledIds;
        UserConfigStore.Save(_config);
        RefreshAuditView();
        AppendLog($"Профиль защиты сохранён ({disabledIds.Count} твиков).");
    }

    private async void RestoreProfile_Click(object sender, RoutedEventArgs e)
    {
        var driftedIds = UserConfigStore.GetDriftedTweakIds(_config, _lastScan).ToHashSet(StringComparer.OrdinalIgnoreCase);
        var defs = _allTweaks.Where(t => driftedIds.Contains(t.Definition.Id)).Select(t => t.Definition).ToList();
        await ApplySpecificTweaksAsync(defs);
    }

    private void UpdateStats()
    {
        int total = _allTweaks.Count;
        int disabled = _allTweaks.Count(t => t.Status == TweakStatus.Disabled);
        int active = _allTweaks.Count(t => t.Status == TweakStatus.Active || t.Status == TweakStatus.Partial);
        int selected = _allTweaks.Count(t => t.IsSelected);
        StatsText.Text = $"Всего: {total}  •  Отключено: {disabled}  •  Работает в Windows: {active}  •  Выбрано: {selected}";
    }

    private void SetBusy(bool busy)
    {
        _isBusy = busy;
        BusyBar.Visibility = busy ? Visibility.Visible : Visibility.Collapsed;
        ScanButton.IsEnabled = !busy;
        ApplyButton.IsEnabled = !busy;
        RevertButton.IsEnabled = !busy;
    }

    private void AppendLog(string message)
    {
        var line = $"[{DateTime.Now:HH:mm:ss}] {message}";
        if (LogTextBox.Text.Length > 0)
            LogTextBox.AppendText(Environment.NewLine + line);
        else
            LogTextBox.Text = line;
        LogTextBox.ScrollToEnd();
    }

    private async Task RunScanAsync()
    {
        if (_isBusy) return;
        SetBusy(true);
        try
        {
            var defs = _allTweaks.Select(t => t.Definition).ToList();
            _lastScan = await TweakExecutor.ScanAllAsync(defs);
            foreach (var vm in _allTweaks)
            {
                if (_lastScan.TryGetValue(vm.Definition.Id, out var res))
                {
                    vm.Status = res.Status;
                    vm.ScanDetails = res.DetailText;
                }
            }
            UpdateStats();
            RefreshAuditView();
            AppendLog("Сканирование завершено.");
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка сканирования: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void Nav_Checked(object sender, RoutedEventArgs e)
    {
        if (sender is not RadioButton rb || rb.Tag is not string tag || TweaksView is null)
            return;

        _activeSection = tag;
        bool isAudit = tag == "Audit";
        bool isStartup = tag == "Startup";
        bool isProcesses = tag == "Processes";
        bool isFirewall = tag == "Firewall";
        bool isBloat = tag == "Bloatware";
        bool isBackups = tag == "Backups";
        bool isTweaks = !isAudit && !isStartup && !isProcesses && !isFirewall && !isBloat && !isBackups;

        TweaksToolbar.Visibility = isTweaks ? Visibility.Visible : Visibility.Collapsed;
        TweaksView.Visibility = isTweaks ? Visibility.Visible : Visibility.Collapsed;
        AuditView.Visibility = isAudit ? Visibility.Visible : Visibility.Collapsed;
        StartupView.Visibility = isStartup ? Visibility.Visible : Visibility.Collapsed;
        ProcessesView.Visibility = isProcesses ? Visibility.Visible : Visibility.Collapsed;
        FirewallView.Visibility = isFirewall ? Visibility.Visible : Visibility.Collapsed;
        BloatwareView.Visibility = isBloat ? Visibility.Visible : Visibility.Collapsed;
        BackupsView.Visibility = isBackups ? Visibility.Visible : Visibility.Collapsed;

        if (isTweaks)
            RefreshFilteredTweaks();
        else if (isAudit)
            RefreshAuditView();
        else if (isStartup && _allStartupItems.Count == 0)
            _ = ScanStartupAsync();
        else if (isProcesses && _allProcessGroups.Count == 0)
            _ = ScanProcessesAsync();
        else if (isFirewall)
            RefreshFirewallList();
        else if (isBloat && _bloatApps.Count == 0)
            _ = ScanBloatwareAsync();
        else if (isBackups)
            RefreshBackupsList();
    }

    private void SearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshFilteredTweaks();
    private void TweakCheckBox_Click(object sender, RoutedEventArgs e) => UpdateStats();

    private void PresetSafe_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetKind.Safe);
    private void PresetOptimal_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetKind.Optimal);
    private void PresetMax_Click(object sender, RoutedEventArgs e) => ApplyPreset(PresetKind.Maximum);

    private void ApplyPreset(PresetKind preset)
    {
        foreach (var vm in _allTweaks)
        {
            vm.IsSelected = preset switch
            {
                PresetKind.Safe => vm.Definition.InSafePreset,
                PresetKind.Optimal => vm.Definition.InOptimalPreset,
                PresetKind.Maximum => vm.Definition.InMaximumPreset,
                _ => false
            };
        }
        UpdateStats();
        AppendLog($"Выбран пресет «{preset}» ({_allTweaks.Count(t => t.IsSelected)} твиков).");
    }

    private void ClearSelection_Click(object sender, RoutedEventArgs e)
    {
        foreach (var vm in _allTweaks)
            vm.IsSelected = false;
        UpdateStats();
    }

    private async void ScanButton_Click(object sender, RoutedEventArgs e) => await RunScanAsync();

    private async Task ApplySpecificTweaksAsync(List<TweakDefinition> selected)
    {
        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Выберите хотя бы один твик или используйте пресет сверху.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.Any(t => t.RequiresAdmin) && !AdminHelper.IsAdministrator())
        {
            var ask = MessageBox.Show(
                this,
                "Некоторые выбранные твики (службы, политики HKLM, задачи, hosts) требуют прав Администратора.\n\nПерезапустить CleanWin от имени Администратора сейчас?",
                "Требуются права Администратора",
                MessageBoxButton.YesNo,
                MessageBoxImage.Warning);
            if (ask == MessageBoxResult.Yes && AdminHelper.RestartAsAdministrator())
            {
                _forceExit = true;
                Application.Current.Shutdown();
            }
            return;
        }

        SetBusy(true);
        try
        {
            var progress = new Progress<string>(msg => AppendLog(msg));
            var (snapshot, results) = await TweakExecutor.ApplyTweaksAsync(selected, progress);

            int ok = results.Count(r => r.Success);
            int fail = results.Count - ok;
            foreach (var r in results.Where(r => !r.Success))
                AppendLog(r.Message);

            AppendLog($"Применение завершено: успешно {ok}, ошибок {fail}. Снимок: {snapshot?.Id}");
            RefreshBackupsList();
        }
        finally
        {
            SetBusy(false);
        }

        await RunScanAsync();
    }

    private async void ApplyButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = _allTweaks.Where(t => t.IsSelected).Select(t => t.Definition).ToList();
        await ApplySpecificTweaksAsync(selected);
    }

    private async void DisableAuditChannel_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not AuditChannelViewModel vm)
            return;

        var idSet = new HashSet<string>(vm.Item.TweakIds, StringComparer.OrdinalIgnoreCase);
        var defs = _allTweaks.Where(t => idSet.Contains(t.Definition.Id)).Select(t => t.Definition).ToList();
        await ApplySpecificTweaksAsync(defs);
    }

    private async void BlockAllAudit_Click(object sender, RoutedEventArgs e)
    {
        var defs = _allTweaks
            .Where(t => t.Status != TweakStatus.Disabled && t.Status != TweakStatus.NotPresent && t.Definition.InOptimalPreset)
            .Select(t => t.Definition)
            .ToList();
        if (defs.Count == 0)
            defs = _allTweaks.Where(t => t.Definition.InOptimalPreset).Select(t => t.Definition).ToList();

        await ApplySpecificTweaksAsync(defs);
    }

    private async void RevertButton_Click(object sender, RoutedEventArgs e)
    {
        var selected = _allTweaks.Where(t => t.IsSelected).Select(t => t.Definition).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Выберите твики, которые нужно откатить к стандартным настройкам Windows.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        if (selected.Any(t => t.RequiresAdmin) && !AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, "Для отката системных параметров запустите программу от имени Администратора.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SetBusy(true);
        try
        {
            var progress = new Progress<string>(msg => AppendLog(msg));
            var results = await TweakExecutor.RevertTweaksAsync(selected, progress);
            int ok = results.Count(r => r.Success);
            int fail = results.Count - ok;
            foreach (var r in results.Where(r => !r.Success))
                AppendLog(r.Message);

            AppendLog($"Откат завершён: успешно {ok}, ошибок {fail}.");
        }
        finally
        {
            SetBusy(false);
        }

        await RunScanAsync();
    }

    private void ToggleDetails_Click(object sender, RoutedEventArgs e)
    {
        if (sender is Button btn && btn.Tag is TweakViewModel vm)
            vm.IsExpanded = !vm.IsExpanded;
    }

    private async void UpdateOnlineHosts_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not TweakViewModel vm)
            return;

        var hostsAction = vm.Definition.HostsActions.FirstOrDefault(h => !string.IsNullOrEmpty(h.OnlineSourceUrl));
        if (hostsAction is null || string.IsNullOrEmpty(hostsAction.OnlineSourceUrl))
            return;

        if (!AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, "Для записи расширенного списка в hosts требуются права Администратора.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SetBusy(true);
        try
        {
            AppendLog($"Загрузка онлайн-списка доменов ({hostsAction.OnlineSourceUrl})...");
            var domains = await HostsBlockEngine.DownloadBlocklistDomainsAsync(hostsAction.OnlineSourceUrl);
            var snap = BackupManager.CaptureSnapshot([vm.Definition], "Перед обновлением онлайн-списка hosts");
            BackupManager.SaveSnapshot(snap);

            await Task.Run(() =>
            {
                HostsBlockEngine.ApplyBlock(hostsAction.BlockId, domains);
                AdminHelper.FlushDns();
            });

            AppendLog($"Онлайн-список применён: добавлено {domains.Count} доменов в hosts.");
            RefreshBackupsList();
        }
        catch (Exception ex)
        {
            AppendLog($"Не удалось загрузить онлайн-список: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }

        await RunScanAsync();
    }

    private void ElevateButton_Click(object sender, RoutedEventArgs e)
    {
        if (AdminHelper.RestartAsAdministrator())
        {
            _forceExit = true;
            Application.Current.Shutdown();
        }
    }

    // ==================== STARTUP ====================
    private async Task ScanStartupAsync()
    {
        SetBusy(true);
        try
        {
            AppendLog("Сканирование автозагрузки и скрытых задач планировщика...");
            var items = await StartupEngine.ScanAllAsync();
            _allStartupItems.Clear();
            _allStartupItems.AddRange(items);
            RefreshStartupFilter();
            AppendLog($"Найдено элементов автозапуска и задач: {items.Count} (включено: {items.Count(i => i.IsEnabled)}).");
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка сканирования автозагрузки: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void RefreshStartupFilter()
    {
        if (StartupSearchPlaceholder is not null)
            StartupSearchPlaceholder.Visibility = string.IsNullOrEmpty(StartupSearchBox?.Text) ? Visibility.Visible : Visibility.Collapsed;

        var query = StartupSearchBox?.Text?.Trim() ?? string.Empty;
        bool onlyEnabled = StartupOnlyEnabledCheck?.IsChecked == true;

        _visibleStartupItems.Clear();
        foreach (var item in _allStartupItems)
        {
            if (onlyEnabled && !item.IsEnabled) continue;
            if (!string.IsNullOrEmpty(query) &&
                !item.Name.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !item.Command.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !item.Hint.Contains(query, StringComparison.OrdinalIgnoreCase))
            {
                continue;
            }
            _visibleStartupItems.Add(new StartupItemViewModel { Item = item });
        }
    }

    private async void ScanStartup_Click(object sender, RoutedEventArgs e) => await ScanStartupAsync();
    private void StartupSearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshStartupFilter();
    private void StartupFilter_Changed(object sender, RoutedEventArgs e) => RefreshStartupFilter();

    private void OpenStartupFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not StartupItemViewModel vm)
            return;

        var path = !string.IsNullOrEmpty(vm.Item.ExecutablePath) ? vm.Item.ExecutablePath : vm.Item.Command;
        if (!BackgroundProcessEngine.RevealInExplorer(path))
            AppendLog($"Не удалось открыть папку для «{vm.Item.Name}».");
    }

    private void CheckStartupVirusTotal_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not StartupItemViewModel vm)
            return;

        var (_, _, msg) = SignatureEngine.OpenVirusTotalForFile(vm.Item.ExecutablePath);
        AppendLog(msg);
    }

    private void ToggleStartupItem_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not StartupItemViewModel vm)
            return;

        if (vm.Item.RequiresAdmin && !AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, $"Для изменения «{vm.Item.Name}» ({vm.Item.SourceLabel}) требуются права Администратора.",
                "CleanWin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        try
        {
            bool nextState = !vm.Item.IsEnabled;
            StartupEngine.SetEnabled(vm.Item, nextState);
            if (nextState)
                _config.KnownStartupIds.Add(vm.Item.Id);
            UserConfigStore.Save(_config);

            AppendLog(nextState
                ? $"Автозапуск включён: {vm.Item.Name}"
                : $"Автозапуск отключён: {vm.Item.Name}");
            RefreshStartupFilter();
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка изменения автозапуска ({vm.Item.Name}): {ex.Message}");
        }
    }

    // ==================== BACKGROUND PROCESSES ====================
    private async Task ScanProcessesAsync()
    {
        SetBusy(true);
        try
        {
            AppendLog("Сканирование фоновых процессов и активных TCP-соединений...");
            var groups = await BackgroundProcessEngine.ScanAsync();
            _allProcessGroups.Clear();
            _allProcessGroups.AddRange(groups);
            RefreshProcessFilter();
            AppendLog($"Просканировано приложений: {groups.Count} (скрытых в фоне: {groups.Count(g => !g.IsProtectedSystem && !g.HasVisibleWindow)}).");

            var ips = groups
                .Where(g => g.ActiveTcpConnections > 0)
                .SelectMany(g => DnsResolveEngine.ExtractIpsFromSummary(g.RemoteEndpointsSummary))
                .Distinct()
                .ToList();
            if (ips.Count > 0)
            {
                _ = Task.Run(async () =>
                {
                    await DnsResolveEngine.ResolveIpsAsync(ips).ConfigureAwait(false);
                    Dispatcher.Invoke(() =>
                    {
                        foreach (var vm in _visibleProcessGroups)
                            vm.NotifyNetworkUpdated();
                    });
                });
            }
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка сканирования процессов: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void RefreshProcessFilter()
    {
        if (ProcessSearchPlaceholder is not null)
            ProcessSearchPlaceholder.Visibility = string.IsNullOrEmpty(ProcessSearchBox?.Text) ? Visibility.Visible : Visibility.Collapsed;

        var hiddenGroups = _allProcessGroups.Where(g => !g.IsProtectedSystem && !g.HasVisibleWindow).ToList();
        double hiddenRamMb = hiddenGroups.Sum(g => g.MemoryMb);
        double totalSysMb = BackgroundProcessEngine.GetTotalPhysicalMemoryMb();
        int hiddenWithNet = hiddenGroups.Count(g => g.ActiveTcpConnections > 0);
        int hiddenUnsigned = hiddenGroups.Count(g => g.Signature.Status is SignatureStatus.Unsigned or SignatureStatus.Invalid);

        if (ProcRamSummaryTitle is not null && ProcRamSummaryDetail is not null && ProcRamBar is not null)
        {
            double hiddenGb = hiddenRamMb / 1024.0;
            ProcRamSummaryTitle.Text = $"Скрытые фоновые программы занимают: {hiddenRamMb:0.#} МБ ({hiddenGb:0.##} ГБ)";
            if (totalSysMb > 0)
            {
                double pct = Math.Min(100.0, 100.0 * hiddenRamMb / totalSysMb);
                ProcRamSummaryDetail.Text = $"{pct:0.#}% от {totalSysMb / 1024.0:0.#} ГБ ОЗУ  •  Скрытых: {hiddenGroups.Count}  •  С сетью: {hiddenWithNet}  •  Без подписи: {hiddenUnsigned}";
                ProcRamBar.Value = pct;
            }
            else
            {
                ProcRamSummaryDetail.Text = $"Скрытых: {hiddenGroups.Count}  •  С сетью: {hiddenWithNet}  •  Без подписи: {hiddenUnsigned}";
            }
        }

        var query = ProcessSearchBox?.Text?.Trim() ?? string.Empty;
        bool onlyHidden = ProcOnlyHiddenCheck?.IsChecked == true;
        bool onlyNet = ProcOnlyNetworkCheck?.IsChecked == true;
        bool onlyUnsigned = ProcOnlyUnsignedCheck?.IsChecked == true;
        bool hideTrusted = ProcHideTrustedCheck?.IsChecked == true;

        var filtered = _allProcessGroups.Where(g =>
        {
            if (onlyHidden && (g.IsProtectedSystem || g.HasVisibleWindow)) return false;
            if (onlyNet && g.ActiveTcpConnections == 0) return false;
            if (onlyUnsigned && g.Signature.Status != SignatureStatus.Unsigned && g.Signature.Status != SignatureStatus.Invalid) return false;
            if (hideTrusted && UserConfigStore.IsTrusted(_config, g.ExecutablePath, g.ProcessName)) return false;

            if (!string.IsNullOrEmpty(query) &&
                !g.DisplayName.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !g.ProcessName.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !g.WhatIsThis.Contains(query, StringComparison.OrdinalIgnoreCase) &&
                !(g.ExecutablePath?.Contains(query, StringComparison.OrdinalIgnoreCase) ?? false))
            {
                return false;
            }
            return true;
        });

        IEnumerable<BackgroundAppGroup> sorted = _processSortMode switch
        {
            "net" => filtered.OrderByDescending(g => g.ActiveTcpConnections).ThenByDescending(g => g.MemoryMb),
            "name" => filtered.OrderBy(g => g.DisplayName, StringComparer.OrdinalIgnoreCase),
            _ => filtered.OrderByDescending(g => g.MemoryMb).ThenByDescending(g => g.ActiveTcpConnections)
        };

        _visibleProcessGroups.Clear();
        foreach (var g in sorted)
        {
            _visibleProcessGroups.Add(new ProcessGroupViewModel
            {
                Group = g,
                IsTrusted = UserConfigStore.IsTrusted(_config, g.ExecutablePath, g.ProcessName)
            });
        }
    }

    private async void ScanProcesses_Click(object sender, RoutedEventArgs e) => await ScanProcessesAsync();
    private void ProcessSearchBox_TextChanged(object sender, TextChangedEventArgs e) => RefreshProcessFilter();
    private void ProcessFilter_Changed(object sender, RoutedEventArgs e) => RefreshProcessFilter();
    private void SortProcessesRam_Click(object sender, RoutedEventArgs e) { _processSortMode = "ram"; RefreshProcessFilter(); }
    private void SortProcessesNet_Click(object sender, RoutedEventArgs e) { _processSortMode = "net"; RefreshProcessFilter(); }
    private void SortProcessesName_Click(object sender, RoutedEventArgs e) { _processSortMode = "name"; RefreshProcessFilter(); }

    private void ToggleTrustProcess_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ProcessGroupViewModel vm)
            return;

        var key = UserConfigStore.GetTrustKey(vm.Group.ExecutablePath, vm.Group.ProcessName);
        bool next = !vm.IsTrusted;
        UserConfigStore.SetTrusted(_config, key, next);
        UserConfigStore.Save(_config);
        vm.IsTrusted = next;

        AppendLog(next
            ? $"Добавлено в «Свои программы»: {vm.Group.DisplayName}"
            : $"Удалено из «Свои программы»: {vm.Group.DisplayName}");

        if (ProcHideTrustedCheck?.IsChecked == true && next)
            RefreshProcessFilter();
    }

    private void CheckProcessVirusTotal_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ProcessGroupViewModel vm)
            return;

        var (_, _, msg) = SignatureEngine.OpenVirusTotalForFile(vm.Group.ExecutablePath);
        AppendLog(msg);
    }

    private void OpenProcessFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ProcessGroupViewModel vm)
            return;

        if (!BackgroundProcessEngine.RevealInExplorer(vm.Group.ExecutablePath))
            AppendLog($"Не удалось открыть расположение файла для «{vm.Group.DisplayName}».");
    }

    private async void KillProcessGroup_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ProcessGroupViewModel vm)
            return;

        var confirm = MessageBox.Show(
            this,
            $"Завершить все процессы «{vm.Group.DisplayName}» ({vm.Group.InstanceCount} шт.)?",
            "Завершение фонового приложения",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        var (killed, errors) = BackgroundProcessEngine.KillGroup(vm.Group);
        AppendLog($"Завершено процессов «{vm.Group.DisplayName}»: {killed}.");
        foreach (var err in errors)
            AppendLog("  " + err);

        await ScanProcessesAsync();
    }

    private async void ToggleFirewallBlock_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not ProcessGroupViewModel vm || string.IsNullOrEmpty(vm.Group.ExecutablePath))
            return;

        if (!AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, "Для блокировки доступа в интернет через Windows Firewall требуются права Администратора.",
                "CleanWin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SetBusy(true);
        try
        {
            bool block = !vm.Group.IsFirewallBlocked;
            var (ok, msg) = await BackgroundProcessEngine.SetFirewallBlockAsync(vm.Group.ExecutablePath, vm.Group.DisplayName, block);
            AppendLog(msg);
            if (ok)
                vm.Group.IsFirewallBlocked = block;
        }
        finally
        {
            SetBusy(false);
        }

        await ScanProcessesAsync();
    }

    // ==================== FIREWALL MANAGER ====================
    private void RefreshFirewallList()
    {
        _firewallRules.Clear();
        foreach (var rule in FirewallManager.ListCleanWinRules())
            _firewallRules.Add(rule);
    }

    private void RefreshFirewall_Click(object sender, RoutedEventArgs e)
    {
        RefreshFirewallList();
        AppendLog($"Обновлён список блокировок Firewall ({_firewallRules.Count} правил).");
    }

    private async void BlockCustomExe_Click(object sender, RoutedEventArgs e)
    {
        if (!AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, "Для добавления правила Windows Firewall требуются права Администратора.",
                "CleanWin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var dlg = new OpenFileDialog
        {
            Title = "Выберите .exe файл для блокировки выхода в интернет",
            Filter = "Исполняемые файлы (*.exe)|*.exe"
        };
        if (dlg.ShowDialog(this) != true)
            return;

        var name = Path.GetFileNameWithoutExtension(dlg.FileName);
        var (_, msg) = await FirewallManager.AddBlockRuleAsync(dlg.FileName, name);
        AppendLog(msg);
        RefreshFirewallList();
    }

    private void OpenFirewallExeFolder_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not FirewallRuleItem item)
            return;
        BackgroundProcessEngine.RevealInExplorer(item.ExecutablePath);
    }

    private async void RemoveFirewallRule_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not FirewallRuleItem item)
            return;

        if (!AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, "Для удаления правила Windows Firewall требуются права Администратора.",
                "CleanWin", MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        var (_, msg) = await FirewallManager.RemoveRuleByNameAsync(item.RuleName);
        AppendLog(msg);
        RefreshFirewallList();
    }

    // ==================== BLOATWARE ====================
    private async Task ScanBloatwareAsync()
    {
        SetBusy(true);
        try
        {
            AppendLog("Сканирование установленных UWP-приложений...");
            var items = await BloatwareEngine.ScanInstalledAsync();
            _bloatApps.Clear();
            foreach (var item in items.OrderByDescending(i => i.IsInstalled).ThenBy(i => i.DisplayName))
                _bloatApps.Add(item);
            AppendLog($"Найдено установленных приложений из каталога: {items.Count(i => i.IsInstalled)}.");
        }
        catch (Exception ex)
        {
            AppendLog($"Ошибка сканирования приложений: {ex.Message}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void ScanBloat_Click(object sender, RoutedEventArgs e) => await ScanBloatwareAsync();

    private async void RemoveBloat_Click(object sender, RoutedEventArgs e)
    {
        var selected = _bloatApps.Where(a => a.IsSelected && a.IsInstalled).ToList();
        if (selected.Count == 0)
        {
            MessageBox.Show(this, "Отметьте установленные приложения для удаления.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Information);
            return;
        }

        var confirm = MessageBox.Show(
            this,
            $"Удалить выбранные приложения ({selected.Count} шт.)?",
            "Подтверждение удаления",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        SetBusy(true);
        try
        {
            foreach (var app in selected)
            {
                var (ok, msg) = await BloatwareEngine.RemovePackageAsync(app);
                AppendLog(msg);
                if (ok) app.IsSelected = false;
            }
        }
        finally
        {
            SetBusy(false);
        }

        await ScanBloatwareAsync();
    }

    // ==================== BACKUPS ====================
    private void RefreshBackupsList()
    {
        _backups.Clear();
        foreach (var snap in BackupManager.ListSnapshots())
            _backups.Add(new BackupItemViewModel { Snapshot = snap });
    }

    private async void CreateManualBackup_Click(object sender, RoutedEventArgs e)
    {
        SetBusy(true);
        try
        {
            var defs = _allTweaks.Select(t => t.Definition).ToList();
            var snap = await Task.Run(() =>
            {
                var s = BackupManager.CaptureSnapshot(defs, "Ручная резервная копия (все твики)");
                BackupManager.SaveSnapshot(s);
                return s;
            });
            RefreshBackupsList();
            AppendLog($"Создана ручная резервная копия: {snap.Id}");
        }
        finally
        {
            SetBusy(false);
        }
    }

    private async void RestoreSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not BackupItemViewModel vm)
            return;

        var confirm = MessageBox.Show(
            this,
            $"Восстановить настройки из снимка «{vm.Label}» ({vm.Snapshot.CreatedAtUtc.ToLocalTime():dd.MM.yyyy HH:mm})?",
            "Восстановление из резервной копии",
            MessageBoxButton.YesNo,
            MessageBoxImage.Question);
        if (confirm != MessageBoxResult.Yes)
            return;

        SetBusy(true);
        try
        {
            var errors = await Task.Run(() => BackupManager.RestoreSnapshot(vm.Snapshot));
            if (errors.Count == 0)
                AppendLog($"Снимок {vm.Snapshot.Id} успешно восстановлен.");
            else
            {
                AppendLog($"Снимок {vm.Snapshot.Id} восстановлен с предупреждениями ({errors.Count}):");
                foreach (var err in errors)
                    AppendLog("  " + err);
            }
        }
        finally
        {
            SetBusy(false);
        }

        await RunScanAsync();
    }

    private void DeleteSnapshot_Click(object sender, RoutedEventArgs e)
    {
        if (sender is not Button btn || btn.Tag is not BackupItemViewModel vm)
            return;

        BackupManager.DeleteSnapshot(vm.Snapshot.Id);
        RefreshBackupsList();
        AppendLog($"Резервная копия {vm.Snapshot.Id} удалена.");
    }

    private async void CreateRestorePoint_Click(object sender, RoutedEventArgs e)
    {
        if (!AdminHelper.IsAdministrator())
        {
            MessageBox.Show(this, "Создание точки восстановления Windows требует прав Администратора.", "CleanWin",
                MessageBoxButton.OK, MessageBoxImage.Warning);
            return;
        }

        SetBusy(true);
        try
        {
            AppendLog("Создание точки восстановления Windows...");
            var (ok, msg) = await BackupManager.CreateSystemRestorePointAsync("CleanWin Restore Point");
            AppendLog(msg);
            MessageBox.Show(this, msg, "Точка восстановления",
                MessageBoxButton.OK, ok ? MessageBoxImage.Information : MessageBoxImage.Warning);
        }
        finally
        {
            SetBusy(false);
        }
    }

    private void OpenBackupsFolder_Click(object sender, RoutedEventArgs e)
    {
        Directory.CreateDirectory(BackupManager.DefaultBackupDirectory);
        Process.Start(new ProcessStartInfo
        {
            FileName = BackupManager.DefaultBackupDirectory,
            UseShellExecute = true
        });
    }
}
