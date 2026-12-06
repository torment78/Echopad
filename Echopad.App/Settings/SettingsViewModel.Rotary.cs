using Echopad.Core;

namespace Echopad.App.Settings;

public sealed partial class SettingsViewModel
{
    public string? MidiBindTrimInRotary { get => Settings.TrimInRotary.Binding; set { Settings.TrimInRotary.Binding = value; Changed(); } }
    public string? MidiBindTrimOutRotary { get => Settings.TrimOutRotary.Binding; set { Settings.TrimOutRotary.Binding = value; Changed(); } }
    public bool TrimInRotaryReverse { get => Settings.TrimInRotary.Reverse; set { Settings.TrimInRotary.Reverse = value; Changed(); } }
    public bool TrimOutRotaryReverse { get => Settings.TrimOutRotary.Reverse; set { Settings.TrimOutRotary.Reverse = value; Changed(); } }
}
