using Echopad.Core;
using Echopad.App.Services;
using NAudio.Midi;

namespace Echopad.App;

public partial class MainWindow
{
    private Action<int, int, int>? _pendingRotaryLearn;

    internal IDisposable BeginRotaryLearn(Action<int, int, int> listener)
    {
        CancelMidiLearn();
        _pendingRotaryLearn = listener;
        return new ActionOnDispose(() => { if (_pendingRotaryLearn == listener) _pendingRotaryLearn = null; });
    }
    private void RefreshTrimSelection()
    {
        if (DataContext is not MainViewModel vm) return;
        foreach (var pad in vm.Pads) pad.IsTrimSelected = vm.IsEditMode && pad.Index == _lastActivatedPadIndex;
    }
    private void ClearTrimSelection()
    {
        _lastActivatedPadIndex = -1;
        _activeTrimTarget = ActiveTrimTarget.None;
        RefreshTrimSelection();
    }
    private bool TryHandleTrimRotary(MidiEvent ev)
    {
        if (ev is not ControlChangeEvent cc) return false;
        bool trimIn = GlobalSettings.TrimInRotary.Matches(cc.Channel, (int)cc.Controller);
        if (!trimIn && !GlobalSettings.TrimOutRotary.Matches(cc.Channel, (int)cc.Controller)) return false;
        // Assigned rotary CCs never fall through into button/threshold actions.
        var pad = TryGetLastActivatedPad();
        if (DataContext is not MainViewModel { IsEditMode: true } || !IsPadsInputEnabled || pad == null ||
            string.IsNullOrWhiteSpace(pad.ClipPath) || (pad.IsBusy && pad.State != PadState.Playing))
            return true;
        var settings = trimIn ? GlobalSettings.TrimInRotary : GlobalSettings.TrimOutRotary;
        if (PadTrimAdjustment.ApplyAbsolute(pad, trimIn, cc.ControllerValue, settings.Reverse)) PersistKeyboardTrim(pad);
        return true;
    }
}
