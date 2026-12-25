using Microsoft.Maui.Controls.Shapes;

namespace Good.Draw.App.Controls;

/// <summary>One sticker in the row or grid that takes the place of the colors.</summary>
public sealed class StickerButton : ContentView
{
    private readonly Border _frame;
    private readonly Button _button;
    private readonly string _name;

    public StickerButton(string id, string name, ImageSource picture, double size, Action clicked)
    {
        Id = id;
        _name = name;
        var image = new Image { Source = picture, Aspect = Aspect.AspectFit };
        AutomationProperties.SetIsInAccessibleTree(image, false);
        _frame = new Border { StrokeShape = new RoundRectangle { CornerRadius = 12 }, Padding = 3, Content = image };
        _frame.SetDynamicResource(BackgroundColorProperty, "FamilySurface");
        _button = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = 12, AutomationId = "pick-" + id };
        _button.Clicked += (_, _) => clicked();
        WidthRequest = HeightRequest = size;
        HorizontalOptions = LayoutOptions.Center;
        Content = new Grid { Children = { _frame, _button } };
        Show(false);
    }

    public new string Id { get; }

    public void Show(bool selected)
    {
        _frame.StrokeThickness = selected ? 4 : 1;
        _frame.SetDynamicResource(Border.StrokeProperty, selected ? "DrawFocus" : "FamilyOutline");
        SemanticProperties.SetDescription(_button, selected ? $"{_name}, {Strings.Selected}" : _name);
    }
}
