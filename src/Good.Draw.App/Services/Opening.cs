using Good.Draw.App.Pages;
using Microsoft.Maui.Controls.Shapes;

namespace Good.Draw.App.Services;

/// <summary>Opens saved drawings and finds the one to continue.</summary>
public static class Opening
{
    /// <summary>The drawing that was open last if it is unfinished, otherwise the newest unfinished one.</summary>
    public static async Task<GalleryItem?> LastUnfinishedAsync(PlayerSession player, ArtMode? mode = null)
    {
        var open = (await player.Store.ListAsync()).Where(i => i.Status == GalleryStatus.Ready && i.Record is { IsFinished: false } r && (mode is null || r.ArtMode == mode)).ToList();
        return open.FirstOrDefault(i => i.Id == player.State.LastInProgress) ?? open.FirstOrDefault();
    }

    public static View ContinueRow(GalleryItem item, ArtworkRecord record, Action open)
    {
        var picture = new Image { WidthRequest = 72, HeightRequest = 72, Aspect = Aspect.AspectFit, Source = Thumbnail(item) };
        var text = new Label { FontSize = 16, VerticalOptions = LayoutOptions.Center, FormattedText = new FormattedString { Spans = { new Span { Text = Strings.Continue + "\n", FontAttributes = FontAttributes.Bold }, new Span { Text = record.Title } } } };
        text.SetDynamicResource(Label.TextColorProperty, "FamilyText");
        AutomationProperties.SetIsInAccessibleTree(picture, false);
        AutomationProperties.SetIsInAccessibleTree(text, false);
        var row = new Grid { ColumnDefinitions = [new(GridLength.Auto), new(GridLength.Star)], ColumnSpacing = 14, Padding = 10 };
        row.Add(picture);
        row.Add(text, 1);
        var button = new Button { BackgroundColor = Colors.Transparent, BorderWidth = 0, CornerRadius = 18, AutomationId = "continue" };
        SemanticProperties.SetDescription(button, $"{Strings.Continue}, {record.Title}");
        button.Clicked += (_, _) => open();
        var card = new Border { StrokeShape = new RoundRectangle { CornerRadius = 18 }, StrokeThickness = 1, Content = new Grid { Children = { row, button } } };
        card.SetDynamicResource(VisualElement.BackgroundColorProperty, "FamilySurface");
        card.SetDynamicResource(Border.StrokeProperty, "FamilyOutline");
        return card;
    }

    public static ImageSource? Thumbnail(GalleryItem item) => item.Thumbnail is { } png ? ImageSource.FromStream(() => new MemoryStream(png, writable: false)) : null;

    public static async Task OpenAsync(Page from, PlayerSession player, Guid id)
    {
        string? problem;
        try
        {
            var (artwork, recovered) = await player.Store.LoadAsync(id);
            var session = await Task.Run(() => ArtworkSession.Open(artwork));
            if (!player.IsOpen)
            {
                session.Dispose();
                return;
            }

            await from.Navigation.PushAsync(new EditorPage(player, session, recovered ? Strings.RecoveredMessage : null), player);
            return;
        }
        catch (NewerVersionException)
        {
            problem = Strings.NewerMessage;
        }
        catch (Exception ex) when (ex is IOException or InvalidDataException or UnauthorizedAccessException or ContentException)
        {
            problem = Strings.DamagedMessage;
        }

        if (player.IsOpen)
        {
            await from.DisplayAlertAsync(Strings.CannotOpen, problem, Strings.OK);
        }
    }
}
