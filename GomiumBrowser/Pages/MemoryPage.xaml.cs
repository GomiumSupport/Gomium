using System;
using System.Diagnostics;
using System.Runtime;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Threading;

namespace GomiumBrowser.Pages
{
    public partial class MemoryPage : Page
    {
        private DispatcherTimer? _timer;
        private long _peakMb = 0;

        public MemoryPage() { InitializeComponent(); }

        private void Page_Loaded(object s, RoutedEventArgs e)
        {
            _timer = new DispatcherTimer { Interval = TimeSpan.FromSeconds(1) };
            _timer.Tick += (_, __) => Update();
            _timer.Start();
            Unloaded += (_, __) => _timer.Stop();
            Update();
        }

        private void Update()
        {
            try
            {
                var proc   = Process.GetCurrentProcess();
                var mb     = proc.WorkingSet64 / 1024 / 1024;
                var peakMb = proc.PeakWorkingSet64 / 1024 / 1024;
                if (mb > _peakMb) _peakMb = mb;

                var tabCount = Application.Current.MainWindow is UI.MainWindow mw
                    ? mw.TabCount : 0;

                RamLabel.Text    = Format(mb);
                WorkingLabel.Text = Format(mb);
                PeakLabel.Text   = Format(peakMb);
                TabsLabel.Text   = tabCount.ToString();
                SubLabel.Text    = $"Updated {DateTime.Now:HH:mm:ss}";
                RamPeakLabel.Text = $"Peak: {Format(_peakMb)}";

                // Color
                Color c1, c2;
                string tip;
                if (mb < 400)
                {
                    c1 = Color.FromRgb(0x34, 0xA8, 0x53);
                    c2 = Color.FromRgb(0x1A, 0x73, 0xE8);
                    tip = "Memory usage is healthy ✓";
                }
                else if (mb < 900)
                {
                    c1 = Color.FromRgb(0xFB, 0xBC, 0x05);
                    c2 = Color.FromRgb(0xFF, 0x6D, 0x00);
                    tip = "Moderate usage — consider closing unused tabs";
                }
                else
                {
                    c1 = Color.FromRgb(0xEA, 0x43, 0x35);
                    c2 = Color.FromRgb(0xC6, 0x28, 0x28);
                    tip = "High memory usage! Click 'Free Memory' to release cache";
                }

                RamG1.Color = c1;
                RamG2.Color = c2;
                RamLabel.Foreground = new SolidColorBrush(c1);
                RamTipLabel.Text = tip;

                // Scale bar to track width
                RamTrack.UpdateLayout();
                var trackW = RamTrack.ActualWidth;
                if (trackW > 0)
                    RamFill.Width = Math.Max(0, Math.Min(trackW, mb / 2000.0 * trackW));
            }
            catch { }
        }

        private static string Format(long mb)
            => mb >= 1024 ? $"{mb / 1024.0:F1} GB" : $"{mb} MB";

        private void FreeMemory_Click(object s, RoutedEventArgs e)
        {
            FreeBtn.Content   = "Freeing...";
            FreeBtn.IsEnabled = false;

            GCSettings.LargeObjectHeapCompactionMode =
                GCLargeObjectHeapCompactionMode.CompactOnce;
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);
            GC.WaitForPendingFinalizers();
            GC.Collect(GC.MaxGeneration, GCCollectionMode.Forced, true, true);

            try
            {
                var h = Process.GetCurrentProcess().Handle;
                EmptyWorkingSet(h);
            }
            catch { }

            Update();
            FreeBtn.Content   = "Free Memory";
            FreeBtn.IsEnabled = true;
        }

        [System.Runtime.InteropServices.DllImport("psapi.dll")]
        private static extern bool EmptyWorkingSet(IntPtr hProcess);
    }
}
