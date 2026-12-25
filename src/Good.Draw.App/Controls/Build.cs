namespace Good.Draw.App.Controls;

/// <summary>Small helpers for views that depend on data.</summary>
public static class Build
{
    /// <summary>Equal columns, filled row by row.</summary>
    public static Grid Tiles(int columns, double spacing, params IEnumerable<View> children)
    {
        var grid = new Grid { ColumnSpacing = spacing, RowSpacing = spacing };
        for (var i = 0; i < columns; i++)
        {
            grid.ColumnDefinitions.Add(new ColumnDefinition(GridLength.Star));
        }

        var index = 0;
        foreach (var child in children)
        {
            if (index % columns == 0)
            {
                grid.RowDefinitions.Add(new RowDefinition(GridLength.Auto));
            }

            grid.Add(child, index % columns, index / columns);
            index++;
        }

        return grid;
    }

    /// <summary>Icon buttons with short labels; fewer beside each other when the system text is large.</summary>
    public static Grid IconTiles(int columns, params IEnumerable<View> children) => Tiles(TextScale.IsLarge ? 2 : columns, 4, children);

    /// <summary>A row that scrolls sideways when it does not fit.</summary>
    public static ScrollView Line(double spacing, params IEnumerable<View> children)
    {
        var row = new HorizontalStackLayout { Spacing = spacing };
        foreach (var child in children)
        {
            row.Add(child);
        }

        return new ScrollView { Orientation = ScrollOrientation.Horizontal, HorizontalScrollBarVisibility = ScrollBarVisibility.Never, Content = row };
    }

    /// <summary>One choice of a filter.</summary>
    public static IconButton Chip(string text, string key, bool selected, Action clicked)
    {
        var chip = new IconButton { Text = text, Key = key, IsRow = true, IsSelected = selected };
        chip.Clicked += (_, _) => clicked();
        return chip;
    }

    public static VerticalStackLayout Column(params IEnumerable<View> children)
    {
        var stack = new VerticalStackLayout { Spacing = 8 };
        foreach (var child in children)
        {
            stack.Add(child);
        }

        return stack;
    }

    public static Label Label(string text, string style)
    {
        var label = new Label { Text = text };
        label.SetDynamicResource(VisualElement.StyleProperty, style);
        return label;
    }

    public static Button Button(string text, string key, Action clicked, bool primary = false)
    {
        var button = new Button { Text = text, AutomationId = key };
        button.SetDynamicResource(VisualElement.StyleProperty, primary ? "FamilyPrimary" : "FamilySecondary");
        button.Clicked += (_, _) => clicked();
        return button;
    }

    public static IconButton Row(string icon, string text, string key, Action clicked)
    {
        var row = new IconButton { Icon = icon, Text = text, Key = key, IsRow = true };
        row.Clicked += (_, _) => clicked();
        return row;
    }

    public static Color ToMaui(this Rgb c) => Color.FromRgb(c.R, c.G, c.B);
}
