namespace Good.Draw.Core;

/// <summary>What the canvas does with a recognized gesture. Positions are in artwork pixels.</summary>
public interface ICanvasActions
{
    /// <summary>Returns false when nothing may start here, for example on ink.</summary>
    bool Begin(Pt art);

    void Move(Pt art);

    void Commit(Pt art);

    void Cancel();

    void ViewChanged();
}

public enum PointerKind
{
    Draw,

    /// <summary>Middle button, or drawing with Space held.</summary>
    Pan,
}

/// <summary>
/// One pointer draws, two pointers move the paper. A second pointer cancels the unfinished mark, and drawing
/// starts again only after every pointer was lifted, so navigation never leaves a ghost line.
/// </summary>
public sealed class CanvasGestures(Viewport viewport, ICanvasActions actions)
{
    private readonly Dictionary<long, Pt> _pointers = [];
    private State _state;
    private long _active;
    private Pt _lastArt;

    private enum State
    {
        Idle,
        Drawing,
        Panning,

        /// <summary>Waiting for all pointers to lift.</summary>
        Settling,
    }

    /// <summary>The Hand tool: a single pointer pans.</summary>
    public bool HandTool { get; set; }

    public bool IsDrawing => _state == State.Drawing;

    /// <summary>While blocked every event is ignored and nothing can start.</summary>
    public bool Blocked { get; private set; }

    public void Down(long id, Pt view, PointerKind kind = PointerKind.Draw)
    {
        if (Blocked || !view.IsFinite)
        {
            return;
        }

        _pointers[id] = view;
        if (_pointers.Count > 1)
        {
            if (_state == State.Drawing)
            {
                actions.Cancel();
            }

            _state = State.Panning;
            return;
        }

        if (kind == PointerKind.Pan || HandTool)
        {
            _state = State.Panning;
            return;
        }

        var art = viewport.ToArt(view);
        _active = id;
        _lastArt = art;
        _state = viewport.Contains(art) && actions.Begin(art) ? State.Drawing : State.Settling;
    }

    public void Move(long id, Pt view)
    {
        if (Blocked || !view.IsFinite || !_pointers.TryGetValue(id, out var before))
        {
            return;
        }

        if (_state == State.Panning)
        {
            Navigate(id, before, view);
        }

        _pointers[id] = view;
        if (_state == State.Drawing && id == _active)
        {
            _lastArt = viewport.ToArt(view);
            actions.Move(_lastArt);
        }
    }

    public void Up(long id, Pt view)
    {
        if (Blocked || !_pointers.Remove(id))
        {
            return;
        }

        if (_state == State.Drawing && id == _active)
        {
            _state = State.Idle;
            actions.Commit(view.IsFinite ? viewport.ToArt(view) : _lastArt);
        }

        Settle();
    }

    /// <summary>The system took the pointer away: the unfinished mark is reverted.</summary>
    public void PointerCanceled(long id)
    {
        if (_pointers.Remove(id) && _state == State.Drawing && id == _active)
        {
            _state = State.Idle;
            actions.Cancel();
        }

        Settle();
    }

    /// <summary>Escape: drops the unfinished mark and ignores the pointer until it lifts.</summary>
    public void CancelMark()
    {
        if (_state == State.Drawing)
        {
            _state = State.Settling;
            actions.Cancel();
        }
    }

    /// <summary>
    /// Stops all input at once. A visible stroke is kept up to its last valid position when
    /// <paramref name="keepMark"/> is true; otherwise it is reverted.
    /// </summary>
    public void Block(bool keepMark)
    {
        if (_state == State.Drawing)
        {
            _state = State.Idle;
            if (keepMark)
            {
                actions.Commit(_lastArt);
            }
            else
            {
                actions.Cancel();
            }
        }

        _pointers.Clear();
        _state = State.Idle;
        Blocked = true;
    }

    public void Unblock() => Blocked = false;

    private void Settle() => _state = _pointers.Count == 0 ? State.Idle : _state == State.Idle ? State.Settling : _state;

    private void Navigate(long id, Pt before, Pt now)
    {
        if (_pointers.Count >= 2)
        {
            // Only the first two pointers steer; a resting palm does not.
            var pair = _pointers.Take(2).ToArray();
            if (pair[0].Key != id && pair[1].Key != id)
            {
                return;
            }

            var other = pair[0].Key == id ? pair[1].Value : pair[0].Value;
            var oldDistance = before.DistanceTo(other);
            viewport.PanBy(Pt.Mid(now, other) - Pt.Mid(before, other));
            if (oldDistance > 8)
            {
                viewport.ZoomAt(Pt.Mid(now, other), now.DistanceTo(other) / oldDistance);
            }
        }
        else
        {
            viewport.PanBy(now - before);
        }

        actions.ViewChanged();
    }
}
