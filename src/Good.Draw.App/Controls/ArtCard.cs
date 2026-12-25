using Microsoft.Maui.Controls.Shapes;

namespace Good.Draw.App.Controls;

/// <summary>A picture with a title that opens something. The whole card is one button.</summary>
public sealed class ArtCard : ContentView
{
    public static readonly BindableProperty SourceProperty = BindableProperty.Create(nameof(Source), typeof(ImageSource), typeof(ArtCard), propertyChanged: (b, _, v) => ((ArtCard)b)._image.Source = (ImageSource?)v);
    public static readonly BindableProperty TitleProperty = BindableProperty.Create(nameof(Title), typeof(string), typeof(ArtCard), propertyChanged: (b, _, v) => ((ArtCard)b)._label.Text = (string?)v);
    public static readonly BindableProperty SpokenProperty = BindableProperty.Create(nameof(Spoken), typeof(string), typeof(ArtCard), propertyChanged: (b, _, v) => SemanticProperties.SetDescription(((ArtCard)b)._button, (string?)v));
    public static readonly BindableProperty KeyProperty = BindableProperty.Create(nameof(Key), typeof(string), typeof(ArtCard), propertyChanged: (b, _, v) =>
    {
        // The ID can be set only once, but list cells are reused.
        if (((ArtCard)b)._button.AutomationId is null)
        {
            ((ArtCard)b)._button.AutomationId = (string?)v;
        }
    });

    private readonly Image _image = new() { Aspect = Aspect.AspectFit };
    private readonly Label _label = new() { FontSize = 15, FontAttributes = FontAttributes.Bold, HorizontalTextAlignment = TextAlignment.Center, VerticalTextAlignment = TextAlignment.Center, MaxLines = 2, LineBreakMode = LineBreakMode.TailTruncation, Margin = new Thickness(4, 0) };
    private readonly Button _button = new() { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = 18 };

    public ArtCard()
    {
        _label.SetDynamicResource(Label.TextColorProperty, "FamilyText");
        AutomationProperties.SetIsInAccessibleTree(_image, false);
        AutomationProperties.SetIsInAccessibleTree(_label, false);
        _button.Clicked += (_, _) => Clicked?.Invoke(this, EventArgs.Empty);
        var grid = new Grid { RowDefinitions = [new(GridLength.Star), new(GridLength.Auto)], RowSpacing = 6, Padding = 10, Children = { _image, _label } };
        Grid.SetRow(_label, 1);
        var border = new Border { StrokeShape = new RoundRectangle { CornerRadius = 18 }, StrokeThickness = 1, Content = new Grid { Children = { grid, _button } } };
        border.SetDynamicResource(BackgroundColorProperty, "FamilySurface");
        border.SetDynamicResource(Border.StrokeProperty, "FamilyOutline");
        Content = border;
    }

    public event EventHandler? Clicked;

    public ImageSource? Source
    {
        get => (ImageSource?)GetValue(SourceProperty);
        set => SetValue(SourceProperty, value);
    }

    public string? Title
    {
        get => (string?)GetValue(TitleProperty);
        set => SetValue(TitleProperty, value);
    }

    public string? Spoken
    {
        get => (string?)GetValue(SpokenProperty);
        set => SetValue(SpokenProperty, value);
    }

    public string? Key
    {
        get => (string?)GetValue(KeyProperty);
        set => SetValue(KeyProperty, value);
    }
}
