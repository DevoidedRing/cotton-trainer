using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;
using CottonTrainer.Defense;
using CottonTrainer.Defense.Hooking;

namespace CottonTrainer
{
    public sealed class AutoDefense : IDisposable
    {
        public volatile bool Enabled;
        public volatile bool DodgeEnabled;
        bool Wanted { get { return Enabled || DodgeEnabled; } }
        bool forceDodgeTried;

        public string Error { get; private set; } = "";
        public bool Connected { get { TrainerSnapshot s = ctl.Snapshot; return s.Connected && s.HooksInstalled && !s.Faulted; } }

        readonly TrainerController ctl;
        readonly Func<IEnumerable<KeyValuePair<long, byte[]>>> cottonRanges;
        readonly string logPath;
        readonly Thread worker;
        volatile bool stop, connecting;
        DateTime nextTry = DateTime.MinValue;
        readonly object logLock = new object();

        public AutoDefense(Func<IEnumerable<KeyValuePair<long, byte[]>>> cottonRanges, string logPath)
        {
            this.cottonRanges = cottonRanges; this.logPath = logPath;
            ctl = new TrainerController(new TrainerControllerOptions { EnableLogging = false, PersistSettings = false, ClientName = "cottontrainer" });
            ctl.Log += (s, m) => Log("engine: " + m);
            worker = new Thread(Run) { IsBackground = true, Name = "auto-defense" };
            worker.Start();
        }

        void Log(string m)
        {
            if (logPath == null) return;
            lock (logLock)
            {
                try
                {
                    if (File.Exists(logPath) && new FileInfo(logPath).Length > 2_000_000) File.WriteAllText(logPath, "");
                    File.AppendAllText(logPath, DateTime.Now.ToString("HH:mm:ss.fff") + " " + m + Environment.NewLine);
                }
                catch { }
            }
        }

        void Run()
        {
            while (!stop)
            {
                try { Step(); }
                catch (Exception e) { Error = e.Message; Log("error: " + e.Message); }
                for (int i = 0; i < 5 && !stop; i++) Thread.Sleep(50);
            }
        }

        void Step()
        {
            TrainerSnapshot s = ctl.Snapshot;
            if (Wanted && !s.Connected && !connecting && DateTime.Now >= nextTry)
            {
                connecting = true;
                try
                {
                    PatchedCodeView.Set(cottonRanges().Select(r => ((ulong)r.Key, r.Value)));
                    Log("connecting (" + PatchedCodeView.Ranges.Count + " Cotton Trainer code ranges shown original)");
                    ctl.ConnectAsync().GetAwaiter().GetResult();
                    Error = "";
                    Log("connected");
                }
                catch (Exception e)
                {
                    Error = e.Message; nextTry = DateTime.Now.AddSeconds(10);
                    Log("connect failed: " + e.Message);
                    try { ctl.DisconnectAsync().GetAwaiter().GetResult(); } catch { }
                }
                finally { connecting = false; }
                return;
            }
            if (!s.Connected) { forceDodgeTried = false; return; }
            if (s.Faulted)
            {
                if (DateTime.Now < nextTry) return;
                Error = s.Status ?? "fault"; Log("faulted: " + s.Status + " -> disconnecting");
                try { ctl.DisconnectAsync().GetAwaiter().GetResult(); } catch (Exception e) { Log("disconnect: " + e.Message); }
                nextTry = DateTime.Now.AddSeconds(10);
                return;
            }
            if (!s.CanEnableFeatures) return;
            if (Enabled)
            {
                if (!s.AutomaticBlock) { ctl.SetFeatureEnabled(DefenseAction.Block, true); Log("block on"); }
                if (ctl.Snapshot.AutomaticBlock && !ctl.ForceParryCoverage) { ctl.SetForceParryCoverage(true); Log("force parry on"); }
            }
            else if (s.AutomaticBlock || ctl.ForceParryCoverage)
            {
                ctl.SetFeatureEnabled(DefenseAction.Block, false); Log("block off");
            }
            s = ctl.Snapshot;
            if (DodgeEnabled)
            {
                if (!s.AutomaticDodge) { ctl.SetFeatureEnabled(DefenseAction.Dodge, true); Log("dodge on"); }
                if (ctl.Snapshot.AutomaticDodge && !ctl.ForceNoEvadeCoverage && !forceDodgeTried)
                {
                    forceDodgeTried = true; ctl.SetForceNoEvadeCoverage(true);
                    Log(ctl.ForceNoEvadeCoverage ? "force dodge on" : "force dodge unavailable (dodge still on)");
                }
            }
            else if (s.AutomaticDodge || ctl.ForceNoEvadeCoverage)
            {
                ctl.SetFeatureEnabled(DefenseAction.Dodge, false); forceDodgeTried = false; Log("dodge off");
            }
        }

        public string Status
        {
            get
            {
                TrainerSnapshot s = ctl.Snapshot;
                if (!Wanted) return "off";
                if (connecting) return "starting…";
                if (!s.Connected) return Error.Length > 0 ? "not working, trying again" : "starting…";
                if (s.Faulted) return "not working, trying again";
                DefenseActivationStatus a = s.DefenseActivation;
                string gate = a == null ? "starting…" : a.Gate switch
                {
                    "player_not_ready" => "load a save",
                    "input_not_bound" => "move to start",
                    "game_not_foreground" => "paused",
                    _ => a.ObservedMask == a.TargetMask && a.TargetMask != 0 ? "on" : "starting…"
                };
                NativeDefenseStatus n = s.NativeDefense;
                string counts = "";
                if (n != null && Enabled) counts += " · " + n.ParryReports + (n.ParryReports == 1 ? " parry" : " parries");
                if (n != null && DodgeEnabled && n.Dodge != null) counts += " · " + n.Dodge.DodgeRequests + (n.Dodge.DodgeRequests == 1 ? " dodge" : " dodges");
                return gate + counts;
            }
        }

        public void Shutdown()
        {
            Enabled = false; DodgeEnabled = false; stop = true;
            try { worker.Join(20000); } catch { }
            for (int i = 0; i < 6; i++)
            {
                try
                {
                    bool done = ctl.DisconnectAsync().Wait(8000);
                    if (done && !ctl.Snapshot.Connected) { Log("disconnected"); break; }
                }
                catch (Exception e) { Log("disconnect retry " + (i + 1) + ": " + (e.InnerException ?? e).Message); }
                Thread.Sleep(300);
            }
        }

        public void Dispose()
        {
            Shutdown();
            try { ctl.Dispose(); } catch { }
        }
    }
}
