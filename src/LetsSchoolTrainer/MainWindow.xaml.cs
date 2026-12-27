using System.IO;
using System.Runtime.InteropServices;
using System.Windows;
using System.Windows.Interop;
using System.Windows.Media;
using System.Windows.Threading;
using LetsSchoolTrainer.Services;
using LetsSchoolTrainer.ViewModels;
using Microsoft.Win32;

namespace LetsSchoolTrainer;

public partial class MainWindow : Window
{
    private static readonly string LanguageFile = Path.Combine(
        Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), "LetsSchool Trainer", "language.txt");

    private static readonly (string Key, string En, string Id)[] Words =
    [
        ("Install", "Install", "Pasang"), ("School", "School", "Sekolah"), ("Teacher", "Teacher", "Guru"),
        ("Staff", "Staff", "Staf"), ("Run", "Run", "Jalankan"), ("Apply", "Apply", "Terapkan"),
        ("Furniture", "Unlock all furniture", "Buka semua furnitur"), ("Ground", "Clean invalid ground", "Bersihkan lantai rusak"),
        ("Knowledge", "Knowledge by category", "Poin per kategori"), ("Arts", "Arts", "Seni"), ("Science", "Science", "Sains"),
        ("Culture", "Culture", "Budaya"), ("Sports", "Sports", "Olahraga"), ("Teaching", "Teaching", "Mengajar"),
        ("Research", "Research", "Riset"), ("Managing", "Managing", "Mengelola"), ("Cultivating", "Cultivating", "Membina"),
        ("Blank", "Blank boxes stay unchanged.", "Kotak kosong tidak diubah."), ("Role", "Role", "Peran"), ("Skill", "Skill value", "Nilai keahlian"),
    ];

    private static readonly (string En, string Id)[] Rows =
    [
        ("School funds", "Uang sekolah"), ("All knowledge points", "Semua poin pengetahuan"),
        ("All teacher stats", "Semua stat guru"), ("Club strength", "Kekuatan klub"),
        ("Staff mutation", "Mutasi staf"), ("Support capability", "Kemampuan pendukung"),
    ];

    private readonly MainViewModel _viewModel = new();
    private readonly DispatcherTimer _timer = new() { Interval = TimeSpan.FromSeconds(2) };
    private bool _english = true;

    public MainWindow()
    {
        InitializeComponent();
        DataContext = _viewModel;
        ApplyTheme();
        try { _english = !File.Exists(LanguageFile) || File.ReadAllText(LanguageFile).Trim() != "id"; }
        catch (Exception) { }
        ApplyLanguage();
        Height = Math.Min(Height, SystemParameters.WorkArea.Height);
        _timer.Tick += (_, _) => ShowGameState();
        _timer.Start();
    }

    private void ApplyLanguage()
    {
        foreach (var word in Words) Resources[word.Key] = _english ? word.En : word.Id;
        for (int i = 0; i < Rows.Length && i < _viewModel.GlobalRows.Length; i++)
            _viewModel.GlobalRows[i].Label = _english ? Rows[i].En : Rows[i].Id;
        IdButton.SetResourceReference(BackgroundProperty, _english ? "Muted" : "Accent");
        EnButton.SetResourceReference(BackgroundProperty, _english ? "Accent" : "Muted");
        ShowGameState();
    }

    private void ShowGameState() =>
        GameState.Text = Installer.IsGameRunning()
            ? (_english ? "● Game running" : "● Game berjalan")
            : (_english ? "○ Game not running" : "○ Game belum berjalan");

    private void SetLanguage(bool english)
    {
        _english = english;
        ApplyLanguage();
        try
        {
            Directory.CreateDirectory(Path.GetDirectoryName(LanguageFile)!);
            File.WriteAllText(LanguageFile, english ? "en" : "id");
        }
        catch (Exception) { }
    }

    private static void ApplyTheme()
    {
        object? value = Registry.GetValue(
            @"HKEY_CURRENT_USER\Software\Microsoft\Windows\CurrentVersion\Themes\Personalize", "AppsUseLightTheme", 1);
        bool dark = value is int light && light == 0;
        Set("Bg", dark ? "#262624" : "#FFFFFF");
        Set("Surface", dark ? "#30302E" : "#F5F4F1");
        Set("Text", dark ? "#F5F4EF" : "#1F1E1D");
        Set("Muted", dark ? "#A6A39A" : "#73726C");
        Set("Line", dark ? "#55534D" : "#D8D6CF");
    }

    private static void Set(string key, string color) =>
        Application.Current.Resources[key] = new SolidColorBrush((Color)ColorConverter.ConvertFromString(color));

    [DllImport("dwmapi.dll")]
    private static extern int DwmSetWindowAttribute(IntPtr window, int attribute, ref int value, int size);

    protected override void OnSourceInitialized(EventArgs e)
    {
        base.OnSourceInitialized(e);
        IntPtr handle = new WindowInteropHelper(this).Handle;
        int round = 2;
        DwmSetWindowAttribute(handle, 33, ref round, sizeof(int));
        HwndSource.FromHwnd(handle)?.AddHook((IntPtr _, int message, IntPtr _, IntPtr _, ref bool _) =>
        {
            if (message == 0x001A) ApplyTheme();
            return IntPtr.Zero;
        });
    }

    private void OnTeachersOpened(object? sender, EventArgs e)
    {
        if (_viewModel.Teachers.Count == 0) _viewModel.LoadTeachersCommand.Execute(null);
    }

    private void OnStaffOpened(object? sender, EventArgs e)
    {
        if (_viewModel.Staff.Count == 0) _viewModel.LoadStaffCommand.Execute(null);
    }

    private void OnIndonesian(object sender, RoutedEventArgs e) => SetLanguage(false);
    private void OnEnglish(object sender, RoutedEventArgs e) => SetLanguage(true);
    private void OnMinimize(object sender, RoutedEventArgs e) => WindowState = WindowState.Minimized;
    private void OnCloseClick(object sender, RoutedEventArgs e) => Close();
}