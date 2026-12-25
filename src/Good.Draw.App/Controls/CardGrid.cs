namespace Good.Draw.App.Controls;

/// <summary>Square cards in as many columns as fit.</summary>
public sealed class CardGrid : Grid
{
    private readonly double _cardWidth;
    private readonly int _minimumColumns;
    private IReadOnlyList<View> _cards = [];
    private int _columns;
    private double _side;

    public CardGrid(double cardWidth, int minimumColumns = 2)
    {
        _cardWidth = cardWidth;
        _minimumColumns = minimumColumns;
        ColumnSpacing = RowSpacing = 12;
        SizeChanged += (_, _) => Arrange(false);
    }

    public void Show(IReadOnlyList<View> cards)
    {
        _cards = cards;
        Arrange(true);
    }

    private void Arrange(bool changed)
    {
        if (Width <= 0)
        {
            return;
        }

        var columns = Math.Max(_minimumColumns, (int)((Width + ColumnSpacing) / (_cardWidth + ColumnSpacing)));
        var side = Math.Floor((Width - ((columns - 1) * ColumnSpacing)) / columns);
        if (!changed && columns == _columns && Math.Abs(side - _side) < 1)
        {
            return;
        }

        var rebuild = changed || columns != _columns;
        (_columns, _side) = (columns, side);
        foreach (var card in _cards)
        {
            card.HeightRequest = side + 24;
        }

        if (!rebuild)
        {
            return;
        }

        Children.Clear();
        ColumnDefinitions = [.. Enumerable.Range(0, columns).Select(_ => new ColumnDefinition(GridLength.Star))];
        RowDefinitions = [.. Enumerable.Range(0, (_cards.Count + columns - 1) / columns).Select(_ => new RowDefinition(GridLength.Auto))];
        for (var i = 0; i < _cards.Count; i++)
        {
            this.Add(_cards[i], i % columns, i / columns);
        }
    }
}
