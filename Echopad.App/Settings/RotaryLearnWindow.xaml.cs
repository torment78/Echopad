using System.Windows;
using Echopad.Core;

namespace Echopad.App.Settings;

public partial class RotaryLearnWindow : Window
{
    private MidiRotaryLearner _learner = new();
    private IDisposable? _listening;
    public MidiRotarySettings? Result { get; private set; }
    public RotaryLearnWindow(MainWindow main)
    {
        InitializeComponent();
        Loaded += (_, _) => _listening = main.BeginRotaryLearn(Observe);
        Closed += (_, _) => _listening?.Dispose();
    }
    private void Observe(int channel, int number, int value)
    {
        _learner.Observe(channel, number, value);
        if (!_learner.Channel.HasValue) return;
        ControlText.Text = $"Channel {_learner.Channel} · CC {_learner.Number}";
        MovementText.Text = $"Position: {_learner.LastValue} / 127 · Hex: {_learner.LastValue:X2} / 7F";
        DetectionText.Text = "Control captured. Keep turning to check its values, then choose Use control.";
        UseButton.IsEnabled = true;
    }
    private void Restart_Click(object sender, RoutedEventArgs e)
    {
        _learner = new(); ReverseBox.IsChecked = false;
        UseButton.IsEnabled = false;
        ControlText.Text = "Waiting for a MIDI CC…"; MovementText.Text = "Note messages are ignored.";
        DetectionText.Text = "The first rotary you move is captured. Use Start again to choose a different control.";
    }
    private void Use_Click(object sender, RoutedEventArgs e)
    {
        if (!_learner.Channel.HasValue) return;
        Result = new() { Binding = $"CC:{_learner.Channel}:{_learner.Number}", Reverse = ReverseBox.IsChecked == true };
        DialogResult = true;
    }
}
