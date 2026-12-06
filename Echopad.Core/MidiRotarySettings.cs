namespace Echopad.Core;

public sealed class MidiRotarySettings
{
    public string? Binding { get; set; }
    public bool Reverse { get; set; }

    public bool TryGetControl(out int channel, out int number)
    {
        channel = number = 0;
        var parts = Binding?.Split(':');
        return parts is { Length: 3 } && parts[0] == "CC" &&
            int.TryParse(parts[1], out channel) && channel is >= 1 and <= 16 &&
            int.TryParse(parts[2], out number) && number is >= 0 and <= 127;
    }
    public bool Matches(int channel, int number) => TryGetControl(out int ch, out int cc) && ch == channel && cc == number;
}

/// <summary>Captures one absolute CC control, including a first value of zero.</summary>
public sealed class MidiRotaryLearner
{
    public int? Channel { get; private set; }
    public int Number { get; private set; }
    public int? LastValue { get; private set; }
    public void Observe(int channel, int number, int value)
    {
        if (channel is < 1 or > 16 || number is < 0 or > 127 || value is < 0 or > 127) return;
        if (Channel.HasValue && (channel != Channel || number != Number)) return;
        Channel = channel; Number = number; LastValue = value;
    }
}
