using Microsoft.Maui.Controls.Shapes;
using Path = Microsoft.Maui.Controls.Shapes.Path;

namespace Good.Draw.App.Controls;

/// <summary>
/// An icon with an optional label. The transparent native button on top gives it focus, keyboard and
/// screen reader behavior; the selected state is a ring and a filled background and is also spoken.
/// </summary>
public sealed class IconButton : ContentView
{
    private static readonly PathGeometryConverter Converter = new();
    private readonly Border _border = new() { StrokeShape = new RoundRectangle { CornerRadius = 14 }, StrokeThickness = 2, Padding = new Thickness(6, 4) };
    private readonly Path _icon = new() { StrokeThickness = 2, StrokeLineCap = PenLineCap.Round, StrokeLineJoin = PenLineJoin.Round, WidthRequest = 24, HeightRequest = 24, HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
    private readonly Label _label = new() { FontSize = 12, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center, MaxLines = 2, LineBreakMode = LineBreakMode.WordWrap, IsVisible = false };
    private readonly Button _button = new() { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = 14, Padding = 0 };
    private readonly StackLayout _stack = new() { HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center, Spacing = 2 };

    public IconButton()
    {
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        AutomationProperties.SetIsInAccessibleTree(_icon, false);
        _icon.IsVisible = false;
        _stack.Add(_icon);
        _stack.Add(_label);
        _border.Content = _stack;
        Content = new Grid { Children = { _border, _button } };
        _button.Clicked += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        MinimumWidthRequest = MinimumHeightRequest = 48;
        Refresh();
    }

    public event EventHandler? Clicked;

    public string Icon
    {
        get;
        set
        {
            field = value;
            _icon.IsVisible = value.Length > 0;
            if (value.Length > 0)
            {
                _icon.Data = (Geometry)Converter.ConvertFromInvariantString(value)!;
            }
        }
    } = string.Empty;

    /// <summary>Visible label, and the spoken name unless <see cref="Hint"/> is set.</summary>
    public string? Text
    {
        get;
        set
        {
            field = value;
            _label.Text = value;
            _label.IsVisible = value is not null;
            Refresh();
        }
    }

    /// <summary>Spoken name.</summary>
    public string? Hint
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    }

    /// <summary>Stable name for UI tests.</summary>
    public string Key
    {
        get => _button.AutomationId;
        set => _button.AutomationId = value;
    }

    public bool IsSelected
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    }

    /// <summary>Speaks "on" and "off" instead of "selected".</summary>
    public bool IsToggle
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    }

    /// <summary>The main action of a page.</summary>
    public bool IsPrimary
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    }

    /// <summary>A filled icon, for size dots.</summary>
    public bool IsSolid
    {
        get;
        set
        {
            field = value;
            Refresh();
        }
    }

    /// <summary>Icon and label in one row.</summary>
    public bool IsRow
    {
        get;
        set
        {
            field = value;
            _stack.Orientation = value ? StackOrientation.Horizontal : StackOrientation.Vertical;
            _stack.Spacing = value ? 8 : 2;
            _stack.HorizontalOptions = value ? LayoutOptions.Start : LayoutOptions.Center;
            _label.FontSize = value ? 16 : 12;
            _label.HorizontalTextAlignment = value ? TextAlignment.Start : TextAlignment.Center;
            _border.Padding = value ? new Thickness(12, 8) : new Thickness(6, 4);
        }
    }

    public void TakeFocus() => _button.Focus();

    protected override void OnPropertyChanged(string? propertyName = null)
    {
        base.OnPropertyChanged(propertyName);
        if (propertyName == nameof(IsEnabled))
        {
            Opacity = IsEnabled ? 1 : 0.35;
        }
    }

    private void Refresh()
    {
        // The base constructor can raise property changes before the fields exist.
        if (_border is null || _button is null)
        {
            return;
        }

        if (IsSelected)
        {
            _border.SetDynamicResource(Border.StrokeProperty, "DrawFocus");
        }
        else
        {
            _border.RemoveDynamicResource(Border.StrokeProperty);
            _border.Stroke = Colors.Transparent;
        }

        var background = IsPrimary ? "FamilyAccent" : IsSelected ? "DrawSelected" : null;
        if (background is null)
        {
            _border.RemoveDynamicResource(BackgroundColorProperty);
            _border.BackgroundColor = Colors.Transparent;
        }
        else
        {
            _border.SetDynamicResource(BackgroundColorProperty, background);
        }

        var color = IsPrimary ? "FamilyOnAccent" : "FamilyText";
        _icon.SetDynamicResource(Shape.StrokeProperty, color);
        if (IsSolid)
        {
            _icon.SetDynamicResource(Shape.FillProperty, color);
        }

        _label.SetDynamicResource(Label.TextColorProperty, color);
        _label.FontAttributes = IsSelected || IsPrimary ? FontAttributes.Bold : FontAttributes.None;
        var name = Hint ?? Text ?? string.Empty;
        SemanticProperties.SetDescription(_button, IsToggle ? $"{name}, {(IsSelected ? Strings.On : Strings.Off)}" : IsSelected ? $"{name}, {Strings.Selected}" : name);
    }
}
