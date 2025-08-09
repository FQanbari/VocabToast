using System;
using System.Windows;
using System.Windows.Threading;
using VocabToast.Core.Models;

namespace VocabToast
{
    public partial class ToastWindow : Window
    {
        private readonly Action _onRead;
        private readonly Action _onNext;
        private readonly Func<TimeSpan> _getSnooze;
        private readonly DispatcherTimer _timer = new();
        private readonly DispatcherTimer _progressTimer = new();
        private readonly TimeSpan _showDuration;

        private DateTime _started;

        public ToastWindow(WordCard card, TimeSpan showDuration,
                           Action onRead, Action onNext, Func<TimeSpan> getSnooze)
        {
            InitializeComponent();
            DataContext = card;
            _onRead = onRead;
            _onNext = onNext;
            _getSnooze = getSnooze;
            _showDuration = showDuration;

            _timer.Interval = showDuration;
            _timer.Tick += (_, __) => Close();

            _progressTimer.Interval = TimeSpan.FromMilliseconds(50);
            _progressTimer.Tick += (_, __) =>
            {
                var p = Math.Clamp((DateTime.Now - _started).TotalMilliseconds / _showDuration.TotalMilliseconds, 0, 1);
                //TimeoutBar.Value = p * 100;
            };
        }

        private void Window_Loaded(object sender, RoutedEventArgs e)
        {
            // place bottom-right of work area
            var wa = SystemParameters.WorkArea;
            Left = wa.Right - Width - 16;
            Top = wa.Bottom - Height - 16;

            _started = DateTime.Now;
            _timer.Start();
            _progressTimer.Start();
        }

        private void MarkAsRead_Click(object sender, RoutedEventArgs e)
        {
            _onRead?.Invoke();
            Close();
        }

        private void Next_Click(object sender, RoutedEventArgs e)
        {
            _onNext?.Invoke();
            Close();
        }

        private async void Snooze_Click(object sender, RoutedEventArgs e)
        {
            var delay = _getSnooze?.Invoke() ?? TimeSpan.FromMinutes(1);
            Close();
            await System.Threading.Tasks.Task.Delay(delay);
            (Application.Current.MainWindow as MainWindow)?.ShowNextToast(repeatCurrent: true);
        }

        protected override void OnClosed(EventArgs e)
        {
            _timer.Stop();
            _progressTimer.Stop();
            base.OnClosed(e);
        }
    }
}
