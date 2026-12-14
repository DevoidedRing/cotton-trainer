using System;
using System.Threading;
using System.Windows.Forms;

namespace CottonTrainer
{
    static class Program
    {
        [STAThread]
        static void Main(string[] args)
        {
            Application.SetHighDpiMode(HighDpiMode.DpiUnaware);
            Application.EnableVisualStyles();
            Application.SetCompatibleTextRenderingDefault(false);
            if (args.Length == 2 && args[0] == "--shots")
            {
                MainForm f = new MainForm(true);
                f.Show();
                f.SaveShots(args[1]);
                return;
            }
            using (var one = new SingleInstance("CottonHub.GoWR"))
            {
                if (!one.First) return;
                CottonTrainer.Defense.TrainerPaths.UserDataDirectory = Data.Dir;
                Application.SetUnhandledExceptionMode(UnhandledExceptionMode.CatchException);
                MainForm f = new MainForm();
                Application.ThreadException += (s, e) => { try { f.ShowError(e.Exception); } catch { } };
                AppDomain.CurrentDomain.UnhandledException += (s, e) =>
                {
                    f.EmergencyStop();
                    Exception x = e.ExceptionObject as Exception;
                    MessageBox.Show("Cotton Trainer ran into a problem and has to close. Its changes to the game were undone.\n\n" + (x == null ? "" : x.Message), "Cotton Trainer");
                };
                one.Listen(() => f.BeginInvoke(new Action(f.ShowMenu)));
                Application.Run(f);
            }
        }
    }

    public sealed class SingleInstance : IDisposable
    {
        readonly Mutex mutex; readonly EventWaitHandle ask, answer, quit = new ManualResetEvent(false);
        Thread thread;
        public bool First { get; private set; }

        public SingleInstance(string name, int answerMs = 3000, int closeMs = 15000)
        {
            mutex = new Mutex(false, name + ".one");
            ask = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".show");
            answer = new EventWaitHandle(false, EventResetMode.AutoReset, name + ".shown");
            if (Take(0)) return;
            answer.Reset(); ask.Set();
            if (answer.WaitOne(answerMs)) return;
            if (Take(closeMs)) ask.Reset();
        }
        bool Take(int ms)
        {
            try { First = mutex.WaitOne(ms); } catch (AbandonedMutexException) { First = true; }
            return First;
        }

        public void Listen(Action show)
        {
            thread = new Thread(() =>
            {
                var w = new WaitHandle[] { quit, ask };
                while (WaitHandle.WaitAny(w) == 1) { try { show(); answer.Set(); } catch { } }
            }) { IsBackground = true, Name = "single-instance" };
            thread.Start();
        }

        public void Dispose()
        {
            quit.Set(); if (thread != null) thread.Join(1000);
            if (First) { First = false; try { mutex.ReleaseMutex(); } catch { } }
            mutex.Dispose(); ask.Dispose(); answer.Dispose();
        }
    }
}
