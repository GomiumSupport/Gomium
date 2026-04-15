using System;
using System.Diagnostics;
using System.Runtime;
using System.Windows;
using System.Windows.Media;
using System.Windows.Threading;

namespace GomiumBrowser.UI.Dialogs
{
    public partial class MemoryManagerDialog : Window
    {
        private readonly DispatcherTimer _timer;
        private long _peakMb = 0;

        public MemoryManagerDialog()
        {
            InitializeComponent();
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, __) => UpdateStats();
            Closed += (_, __) => _timer.Stop();
        }

        private void Window_Loaded(object s, RoutedEventArgs e)
        {
            // Apply theme resources
            try
            {
                foreach (var key in Application.Current.Resources.Keys)
                    if (!Resources.Contains(key))
                        Resources.Add(key, Application.Current.Resources[key]);
            }
            catch { }

            UpdateStats();
            _timer.Start();
        }

        private void UpdateStats()
        {
            try
            {
                var proc = Process.GetCurrentProcess();
                var mb   = proc.WorkingSet64 / 1024 / 1024;
                var peak = proc.PeakWorkingSet64 / 1024 / 1024;
                if (mb > _peakMb) _peakMb = mb;

                var tabCount = 0;
                if (Application.Current.MainWindow is MainWindow mw)
                    tabCount = mw.TabCount;

                RamValueLabel.Text   = FormatMb(mb);
                WorkingSetLabel.Text = FormatMb(mb);
                PeakLabel.Text       = FormatMb(peak);
                TabCountLabel.Text   = tabCount.ToString();

                // Progress bar width — max 400px = 2GB
                var totalWidth = RamProgressBar.Parent is System.Windows.Controls.Border parent
                    ? parent.ActualWidth - 0 : 370;
                RamProgressBar.Width = Math.Max(4, Math.Min(totalWidth, mb / 2000.0 * totalWidth));

                // Color based on usage
                Color c1, c2;
                if (mb < 400) { c1 = Color.FromRgb(0x34, 0xA8, 0x53); c2 = Color.FromRgb(0x1A, 0x73, 0xE8); }
                else if (mb < 900) { c1 = Color.FromRgb(0xFB, 0xBC, 0x05); c2 = Color.FromRgb(0xFF, 0x6D, 0x00); }
                else { c1 = Color.FromRgb(0xEA, 0x43, 0x35); c2 = Color.FromRgb(0xC6, 0x28, 0x28); }

                RamGrad1.Color = c1;
                RamGrad2.Color = c2;
                RamValueLabel.Foreground = new SolidColorBrush(c1);

                TipLabel.Text = mb < 400
                    ? "Memory usage is healthy."
                    : mb < 900
                        ? "Memory usage is moderate. Consider closing unused tabs."
                        : "Memory usage is high! Click 'Free Memory' to release cache.";
            }
            catch { }
        }

        private static string FormatMb(long mb)
            => mb >= 1024 ? $"{mb / 1024.0:F1} GB" : $"{mb} MB";

        private void FreeMemory_Click(object s, RoutedEventArgs e)
        {
            FreeBtn.Content = "Freeing...";
            FreeBtn.IsEnabled = false;

            // Force GC + compact LOH
            GCSettings.LargeObjectHeapCompactionMode = GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);

            // Trim working set
            try
            {
                var proc = Process.GetCurrentProcess();
                NativeMethods.EmptyWorkingSet(proc.Handle);
            }
            catch { }

            UpdateStats();
            FreeBtn.Content  = "Free Memory";
            FreeBtn.IsEnabled = true;
        }

        private void Close_Click(object s, RoutedEventArgs e) => Close();
    }

    internal static class NativeMethods
    {
        [System.Runtime.InteropServices.DllImport("psapi.dll")]
        internal static extern bool EmptyWorkingSet(IntPtr hProcess);
    }
}
