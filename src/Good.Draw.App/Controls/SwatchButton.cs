using Microsoft.Maui.Controls.Shapes;

namespace Good.Draw.App.Controls;

/// <summary>A round color. The check mark is black or white, whichever is easier to see on it.</summary>
public sealed class SwatchButton : ContentView
{
    private readonly Border _dot;
    private readonly Label _check;
    private readonly Button _button;
    private readonly string _name;

    public SwatchButton(Rgb color, string name, string key, double size, Action clicked)
    {
        Color = color;
        _name = name;
        _check = new Label { FontSize = 20, FontAttributes = FontAttributes.Bold, TextColor = color.CheckMark.ToMaui(), HorizontalOptions = LayoutOptions.Center, VerticalOptions = LayoutOptions.Center };
        AutomationProperties.SetIsInAccessibleTree(_check, false);
        _dot = new Border { WidthRequest = size - 8, HeightRequest = size - 8, StrokeShape = new RoundRectangle { CornerRadius = size / 2 }, BackgroundColor = color.ToMaui(), Content = _check };
        _button = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = (int)(size / 2), AutomationId = key };
        _button.Clicked += (_, _) => clicked();
        WidthRequest = HeightRequest = size;
        HorizontalOptions = LayoutOptions.Center;
        Content = new Grid { Children = { _dot, _button } };
        Show(false);
    }

    public Rgb Color { get; }

    public void Show(bool selected)
    {
        _check.Text = selected ? "✓" : string.Empty;
        _dot.StrokeThickness = selected ? 4 : 1;
        _dot.SetDynamicResource(Border.StrokeProperty, selected ? "DrawFocus" : "FamilyOutline");
        SemanticProperties.SetDescription(_button, selected ? $"{_name}, {Strings.Selected}" : _name);
    }
}
