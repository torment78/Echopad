namespace Echopad.Core;

public static class PadTrimAdjustment
{
    public static bool Apply(PadModel pad, bool trimIn, int steps)
    {
        if (steps == 0 || !TryGetRange(pad, out int duration, out int start, out int end)) return false;
        return SetPosition(pad, trimIn, (trimIn ? start : end) + (long)steps * 10, duration, start, end);
    }

    public static bool ApplyAbsolute(PadModel pad, bool trimIn, int value, bool reverse = false)
    {
        if (value is < 0 or > 127 || !TryGetRange(pad, out int duration, out int start, out int end)) return false;
        if (reverse) value = 127 - value;
        // The entire 7-bit range is one continuous clip timeline. Round to 10 ms,
        // preserving the exact end even for clips whose duration is not a multiple of 10.
        long position = value == 127 ? duration : ((long)value * duration + 635) / 1270 * 10;
        return SetPosition(pad, trimIn, position, duration, start, end);
    }

    private static bool TryGetRange(PadModel pad, out int duration, out int start, out int end)
    {
        duration = start = end = 0;
        if (string.IsNullOrWhiteSpace(pad.ClipPath) || pad.ClipDuration.TotalMilliseconds < 1) return false;
        duration = (int)Math.Min(int.MaxValue, pad.ClipDuration.TotalMilliseconds);
        start = Math.Clamp(pad.StartMs, 0, duration - 1);
        end = pad.EndMs > 0 ? Math.Clamp(pad.EndMs, start + 1, duration) : duration;
        return true;
    }

    private static bool SetPosition(PadModel pad, bool trimIn, long position, int duration, int start, int end)
    {
        if (trimIn)
        {
            int next = (int)Math.Clamp(position, 0, end - 1);
            if (next == pad.StartMs) return false;
            pad.StartMs = next;
        }
        else
        {
            int next = (int)Math.Clamp(position, start + 1, duration);
            if (next == end) return false;
            pad.EndMs = next;
        }
        return true;
    }
}
