using System.Text.Json.Nodes;

namespace NeastCatalogEditor.Preview;

/// <summary>
/// Spell preview playback engine.
/// Advances through states, fires controllers at delay offsets,
/// and manages active renderers.
/// </summary>
public class SpellPlaybackEngine
{
    private readonly JsonObject _spellData;
    private readonly PreviewContext _context;
    private readonly List<StatePlayback> _states = new();
    private readonly List<ActiveRenderer> _activeRenderers = new();

    private int _currentStateIndex;
    private double _stateElapsed;
    private double _globalTime;
    private double _totalDuration;
    private bool _isPlaying;
    private double _speed = 1.0;

    public double CurrentTime => _globalTime;
    public double TotalDuration => _totalDuration;
    public bool IsPlaying => _isPlaying;
    public double Speed { get => _speed; set => _speed = Math.Clamp(value, 0.1, 4.0); }

    public event Action<double>? TimeChanged;

    public SpellPlaybackEngine(JsonObject spellData, PreviewContext context)
    {
        _spellData = spellData;
        _context = context;
        ParseStates();
    }

    private void ParseStates()
    {
        _states.Clear();
        _totalDuration = 0;

        if (_spellData["states"] is not JsonArray statesArray) return;

        foreach (var stateToken in statesArray)
        {
            if (stateToken is not JsonObject stateObj) continue;

            var state = new StatePlayback
            {
                Name = stateObj["name"]?.GetValue<string>() ?? "?",
                Duration = stateObj["duration"]?.GetValue<double>() ?? 0,
                StartTime = _totalDuration,
            };

            if (stateObj["controllers"] is JsonArray ctrls)
            {
                foreach (var ctrlToken in ctrls)
                {
                    if (ctrlToken is not JsonObject ctrlObj) continue;
                    state.Controllers.Add(new ControllerPlayback
                    {
                        Type = ctrlObj["type"]?.GetValue<string>() ?? "",
                        Delay = ctrlObj["delay"]?.GetValue<double>() ?? 0,
                        EstimatedDuration = EstimateCtrlDuration(ctrlObj),
                        JsonData = ctrlObj,
                    });
                }
            }

            // For sync states (duration=0), effective duration = max(delay + duration) of controllers
            if (state.Duration <= 0 && state.Controllers.Count > 0)
                state.EffectiveDuration = state.Controllers.Max(c => c.Delay + c.EstimatedDuration);
            else
                state.EffectiveDuration = Math.Max(state.Duration, 0.01);

            _totalDuration += state.EffectiveDuration;
            _states.Add(state);
        }

        if (_totalDuration <= 0) _totalDuration = 0.1;
    }

    public void Play() => _isPlaying = true;
    public void Pause() => _isPlaying = false;

    public void Stop()
    {
        _isPlaying = false;
        SeekTo(0);
    }

    public void SeekTo(double time)
    {
        // Cleanup all active renderers
        foreach (var ar in _activeRenderers)
            ar.Renderer.Cleanup(_context);
        _activeRenderers.Clear();

        // Reset all controllers
        foreach (var state in _states)
            foreach (var ctrl in state.Controllers)
                ctrl.HasStarted = false;

        // Clear effect/overlay/ui layers
        _context.EffectLayer.Children.Clear();
        _context.OverlayLayer.Children.Clear();
        _context.UiLayer.Children.Clear();

        // Reset camera
        _context.ResetCamera();
        _context.UpdateUnitPositions();

        // Find position
        _globalTime = Math.Clamp(time, 0, _totalDuration);
        _currentStateIndex = 0;
        _stateElapsed = 0;

        double remaining = _globalTime;
        for (int i = 0; i < _states.Count; i++)
        {
            if (remaining <= _states[i].EffectiveDuration || i == _states.Count - 1)
            {
                _currentStateIndex = i;
                _stateElapsed = Math.Min(remaining, _states[i].EffectiveDuration);
                break;
            }
            remaining -= _states[i].EffectiveDuration;
        }

        // Fast-forward: start controllers that should already be active
        if (_currentStateIndex < _states.Count)
        {
            var state = _states[_currentStateIndex];
            foreach (var ctrl in state.Controllers)
            {
                if (_stateElapsed >= ctrl.Delay)
                {
                    ctrl.HasStarted = true;
                    var renderer = RendererFactory.Create(ctrl.Type);
                    renderer.OnStart(_context, ctrl.JsonData);
                    renderer.OnUpdate(_context, _stateElapsed - ctrl.Delay);
                    _activeRenderers.Add(new ActiveRenderer
                    {
                        Renderer = renderer,
                        StartTime = ctrl.Delay,
                        Duration = ctrl.EstimatedDuration,
                    });
                }
            }
        }

        // Also rebuild state for all prior states (camera effects etc.)
        for (int i = 0; i < _currentStateIndex; i++)
        {
            foreach (var ctrl in _states[i].Controllers)
            {
                ctrl.HasStarted = true;
                var renderer = RendererFactory.Create(ctrl.Type);
                renderer.OnStart(_context, ctrl.JsonData);
                double elapsed = _states[i].EffectiveDuration - ctrl.Delay;
                renderer.OnUpdate(_context, elapsed);
                renderer.Cleanup(_context);
            }
        }

        // Re-position units after camera state is updated by fast-forward
        _context.UpdateUnitPositions();

        TimeChanged?.Invoke(_globalTime);
    }

    /// <summary>Called every frame from CompositionTarget.Rendering.</summary>
    public void AdvanceFrame(double deltaTime)
    {
        if (!_isPlaying || _currentStateIndex >= _states.Count) return;

        double dt = deltaTime * _speed;
        _globalTime += dt;
        _stateElapsed += dt;

        var state = _states[_currentStateIndex];

        // Start controllers that have reached their delay
        foreach (var ctrl in state.Controllers)
        {
            if (!ctrl.HasStarted && _stateElapsed >= ctrl.Delay)
            {
                ctrl.HasStarted = true;
                var renderer = RendererFactory.Create(ctrl.Type);
                renderer.OnStart(_context, ctrl.JsonData);
                _activeRenderers.Add(new ActiveRenderer
                {
                    Renderer = renderer,
                    StartTime = ctrl.Delay,
                    Duration = ctrl.EstimatedDuration,
                });
            }
        }

        // Update active renderers
        for (int i = _activeRenderers.Count - 1; i >= 0; i--)
        {
            var ar = _activeRenderers[i];
            var elapsed = _stateElapsed - ar.StartTime;
            if (elapsed > ar.Duration + 0.5)
            {
                ar.Renderer.Cleanup(_context);
                _activeRenderers.RemoveAt(i);
            }
            else
            {
                ar.Renderer.OnUpdate(_context, elapsed);
            }
        }

        // Update unit positions (camera may have changed)
        _context.UpdateUnitPositions();

        // Check state transition
        if (_stateElapsed >= state.EffectiveDuration)
        {
            foreach (var ar in _activeRenderers)
                ar.Renderer.Cleanup(_context);
            _activeRenderers.Clear();

            _currentStateIndex++;
            _stateElapsed = 0;

            if (_currentStateIndex < _states.Count)
            {
                foreach (var ctrl in _states[_currentStateIndex].Controllers)
                    ctrl.HasStarted = false;
            }
            else
            {
                _isPlaying = false;
            }
        }

        TimeChanged?.Invoke(_globalTime);
    }

    /// <summary>Reload after spell data was edited (resets to time 0).</summary>
    public void Reload()
    {
        Stop();
        ParseStates();
    }

    /// <summary>Re-parse data and restore current playback position.</summary>
    public void RefreshData()
    {
        double savedTime = _globalTime;
        bool wasPlaying = _isPlaying;

        // Cleanup active renderers
        foreach (var ar in _activeRenderers)
            ar.Renderer.Cleanup(_context);
        _activeRenderers.Clear();
        _isPlaying = false;

        // Re-parse
        ParseStates();

        // Restore position
        SeekTo(Math.Min(savedTime, _totalDuration));

        if (wasPlaying)
        {
            _isPlaying = true;
        }
    }

    private static double EstimateCtrlDuration(JsonObject ctrl)
    {
        if (ctrl["duration"] is JsonValue d) return d.GetValue<double>();

        double total = 0;
        foreach (var key in new[] { "expandDuration", "collapseDuration" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        foreach (var key in new[] { "extendDuration", "sustainDuration" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        foreach (var key in new[] { "lungeDuration", "returnDuration" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        foreach (var key in new[] { "zoomInTime", "holdTime", "zoomOutTime" })
            if (ctrl[key] is JsonValue v) total += v.GetValue<double>();
        if (total > 0) return total;

        return 0.05;
    }

    private class StatePlayback
    {
        public string Name = "";
        public double Duration;
        public double EffectiveDuration;
        public double StartTime;
        public readonly List<ControllerPlayback> Controllers = new();
    }

    private class ControllerPlayback
    {
        public string Type = "";
        public double Delay;
        public double EstimatedDuration;
        public JsonObject JsonData = new();
        public bool HasStarted;
    }

    private class ActiveRenderer
    {
        public ControllerRenderer Renderer = null!;
        public double StartTime;
        public double Duration;
    }
}
