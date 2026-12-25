using Good.Family.Client;
using SkiaSharp.Views.Maui;
using SkiaSharp.Views.Maui.Controls;

namespace Good.Draw.App.Pages;

/// <summary>
/// The paper and its tools, for all five modes. This part holds the drawing, saving and closing;
/// EditorPage.Tools.cs holds the buttons and sheets, EditorPage.Paint.cs draws the screen.
/// </summary>
public sealed partial class EditorPage : PlayerPage, IOpenWork, ICanvasActions
{
    private readonly ArtworkSession _art;
    private readonly ArtMode _mode;
    private readonly Viewport _viewport;
    private readonly CanvasGestures _gestures;
    private readonly SKCanvasView _surface = new() { EnableTouchEvents = true, AutomationId = "canvas" };
    private readonly SemaphoreSlim _saving = new(1, 1);
    private readonly IDispatcherTimer _autosave;
    private readonly string? _notice;
    private Pt _start;
    private bool _foreground = true;
    private bool _blocked;
    private bool _released;
    private bool _leaving;

    public EditorPage(PlayerSession player, ArtworkSession art, string? notice = null)
        : base(player)
    {
        ArgumentNullException.ThrowIfNull(art);
        _art = art;
        _notice = notice;
        _mode = art.Record.ArtMode;
        _viewport = new Viewport(art.Canvas.Width, art.Canvas.Height);
        _gestures = new CanvasGestures(_viewport, this);
        _autosave = Dispatcher.CreateTimer();
        _autosave.Interval = TimeSpan.FromMilliseconds(500);
        _autosave.Tick += (_, _) => OnAutosave();
        _bannerRetry = Build.Button(Strings.TryAgain, "retry-save", () => _ = TrySaveAsync());
        LoadChoices();
        _surface.PaintSurface += OnPaint;
        _surface.Touch += OnTouch;
        FingerPath.Follow(_surface, OnFingerMoved);
        BuildPage();
        Loaded += (_, _) => Attach();
        Unloaded += (_, _) => Detach();
    }

    private bool IsAlive => !_released && Player.IsOpen;

    // ---- Host ----

    public void Block()
    {
        _blocked = true;
        // A line stays as far as it was drawn. A sticker or color that was not released yet does not appear.
        _gestures.Block(keepMark: _tool.IsStroke());
        Body.InputTransparent = true;
    }

    public void Unblock()
    {
        if (_released || _leaving)
        {
            return;
        }

        _blocked = false;
        _gestures.Unblock();
        Body.InputTransparent = false;
    }

    /// <summary>Repeats until nothing is left, because an earlier save may still be running.</summary>
    public async Task SaveAsync(CancellationToken ct)
    {
        await _saving.WaitAsync(ct);
        try
        {
            while (!_released && _art.NeedsSave)
            {
                await _art.SaveAsync(Player.Store, ct);
            }
        }
        finally
        {
            _saving.Release();
        }

        if (!_released && _art.IsStored)
        {
            var id = _art.Record.ArtworkId;
            await Player.ChangeAsync(s => s with { LastInProgress = !_art.Record.IsFinished ? id : s.LastInProgress == id ? null : s.LastInProgress });
        }
    }

    public void Release()
    {
        if (_released)
        {
            return;
        }

        _released = true;
        _autosave.Stop();
        Detach();
        _art.Dispose();
    }

    protected override void OnAppearing()
    {
        base.OnAppearing();
        if (!_released)
        {
            Player.Work = this;
        }
    }

    /// <summary>Normally <see cref="LeaveAsync"/> runs first. This covers any other way the platform removes the page.</summary>
    protected override async void OnNavigatedFrom(NavigatedFromEventArgs args)
    {
        base.OnNavigatedFrom(args);
        if (_leaving || !IsAlive || Navigation.NavigationStack.Contains(this))
        {
            return;
        }

        Block();
        if (await TrySaveAsync())
        {
            _leaving = true;
            if (Player.Work == this)
            {
                Player.Work = null;
            }

            Release();
        }
    }

    private void Attach()
    {
        Detach();
        Family.StateChanged += OnFamilyChanged;
        Theme.Changed += OnThemeChanged;
        if (Window is { } window)
        {
            window.Activated += OnForeground;
            window.Resumed += OnForeground;
            window.Deactivated += OnBackground;
            window.Stopped += OnBackground;
        }
    }

    private void Detach()
    {
        Family.StateChanged -= OnFamilyChanged;
        Theme.Changed -= OnThemeChanged;
        if (Window is { } window)
        {
            window.Activated -= OnForeground;
            window.Resumed -= OnForeground;
            window.Deactivated -= OnBackground;
            window.Stopped -= OnBackground;
        }
    }

    private void OnForeground(object? sender, EventArgs e) => _foreground = true;

    private void OnBackground(object? sender, EventArgs e) => _foreground = false;

    private void OnThemeChanged(object? sender, EventArgs e) => _surface.InvalidateSurface();

    /// <summary>After returning to the app, drawing continues only when the family rules were checked again.</summary>
    private void OnFamilyChanged(object? sender, EventArgs e) => Dispatcher.Dispatch(() =>
    {
        if (_blocked && _foreground && IsAlive && Family.State == FamilyClientState.Playing)
        {
            Unblock();
        }
    });

    // ---- Drawing ----

    bool ICanvasActions.Begin(Pt art)
    {
        if (_blocked || !IsAlive)
        {
            return false;
        }

        _start = art;
        var clip = _mode == ArtMode.ColoringBook && _art.Record.ModeState.StayInLines == true;
        var transforms = _mode == ArtMode.MirrorMagic ? Symmetry.Transforms(_art.Record.ModeState.Pattern ?? Symmetry.Default, _art.Canvas.Width, _art.Canvas.Height) : Symmetry.None;
        var begun = _tool switch
        {
            ToolKind.Fill => true,
            ToolKind.Sticker => CurrentSticker(transforms, clip) is { } sticker && _art.Canvas.BeginSticker(sticker, art),
            _ => _art.Canvas.BeginStroke(new StrokeStyle(_tool, Size, _color, (uint)Random.Shared.Next(), transforms, clip), art),
        };
        _surface.InvalidateSurface();
        return begun;
    }

    void ICanvasActions.Move(Pt art)
    {
        if (_tool == ToolKind.Sticker)
        {
            _art.Canvas.MoveSticker(art);
        }
        else if (_tool.IsStroke())
        {
            _art.Canvas.ContinueStroke(art);
        }

        _surface.InvalidateSurface();
    }

    void ICanvasActions.Commit(Pt art)
    {
        bool changed;
        if (_tool == ToolKind.Fill)
        {
            changed = _art.Canvas.Fill(_start, _color);
        }
        else
        {
            if (_tool == ToolKind.Sticker)
            {
                _art.Canvas.MoveSticker(art);
            }
            else
            {
                _art.Canvas.ContinueStroke(art);
            }

            changed = _art.Canvas.Commit();
        }

        if (changed)
        {
            if (_tool.UsesColor() && (_tool != ToolKind.Sticker || _tint))
            {
                RememberColor();
            }

            ArtChanged();
        }

        _surface.InvalidateSurface();
    }

    void ICanvasActions.Cancel()
    {
        _art.Canvas.Cancel();
        _surface.InvalidateSurface();
    }

    void ICanvasActions.ViewChanged() => _surface.InvalidateSurface();

    private void OnFingerMoved(long id, Pt at)
    {
        if (IsAlive && !_blocked)
        {
            _gestures.Move(id, at);
        }
    }

    private void OnTouch(object? sender, SKTouchEventArgs e)
    {
        if (!IsAlive || _blocked)
        {
            return;
        }

        var at = new Pt(e.Location.X, e.Location.Y);
        switch (e.ActionType)
        {
            case SKTouchAction.Pressed when e.DeviceType != SKTouchDeviceType.Mouse || e.MouseButton is SKMouseButton.Left or SKMouseButton.Middle:
                _gestures.Down(e.Id, at, e.MouseButton == SKMouseButton.Middle || (e.DeviceType == SKTouchDeviceType.Mouse && Shortcuts.IsSpaceDown) ? PointerKind.Pan : PointerKind.Draw);
                break;
            case SKTouchAction.Moved:
                if (!FingerPath.IsSupported)
                {
                    _gestures.Move(e.Id, at);
                }

                break;
            case SKTouchAction.Released:
                _gestures.Up(e.Id, at);
                break;
            case SKTouchAction.Cancelled:
                _gestures.PointerCanceled(e.Id);
                break;
            case SKTouchAction.WheelChanged when !_gestures.IsDrawing:
                _viewport.ZoomAt(at, Math.Pow(1.0015, Math.Clamp(e.WheelDelta, -600, 600)));
                _surface.InvalidateSurface();
                break;
        }

        e.Handled = true;
    }

    /// <summary>Runs one committed change that did not come from a gesture.</summary>
    private void Apply(Func<ArtCanvas, bool> change)
    {
        if (!_blocked && IsAlive && !_art.Canvas.InGesture && change(_art.Canvas))
        {
            ArtChanged();
            _surface.InvalidateSurface();
        }
    }

    private void Undo() => Apply(c => c.Undo());

    private void Redo() => Apply(c => c.Redo());

    private void ArtChanged()
    {
        _art.ArtChanged();
        _doneBar.IsVisible = false;
        ShowStatus(null);
        ShowHistory();
        StartAutosave();
    }

    private void ChangeMode(Func<ModeState, ModeState> change)
    {
        _art.SetModeState(change(_art.Record.ModeState));
        StartAutosave();
        _surface.InvalidateSurface();
        _reference?.InvalidateSurface();
    }

    // ---- Saving and leaving ----

    private void StartAutosave()
    {
        if (!_autosave.IsRunning && !_released)
        {
            _autosave.Start();
        }
    }

    private void OnAutosave()
    {
        if (_released || !_art.Autosave.IsPending)
        {
            _autosave.Stop();
            return;
        }

        if (_art.Autosave.IsDue && !_gestures.IsDrawing && _saving.CurrentCount > 0)
        {
            _ = TrySaveAsync();
        }
    }

    /// <summary>Saves and shows the result. The drawing stays open and unsaved when it fails.</summary>
    private async Task<bool> TrySaveAsync()
    {
        try
        {
            var needed = _art.NeedsSave;
            await SaveAsync(CancellationToken.None);
            if (!_released)
            {
                _banner.IsVisible = false;
                if (needed || _art.IsStored)
                {
                    ShowStatus(_art.Record.IsFinished ? Strings.FinishedSaved : Strings.Saved);
                }
            }

            return true;
        }
        catch (ObjectDisposedException)
        {
            return false;
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or InvalidDataException)
        {
            if (!_released)
            {
                ShowBanner(Strings.SaveFailed, retry: true);
                StartAutosave();
            }

            return false;
        }
    }

    protected override Task GoBackAsync() => LeaveAsync(() => Navigation.PopAsync(Player));

    /// <summary>Saves, closes the drawing and only then changes the page.</summary>
    private Task LeaveAsync(Func<Task> go) => Nav.RunAsync(async () =>
    {
        if (!IsAlive)
        {
            return;
        }

        Block();
        if (!await TrySaveAsync() && !await ConfirmAsync(Strings.SaveFailed, Strings.LeaveMessage, Strings.LeaveAnyway))
        {
            Unblock();
            return;
        }

        if (!IsAlive)
        {
            return;
        }

        _leaving = true;
        await go();
        if (Player.Work == this)
        {
            Player.Work = null;
        }

        Release();
    });

    private async Task DoneAsync()
    {
        if (_blocked || !IsAlive || _art.Canvas.InGesture)
        {
            return;
        }

        Sheet.Close();
        _art.Finish();
        if (!await TrySaveAsync() || !IsAlive)
        {
            return;
        }

        try
        {
            await Player.ReconcileRewardsAsync(CancellationToken.None);
        }
        catch (Exception ex) when (ex is IOException or UnauthorizedAccessException or ObjectDisposedException)
        {
            // The finished drawing itself is stored; its frame is added on the next start.
        }

        if (!IsAlive)
        {
            return;
        }

        _doneBar.IsVisible = true;
        SemanticScreenReader.Default.Announce(Strings.FinishedSaved);
        await Frames.AnnounceAsync(Navigation, Player, Family);
    }

    /// <summary>Replaces this page, so that going back never returns to a closed drawing.</summary>
    private Task ReplaceAsync(Func<Page> next) => LeaveAsync(async () =>
    {
        await Navigation.PushAsync(next(), Player);
        Navigation.RemovePage(this);
    });

    private Task NewDrawingAsync() => _mode == ArtMode.FreeDraw
        ? ReplaceAsync(() => new EditorPage(Player, Studio.FreeDraw()))
        : Previous is PickerPage ? LeaveAsync(() => Navigation.PopAsync(Player)) : ReplaceAsync(() => new PickerPage(Player, _mode));

    private Task ViewGalleryAsync() => Previous is GalleryPage ? LeaveAsync(() => Navigation.PopAsync(Player)) : ReplaceAsync(() => new GalleryPage(Player));

    private Page? Previous => Navigation.NavigationStack.SkipLast(1).LastOrDefault();

    private async Task ExportAsync()
    {
        Sheet.Close();
        if (_blocked || !IsAlive || !await TrySaveAsync() || !IsAlive)
        {
            return;
        }

        using var snapshot = _art.Canvas.Snapshot();
        var result = await PngExport.SaveAsync(snapshot, Titles.ExportFileName(_art.Record.Title, _art.Record.ArtworkId));
        if (result != ExportResult.Canceled)
        {
            await TellAsync(Strings.SavePng, result == ExportResult.Done ? Strings.ExportDone : Strings.ExportFailed);
        }
    }

    protected override bool OnKey(AppKey key, bool control, bool shift)
    {
        if (base.OnKey(key, control, shift))
        {
            return true;
        }

        if (_blocked || Navigation.ModalStack.Count > 0)
        {
            return false;
        }

        switch (key)
        {
            case AppKey.Z when control && shift:
            case AppKey.Y when control:
                Redo();
                return true;
            case AppKey.Z when control:
                Undo();
                return true;
            case AppKey.S when control && shift:
                _ = ExportAsync();
                return true;
            case AppKey.Escape:
                _gestures.CancelMark();
                return true;
            default:
                return false;
        }
    }
}
