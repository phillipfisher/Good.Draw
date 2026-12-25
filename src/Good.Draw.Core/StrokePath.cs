namespace Good.Draw.Core;

/// <summary>One smoothed piece of a stroke with its distance from the start.</summary>
public readonly record struct StrokeSegment(Pt From, Pt To, double FromArc, double ToArc);

/// <summary>
/// Turns raw pointer positions into evenly spaced segments. Curves run between the midpoints of the input,
/// so sparse events still look smooth, and the first and last positions are always reached.
/// </summary>
public sealed class StrokePath
{
    /// <summary>Far outside any paper, and small enough to keep the arithmetic exact.</summary>
    private const double Limit = 8192;
    private readonly double _spacing;
    private Pt _last;
    private Pt _pen;
    private double _arc;
    private bool _finished;

    public StrokePath(Pt start, double width)
    {
        if (!start.IsFinite)
        {
            throw new ArgumentOutOfRangeException(nameof(start));
        }

        _spacing = Math.Clamp(width / 4, 1.5, 12);
        _last = _pen = Sanitize(start);
    }

    /// <summary>The dot that a tap leaves.</summary>
    public StrokeSegment Start => new(_pen, _pen, 0, 0);

    public IReadOnlyList<StrokeSegment> Add(Pt point)
    {
        if (_finished || !point.IsFinite)
        {
            return [];
        }

        point = Sanitize(point);
        if (point.DistanceTo(_last) < 0.25)
        {
            return [];
        }

        var control = _last;
        var target = Pt.Mid(_last, point);
        var from = _pen;
        var steps = Steps(from.DistanceTo(control) + control.DistanceTo(target));
        var result = new List<StrokeSegment>(steps);
        for (var i = 1; i <= steps; i++)
        {
            var t = (double)i / steps;
            var u = 1 - t;
            Line(result, (from * (u * u)) + (control * (2 * u * t)) + (target * (t * t)));
        }

        _last = point;
        return result;
    }

    /// <summary>Draws the remaining piece up to the last position.</summary>
    public IReadOnlyList<StrokeSegment> Finish()
    {
        var result = new List<StrokeSegment>();
        if (!_finished)
        {
            _finished = true;
            var from = _pen;
            var steps = Steps(from.DistanceTo(_last));
            for (var i = 1; i <= steps && from != _last; i++)
            {
                Line(result, from + ((_last - from) * ((double)i / steps)));
            }
        }

        return result;
    }

    private static Pt Sanitize(Pt p) => new(Math.Clamp(p.X, -Limit, Limit), Math.Clamp(p.Y, -Limit, Limit));

    private int Steps(double length) => Math.Max(1, (int)Math.Ceiling(length / _spacing));

    private void Line(List<StrokeSegment> result, Pt to)
    {
        var arc = _arc + _pen.DistanceTo(to);
        result.Add(new StrokeSegment(_pen, to, _arc, arc));
        _pen = to;
        _arc = arc;
    }
}
