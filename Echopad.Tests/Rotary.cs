using System.IO;
using System.Reflection;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using Echopad.App;
using Echopad.App.Services;
using Echopad.App.Settings;
using Echopad.Audio;
using Echopad.Core;
using NAudio.Midi;

static partial class Program
{
    static object? Call(object target, string name, params object?[] args) => target.GetType()
        .GetMethod(name, BindingFlags.Instance | BindingFlags.NonPublic)!.Invoke(target, args);

    static void RotaryChecks(string root)
    {
        var learner = new MidiRotaryLearner();
        learner.Observe(16, 0, 0);
        Check(learner.Channel == 16 && learner.Number == 0 && learner.LastValue == 0, "a single CC zero message learns the control");
        learner.Observe(1, 4, 127);
        Check(learner.Channel == 16 && learner.Number == 0 && learner.LastValue == 0, "learning locks onto the first channel and CC");
        learner.Observe(16, 0, 127);
        Check(learner.LastValue == 127, "learning displays the full absolute range including 7F");
        var invalid = new MidiRotaryLearner();
        invalid.Observe(0, 1, 0); invalid.Observe(1, 128, 0); invalid.Observe(1, 1, 128);
        Check(invalid.Channel == null, "invalid MIDI values cannot become a learned binding");
        Check(!new MidiRotarySettings { Binding = "CC:0:128" }.TryGetControl(out _, out _), "invalid rotary channels and controllers are rejected");
        var unknown = new PadModel(1) { ClipPath = "unknown.wav" };
        Check(!PadTrimAdjustment.Apply(unknown, true, 1) && !PadTrimAdjustment.ApplyAbsolute(unknown, true, 127), "missing duration cannot produce invalid trim bounds");

        var full = new PadModel(1) { ClipPath = "test.wav", ClipDuration = TimeSpan.FromSeconds(15) };
        var inPositions = new List<int>(); var outPositions = new List<int>();
        for (int cc = 0; cc <= 127; cc++)
        {
            full.StartMs = 0; full.EndMs = 0;
            PadTrimAdjustment.ApplyAbsolute(full, true, cc); inPositions.Add(full.StartMs);
            full.StartMs = 0;
            PadTrimAdjustment.ApplyAbsolute(full, false, cc); outPositions.Add(full.EndMs == 0 ? 15000 : full.EndMs);
        }
        Check(inPositions[0] == 0 && inPositions[127] == 14999 && outPositions[0] == 1 && outPositions[127] == 15000,
            "absolute 00 to 7F covers the full 15-second clip while retaining a 1 ms minimum");
        Check(inPositions.Zip(inPositions.Skip(1), (a, b) => b > a).All(v => v) && outPositions.Zip(outPositions.Skip(1), (a, b) => b > a).All(v => v),
            "all 128 positions increase monotonically with no midpoint direction change");
        Check(inPositions[63] == 7440 && inPositions[64] == 7560 && inPositions.Skip(1).Take(126).All(v => v % 10 == 0),
            "the center detent stays near half the clip and interior positions round to 10 ms");
        bool repeatStable = true, reversalExact = true, reverseExact = true;
        full.EndMs = 15000;
        for (int cc = 127; cc >= 0; cc--)
        {
            PadTrimAdjustment.ApplyAbsolute(full, true, cc);
            reversalExact &= full.StartMs == inPositions[cc];
            repeatStable &= !PadTrimAdjustment.ApplyAbsolute(full, true, cc);
            PadTrimAdjustment.ApplyAbsolute(full, true, 127 - cc, reverse: true);
            reverseExact &= full.StartMs == inPositions[cc];
        }
        Check(reversalExact && repeatStable, "a complete return sweep retraces the same positions and repeated CC values never accumulate");
        Check(reverseExact, "Reverse direction mirrors the entire 0 to 127 range");
        full.StartMs = 0; full.EndMs = 6000;
        PadTrimAdjustment.ApplyAbsolute(full, true, 127);
        PadTrimAdjustment.ApplyAbsolute(full, false, 0);
        Check(full.StartMs == 5999 && full.EndMs == 6000, "absolute endpoints cannot cross even when controls demand opposite limits");
        full.StartMs = 0; full.EndMs = 15000;
        PadTrimAdjustment.ApplyAbsolute(full, true, 64);
        PadTrimAdjustment.Apply(full, true, 1); PadTrimAdjustment.Apply(full, false, -1);
        Check(full.StartMs == 7570 && full.EndMs == 14990, "the existing nudge actions still move exactly 10 ms after absolute positioning");
        Check(!PadTrimAdjustment.ApplyAbsolute(full, true, -1) && !PadTrimAdjustment.ApplyAbsolute(full, false, 128) && full.StartMs == 7570 && full.EndMs == 14990,
            "out-of-range CC values leave trim unchanged");
        bool shortClipsValid = true;
        foreach (int duration in new[] { 1, 7, 1003, int.MaxValue })
        {
            full.ClipDuration = TimeSpan.FromMilliseconds(duration); full.StartMs = 0; full.EndMs = 0;
            PadTrimAdjustment.ApplyAbsolute(full, false, 0);
            PadTrimAdjustment.ApplyAbsolute(full, false, 127);
            shortClipsValid &= full.EndMs == duration || (duration == 1 && full.EndMs == 0);
            PadTrimAdjustment.ApplyAbsolute(full, true, 127);
            shortClipsValid &= full.StartMs == duration - 1;
        }
        Check(shortClipsValid, "short, non-round and very long clips reach exact endpoints without overflow");

        var service = new SettingsService(root);
        using (var editor = new SettingsViewModel(service, new Devices(), new Devices()))
        {
            editor.MidiBindTrimInRotary = "CC:1:16";
            editor.MidiBindTrimOutRotary = "CC:1:17"; editor.TrimOutRotaryReverse = true;
            editor.Save();
            Check(service.Load().TrimInRotary.Binding == "CC:1:16" && service.Load().TrimOutRotary.Binding == "CC:1:17" && service.Load().TrimOutRotary.Reverse,
                "both rotary bindings and Reverse direction persist through settings");
            editor.TrimOutRotaryReverse = false; editor.Save();
            editor.MidiBindTrimOutRotary = "CC:1:16";
            Check(!editor.ValidateSettings(out _), "IN and OUT cannot be assigned to the same rotary");
        }
        string settingsPath = Path.Combine(root, "echopad.settings.json");
        var legacy = System.Text.Json.Nodes.JsonNode.Parse(File.ReadAllText(settingsPath))!;
        legacy["TrimInRotary"]!["Mode"] = 0; legacy["TrimOutRotary"]!["Mode"] = 3;
        File.WriteAllText(settingsPath, legacy.ToJsonString());
        Check(service.Load().TrimInRotary.Binding == "CC:1:16" && service.Load().TrimOutRotary.Binding == "CC:1:17",
            "older saved decoder modes are ignored without losing the existing CC assignments");
        var settings = service.Load(); settings.Input1.Enabled = settings.Input2.Enabled = false;
        string wav = Path.Combine(root, "rotary.wav");
        using (var writer = new NAudio.Wave.WaveFileWriter(wav, new NAudio.Wave.WaveFormat(8000, 16, 1)))
            writer.Write(new byte[80000], 0, 80000);
        for (int i = 1; i <= 2; i++)
        {
            var pad = settings.GetOrCreatePad(i); pad.ClipPath = wav; pad.StartMs = 100; pad.EndMs = 4000;
            pad.MidiTriggerDisplay = $"NOTE:1:{49 + i}:1";
        }
        settings.GetOrCreatePad(1).PadName = "Selected · stopped";
        service.Save(settings);
        var audio = new RotaryAudio();
        var main = new MainWindow(service, audio);
        var model = (MainViewModel)main.DataContext;
        var one = model.Pads[0]; var two = model.Pads[1];
        void Midi(MidiEvent e) => Call(main, "HandleMidiEvent", e);
        void Cc(int number, int value, int channel = 1) => Midi(new ControlChangeEvent(0, channel, (MidiController)number, value));
        try
        {
            Cc(16, 1);
            Check(one.StartMs == 100 && !model.Pads.Any(p => p.IsTrimSelected), "rotaries do nothing in Run mode without a selected edit pad");
            model.IsEditMode = true;
            Midi(new NoteOnEvent(0, 1, 50, 100, 0));
            Check(one.IsTrimSelected && one.State == PadState.Playing && audio.LastPreview, "MIDI pad selection highlights and plays through the monitor in Edit mode");
            audio.Finish(1); PumpUntil(() => one.State == PadState.Loaded);
            Check(one.IsTrimSelected && !one.IsBusy, "selection survives actual playback-ended callbacks");
            Cc(16, 64);
            Check(one.StartMs == 2520, "the first CC positions IN directly near the middle of a 5-second clip");
            for (int i = 0; i < 5; i++) Cc(16, 64);
            Check(one.StartMs == 2520, "repeated absolute positions do not move trim again");
            Cc(16, 63);
            Check(one.StartMs == 2480 && service.Load().GetOrCreatePad(1).StartMs == 2480 && new ProfileService(service).GetProfile(1).Pads[1].StartMs == 2480,
                "movement back through the midpoint saves the absolute trim to settings and the active profile");
            Cc(17, 100); Check(one.EndMs == 3940 && one.StartMs == 2480, "OUT directly sets its position without selecting a trim endpoint");
            Cc(17, 101); Cc(16, 1, 2);
            Check(one.EndMs == 3980 && one.StartMs == 2480, "OUT increases through its range and a different MIDI channel is ignored");
            for (int i = 0; i < 8; i++) Cc(16, 0);
            Check(one.StartMs == 0, "repeated zero values stop IN exactly at the beginning");
            Cc(16, 1);
            Check(one.StartMs == 40, "the next position moves away from zero without overshoot debt");
            for (int i = 0; i < 8; i++) Cc(17, 127);
            Check(one.EndMs == 5000, "repeated 7F values stop OUT exactly at the clip end");
            Cc(17, 126);
            Check(one.EndMs == 4960, "OUT returns from its maximum to the preceding absolute position");
            Cc(16, 127); Cc(17, 0);
            Check(one.StartMs == 4959 && one.EndMs == 4960, "IN and OUT cannot cross and retain at least 1 ms");
            using (UiInputBlocker.Acquire("rotary regression")) Cc(16, 0);
            Check(one.StartMs == 4959, "rotaries cannot change pads while a settings dialog blocks input");
            one.StartMs = 100; one.EndMs = 4000;
            Midi(new NoteOnEvent(0, 1, 51, 100, 0)); Cc(16, 32);
            Check(two.StartMs == 1260 && one.StartMs == 100 && two.IsTrimSelected && !one.IsTrimSelected,
                "pressing another MIDI pad transfers both trim target and the single selection outline");
            audio.Finish(2); PumpUntil(() => two.State == PadState.Loaded);
            main.GlobalSettings.TrimInRotary.Reverse = true; service.Save(main.GlobalSettings);
            Cc(16, 95);
            Check(two.StartMs == 1260, "the runtime honors Reverse direction as a mirrored absolute position");
            main.GlobalSettings.TrimInRotary.Reverse = false; service.Save(main.GlobalSettings);
            Call(main, "RememberLastActivatedPad", 1); Cc(16, 32);
            Check(one.StartMs == 1260 && two.StartMs == 1260, "the same knob position addresses the newly selected pad immediately");
            model.IsEditMode = false; Cc(16, 20);
            Check(one.StartMs == 1260 && model.Pads.All(p => !p.IsTrimSelected), "leaving Edit hides selection and disables trim changes");
            model.IsEditMode = true;
            Render((FrameworkElement)main.Content, "main-rotary-selection", 700, 760);
            var button = Descendants<Button>((FrameworkElement)main.Content).First(b => ReferenceEquals(b.DataContext, one) && b.Template.FindName("TrimSelectionRing", b) != null);
            var ring = (Border)button.Template.FindName("TrimSelectionRing", button);
            Check(ring.Opacity == 1 && ((SolidColorBrush)ring.BorderBrush).Color == Color.FromRgb(169, 244, 255), "stopped selected pad renders a cyan-white outline independent of state colors");
            using (var editor = new SettingsViewModel(service, new Devices(), new Devices()))
            {
                var window = new SettingsWindow(editor, "Shortcuts");
                Render((FrameworkElement)window.Content, "settings-rotary-full", 1010, 720);
                ((ScrollViewer)window.FindName("ShortcutsScroll")).ScrollToBottom();
                Render((FrameworkElement)window.Content, "settings-rotary", 1010, 720);
            }
            var learnWindow = new RotaryLearnWindow(main);
            Call(learnWindow, "Observe", 1, 17, 0);
            Check(((Button)learnWindow.FindName("UseButton")).IsEnabled, "Learn enables acceptance on the first CC, including zero");
            ((CheckBox)learnWindow.FindName("ReverseBox")).IsChecked = true;
            Call(learnWindow, "Observe", 1, 17, 127);
            Check(((TextBlock)learnWindow.FindName("MovementText")).Text.Contains("7F") && ((CheckBox)learnWindow.FindName("ReverseBox")).IsChecked == true,
                "Learn shows decimal and hex positions without replacing the chosen direction");
            Render((FrameworkElement)learnWindow.Content, "rotary-learn", 580, 490);
            Call(learnWindow, "Restart_Click", learnWindow, new RoutedEventArgs());
            Check(!((Button)learnWindow.FindName("UseButton")).IsEnabled, "Start again clears the captured control before relearning");
            Call(main, "SwitchToProfile", 2);
            Check(model.Pads.All(p => !p.IsTrimSelected) && Call(main, "TryGetLastActivatedPad") == null,
                "profile switching clears the previous trim target until a new pad is pressed");
            Check(service.Load().TrimOutRotary.Binding == "CC:1:17", "rotary assignments stay global across profiles");
            int learnedEvents = 0, learnedValue = -1;
            using (var learning = (IDisposable)Call(main, "BeginRotaryLearn", new Action<int, int, int>((ch, cc, value) => { learnedEvents++; learnedValue = value; }))!)
            {
                Call(main, "MidiIn_MessageReceived", null, new MidiInMessageEventArgs(0x90 | (36 << 8) | (127 << 16), 0));
                Call(main, "MidiIn_MessageReceived", null, new MidiInMessageEventArgs(0xB0, 0));
                PumpUntil(() => learnedEvents == 1);
                Check(learnedValue == 0 && model.Pads.All(p => !p.IsTrimSelected), "native rotary Learn accepts CC zero while ignoring notes and pad actions");
                Call(main, "MidiIn_MessageReceived", null, new MidiInMessageEventArgs(0xB0 | (16 << 8) | (1 << 16), 0));
                PumpUntil(() => learnedEvents == 2);
                Check(learnedValue == 1, "rotary Learn keeps listening after its first MIDI message");
                Call(main, "MidiIn_MessageReceived", null, new MidiInMessageEventArgs(0xB0 | (16 << 8) | (127 << 16), 0));
            }
            System.Windows.Threading.Dispatcher.CurrentDispatcher.Invoke(() => { }, System.Windows.Threading.DispatcherPriority.ApplicationIdle);
            Check(learnedEvents == 2, "closing Learn discards pending callbacks instead of changing a finished binding");
        }
        finally { main.Close(); }
    }
    static IEnumerable<T> Descendants<T>(DependencyObject root) where T : DependencyObject
    {
        for (int i = 0; i < VisualTreeHelper.GetChildrenCount(root); i++)
        {
            var child = VisualTreeHelper.GetChild(root, i);
            if (child is T match) yield return match;
            foreach (var descendant in Descendants<T>(child)) yield return descendant;
        }
    }
    sealed class RotaryAudio : IAudioEngine
    {
        public bool LastPreview;
        public event Action<int>? PadPlaybackEnded;
        public Task PlayPadAsync(PadModel pad, string? mainOutDeviceId, string? monitorOutDeviceId, bool previewToMonitor)
        { LastPreview = previewToMonitor; return Task.CompletedTask; }
        public Task PlayPadAsync(PadModel pad, OutputEndpointSettings out1, OutputEndpointSettings out2, bool previewToMonitor)
            => PlayPadAsync(pad, (string?)null, (string?)null, previewToMonitor);
        public void StopPad(PadModel pad) => Finish(pad.Index);
        public void Finish(int index) => PadPlaybackEnded?.Invoke(index);
    }
}
