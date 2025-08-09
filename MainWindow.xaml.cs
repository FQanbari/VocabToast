using System;
using System.IO;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Input;
using System.Windows.Threading;
using VocabToast.Core.Models;
using VocabToast.Core.Services;
using VocabToast.Infra.State;
using VocabToast.Infra.Vocab;


namespace VocabToast
{
    public partial class MainWindow : Window
    {
        private readonly DispatcherTimer _intervalTimer = new();
        private TimeSpan _popupEvery = TimeSpan.FromMinutes(10);
        private TimeSpan _showDuration = TimeSpan.FromSeconds(8);

        private ReviewService _review = null!;
        private WordCard? _current;
        private string _excelPath = null!;
        private FileSystemWatcher? _watcher;

        public MainWindow()
        {
            InitializeComponent();
            InitializeApp();
            Hide(); // پنجره‌ی کنترل مخفی؛ فقط toast نمایش داده شود

            // اولی را فوراً نشان بده
            ShowNextToast();

            // شروع تایمر دوره‌ای
            _intervalTimer.Interval = _popupEvery;
            _intervalTimer.Tick += (_, __) => ShowNextToast();
            _intervalTimer.Start();

            // شورت‌کات‌ها
            InputBindings.Add(new InputBinding(new RelayCommand(_ => MarkCurrentAsRead()), new KeyGesture(Key.R, ModifierKeys.Alt)));
            InputBindings.Add(new InputBinding(new RelayCommand(_ => SnoozeCurrent()), new KeyGesture(Key.S, ModifierKeys.Alt)));
        }

        private void InitializeApp()
        {
            _excelPath = Path.Combine(AppDomain.CurrentDomain.BaseDirectory, "vocab.xlsx");
            var statePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VocabToast", "state.json");

            var vocab = new ExcelVocabSource(_excelPath);
            var store = new JsonStateStore(statePath);
            _review = new ReviewService(vocab, store, TimeSpan.FromMinutes(10));
            _current = _review.GetNext();

            // Watch Excel for updates
            SetupWatcher();
        }

        private void SetupWatcher()
        {
            try
            {
                var dir = Path.GetDirectoryName(_excelPath)!;
                var file = Path.GetFileName(_excelPath);
                _watcher = new FileSystemWatcher(dir, file)
                {
                    NotifyFilter = NotifyFilters.LastWrite | NotifyFilters.Size | NotifyFilters.FileName,
                    EnableRaisingEvents = true
                };
                _watcher.Changed += (_, __) => Dispatcher.Invoke(() => ReloadExcel());
                _watcher.Renamed += (_, __) => Dispatcher.Invoke(() => ReloadExcel());
            }
            catch { /* optional */ }
        }

        private void ReloadExcel()
        {
            try
            {
                var vocab = new ExcelVocabSource(_excelPath);
                // Recreate service but keep state store
                var statePath = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "VocabToast", "state.json");
                var store = new JsonStateStore(statePath);
                _review = new ReviewService(vocab, store, TimeSpan.FromMinutes(10));
                _current = _review.GetNext();
            }
            catch { /* ignore parse errors transiently */ }
        }

        public void ShowNextToast(bool repeatCurrent = false)
        {
            // pick current card: keep same when snoozed (repeatCurrent=true), otherwise get next due
            if (_current == null || !repeatCurrent)
                _current = _review.GetNext();
            if (_current == null) return; // no data

            var toast = new ToastWindow(
                _current!,
                _showDuration,
                () => { _review.MarkRead(_current!); _current = _review.GetNext(); },
                () => { _review.SeenOnly(_current!); _current = _review.GetNext(); },
                () => TimeSpan.FromMinutes(30)
            )
            {
                ShowActivated = false
            };

            // don't set Owner to a hidden MainWindow to avoid InvalidOperationException
            toast.Show();
        }


        // Capture which minimal button was clicked without editing ToastWindow.cs
        private void OnToastButtonClick(object sender, RoutedEventArgs e)
        {
            if (e.OriginalSource is not Button btn) return;
            var content = btn.Content?.ToString()?.Trim() ?? string.Empty;

            switch (content)
            {
                case "Mark as read":
                    MarkCurrentAsRead();
                    break;
                case "Snooze":
                    SnoozeCurrent();
                    break;
                case "Next":
                    SeenOnlyAndNext();
                    break;
                case "Dismiss":
                    // treat as SeenOnly
                    SeenOnlyAndNext();
                    break;
            }

            // Close the toast window that raised the event
            if (btn.TemplatedParent is FrameworkElement fe)
                Window.GetWindow(fe)?.Close();
            else
                Window.GetWindow(btn)?.Close();
        }

        private void MarkCurrentAsRead()
        {
            if (_current == null) return;
            _review.MarkRead(_current);
            _current = _review.GetNext();
        }

        private void SnoozeCurrent()
        {
            if (_current == null) return;
            _review.Snooze(_current, TimeSpan.FromMinutes(30));
            _current = _review.GetNext();
        }

        private void SeenOnlyAndNext()
        {
            if (_current == null) return;
            _review.SeenOnly(_current);
            _current = _review.GetNext();
        }

        private void ApplyBtn_Click(object sender, RoutedEventArgs e)
        {
            if (int.TryParse(IntervalMinutes.Text, out var m) && m > 0)
                _popupEvery = TimeSpan.FromMinutes(m);
            if (int.TryParse(DurationSeconds.Text, out var s) && s > 0)
                _showDuration = TimeSpan.FromSeconds(s);
            _intervalTimer.Interval = _popupEvery;
        }

        private void ShowNowBtn_Click(object sender, RoutedEventArgs e)
        {
            ShowNextToast();
        }
    }

    public class RelayCommand : ICommand
    {
        private readonly Action<object?> _execute; private readonly Predicate<object?>? _can;
        public RelayCommand(Action<object?> exec, Predicate<object?>? can = null) { _execute = exec; _can = can; }
        public bool CanExecute(object? p) => _can?.Invoke(p) ?? true; public void Execute(object? p) => _execute(p);
        public event EventHandler? CanExecuteChanged { add { } remove { } }
    }
}
