using System;
using System.Windows;
using System.IO;
using System.Threading;

class MainApp
{
    [STAThread]
    static void Main()
    {
        bool first;
        using (var signal = new EventWaitHandle(false, EventResetMode.AutoReset, @"Local\Pawtime-Open-42c1", out first))
        {
            if (!first)
            {
                signal.Set();
                return;
            }

            var a = new Application
            {
                ShutdownMode = ShutdownMode.OnExplicitShutdown
            };
            var p = new Pet(!File.Exists(Options.FileName));
            var wait = ThreadPool.RegisterWaitForSingleObject(signal, (s, expired) => a.Dispatcher.BeginInvoke(new Action(() => p.Settings(false))), null, Timeout.Infinite, false);
            a.Run();
            wait.Unregister(null);
        }
    }
}
