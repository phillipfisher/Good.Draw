using Microsoft.Maui.Controls.Shapes;

namespace Good.Draw.App.Controls;

/// <summary>A panel inside the page for choices. It leaves the upper part of the paper visible.</summary>
public sealed class Sheet : ContentView
{
    private readonly Label _title = new();
    private readonly ScrollView _scroll = new();
    private readonly Border _panel;
    private readonly IconButton _close = new() { Icon = Icons.Close, Hint = Strings.Close, Key = "sheet-close" };
    private View? _behind;

    public Sheet()
    {
        IsVisible = false;
        _title.SetDynamicResource(StyleProperty, "Section");
        _title.VerticalOptions = LayoutOptions.Center;
        _close.Clicked += (_, _) => Close();
        var shade = new Button { BackgroundColor = Colors.Black.WithAlpha(0.25f), BorderWidth = 0, CornerRadius = 0 };
        AutomationProperties.SetIsInAccessibleTree(shade, false);
        shade.Clicked += (_, _) => Close();
        var header = new Grid { ColumnDefinitions = [new(GridLength.Star), new(GridLength.Auto)], Children = { _title, _close } };
        Grid.SetColumn(_close, 1);
        var body = new Grid { RowDefinitions = [new(GridLength.Auto), new(GridLength.Star)], RowSpacing = 6, Padding = new Thickness(16, 8, 16, 12), Children = { header, _scroll } };
        Grid.SetRow(_scroll, 1);
        _panel = new Border { StrokeThickness = 1, StrokeShape = new RoundRectangle { CornerRadius = 22 }, Content = body, VerticalOptions = LayoutOptions.End, MaximumWidthRequest = 620 };
        _panel.SetDynamicResource(BackgroundColorProperty, "FamilySurface");
        _panel.SetDynamicResource(Border.StrokeProperty, "FamilyOutline");
        // A margin on the panel itself would be ignored when its content is measured.
        var frame = new Grid { Padding = 8, InputTransparent = true, CascadeInputTransparent = false, Children = { _panel } };
        Content = new Grid { Children = { shade, frame } };
        SizeChanged += (_, _) => Fit();
    }

    public event EventHandler? Closed;

    /// <param name="title">Heading.</param>
    /// <param name="content">What to choose from.</param>
    /// <param name="behind">The rest of the page; screen readers skip it while the sheet is open.</param>
    public void Show(string title, View content, View behind)
    {
        ArgumentNullException.ThrowIfNull(content);
        _title.Text = title;
        _scroll.Content = content;
        _behind = behind;
        AutomationProperties.SetExcludedWithChildren(behind, true);
        IsVisible = true;
        Fit();
        _ = _scroll.ScrollToAsync(0, 0, false);
        Dispatcher.Dispatch(_close.TakeFocus);
    }

    public void Close()
    {
        if (!IsVisible)
        {
            return;
        }

        IsVisible = false;
        _scroll.Content = null;
        if (_behind is not null)
        {
            AutomationProperties.SetExcludedWithChildren(_behind, false);
            _behind = null;
        }

        Closed?.Invoke(this, EventArgs.Empty);
    }

    private void Fit()
    {
        if (Height > 0)
        {
            _panel.MaximumHeightRequest = Math.Max(260, Height * (Height < 500 ? 0.95 : 0.62));
        }
    }
}
