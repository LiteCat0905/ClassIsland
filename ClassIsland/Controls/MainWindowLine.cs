using System;
using System.Collections.Generic;
using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.ComponentModel;
using System.IO;
using System.Linq;
using System.Reactive.Linq;
using System.Threading;
using System.Threading.Tasks;
using System.Windows;
using System.Xml.Linq;
using Avalonia;
using Avalonia.Animation;
using Avalonia.Animation.Easings;
using Avalonia.Controls;
using Avalonia.Controls.Metadata;
using Avalonia.Controls.Primitives;
using Avalonia.Controls.Templates;
using Avalonia.Data.Converters;
using Avalonia.Data.Core;
using Avalonia.Input;
using Avalonia.Interactivity;
using Avalonia.Markup.Xaml.Templates;
using Avalonia.Metadata;
using Avalonia.Platform;
using Avalonia.Reactive;
using Avalonia.Rendering.Composition;
using Avalonia.Styling;
using Avalonia.Threading;
using Avalonia.VisualTree;
using ClassIsland.Controls.NotificationEffects;
using ClassIsland.Core;
using ClassIsland.Core.Abstractions;
using ClassIsland.Core.Abstractions.Controls;
using ClassIsland.Core.Abstractions.Services;
using ClassIsland.Core.Abstractions.Services.SpeechService;
using ClassIsland.Core.Assists;
using ClassIsland.Core.Controls;
using ClassIsland.Core.Models.Components;
using ClassIsland.Core.Models.Notification;
using ClassIsland.Models.EventArgs;
using ClassIsland.Platforms.Abstraction;
using ClassIsland.Services;
using ClassIsland.Shared;
using ClassIsland.Shared.Abstraction.Models;
using ClassIsland.Shared.Interfaces;
using ClassIsland.Shared.Models.Notification;
using ClassIsland.Views;
using Linearstar.Windows.RawInput;
using Microsoft.Extensions.Logging;
using Org.BouncyCastle.Bcpg.Sig;
using ReactiveUI;
using SoundFlow.Backends.MiniAudio;
using SoundFlow.Components;
using SoundFlow.Enums;
using SoundFlow.Providers;
using Animation = Avalonia.Animation.Animation;
using Cue = Avalonia.Animation.Cue;
using NotificationRequest = ClassIsland.Core.Models.Notification.NotificationRequest;

namespace ClassIsland.Controls;

// [ContentProperty("Content")]
[TemplatePart(Name = "PART_GridWrapper", Type = typeof(Grid))]
[PseudoClasses(":dock-left", ":dock-right", ":dock-center", ":dock-top", ":dock-bottom",
    ":faded", ":mask-anim", ":mask-covered", ":overlay-anim", ":mask-in", ":overlay-in", ":mask-out", ":overlay-out")]
public class MainWindowLine : ContentControl, INotificationConsumer
{
    public static readonly StyledProperty<bool> HideOnRuleProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(HideOnRule));

    public bool HideOnRule
    {
        get => GetValue(HideOnRuleProperty);
        set => SetValue(HideOnRuleProperty, value);
    }
    
    public static readonly StyledProperty<Core.Models.Ruleset.Ruleset?> HidingRulesProperty = AvaloniaProperty.Register<MainWindowLine, Core.Models.Ruleset.Ruleset?>(
        nameof(HidingRules));

    public Core.Models.Ruleset.Ruleset? HidingRules
    {
        get => GetValue(HidingRulesProperty);
        set => SetValue(HidingRulesProperty, value);
    }
    private IRulesetService RulesetService { get; } = IAppHost.GetService<IRulesetService>();
    public static readonly StyledProperty<bool> IsVisibleInternalProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsVisibleInternal));

    public bool IsVisibleInternal
    {
        get => GetValue(IsVisibleInternalProperty);
        set => SetValue(IsVisibleInternalProperty, value);
    }
    public static readonly RoutedEvent<RoutedEventArgs> LineVisibilityChangedEvent =
        RoutedEvent.Register<MainWindowLine, RoutedEventArgs>(nameof(LineVisibilityChanged),
            RoutingStrategies.Bubble);
    public event EventHandler<RoutedEventArgs> LineVisibilityChanged
    {
        add { AddHandler(LineVisibilityChangedEvent, value); }
        remove { RemoveHandler(LineVisibilityChangedEvent, value); }
    }
    public static readonly StyledProperty<bool> PointerOverProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(PointerOver));

    public bool PointerOver
    {
        get => GetValue(PointerOverProperty);
        set => SetValue(PointerOverProperty, value);
    }

    public static readonly StyledProperty<string> LastStoryboardNameProperty = AvaloniaProperty.Register<MainWindowLine, string>(
        nameof(LastStoryboardName));
    public string LastStoryboardName
    {
        get => GetValue(LastStoryboardNameProperty);
        set => SetValue(LastStoryboardNameProperty, value);
    
}

    public static readonly StyledProperty<bool> IsOverlayOpenProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsOverlayOpen));
    public bool IsOverlayOpen
    {
        get => GetValue(IsOverlayOpenProperty);
        set => SetValue(IsOverlayOpenProperty, value);
    
}
    
    public static readonly StyledProperty<double> BackgroundWidthProperty = AvaloniaProperty.Register<MainWindowLine, double>(
        nameof(BackgroundWidth));

    public double BackgroundWidth
    {
        get => GetValue(BackgroundWidthProperty);
        set => SetValue(BackgroundWidthProperty, value);
    }

    public static readonly StyledProperty<int> WindowDockingLocationProperty = AvaloniaProperty.Register<MainWindowLine, int>(
        nameof(WindowDockingLocation));

    public int WindowDockingLocation
    {
        get => GetValue(WindowDockingLocationProperty);
        set => SetValue(WindowDockingLocationProperty, value);
    }
    
    public static readonly StyledProperty<bool> IsMainLineProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsMainLine));
    public bool IsMainLine
    {
        get => GetValue(IsMainLineProperty);
        set => SetValue(IsMainLineProperty, value);
    
    }

    public static readonly StyledProperty<bool> IsNotificationEnabledProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsNotificationEnabled));

    public bool IsNotificationEnabled
    {
        get => GetValue(IsNotificationEnabledProperty);
        set => SetValue(IsNotificationEnabledProperty, value);
    }
    
    public static readonly StyledProperty<bool> IsMouseInProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsMouseIn));

    public bool IsMouseIn
    {
        get => GetValue(IsMouseInProperty);
        set => SetValue(IsMouseInProperty, value);
    }

    public static readonly StyledProperty<int> LineNumberProperty = AvaloniaProperty.Register<MainWindowLine, int>(
        nameof(LineNumber));
    public int LineNumber
    {
        get => GetValue(LineNumberProperty);
        set => SetValue(LineNumberProperty, value);
    
}

    public static readonly StyledProperty<bool> IsAllComponentsHidProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsAllComponentsHid));
    public bool IsAllComponentsHid
    {
        get => GetValue(IsAllComponentsHidProperty);
        set => SetValue(IsAllComponentsHidProperty, value);
    
}

    public static readonly StyledProperty<bool> IsLineFadedProperty = AvaloniaProperty.Register<MainWindowLine, bool>(
        nameof(IsLineFaded));
    public bool IsLineFaded
    {
        get => GetValue(IsLineFadedProperty);
        set => SetValue(IsLineFadedProperty, value);
    
}

    public static readonly StyledProperty<MainWindowLineSettings> SettingsProperty = AvaloniaProperty.Register<MainWindowLine, MainWindowLineSettings>(
        nameof(Settings));

    public MainWindowLineSettings Settings
    {
        get => GetValue(SettingsProperty);
        set => SetValue(SettingsProperty, value);
    }

    private NotificationContent? _maskContent;

    public static readonly DirectProperty<MainWindowLine, NotificationContent?> MaskContentProperty = AvaloniaProperty.RegisterDirect<MainWindowLine, NotificationContent?>(
        nameof(MaskContent), o => o.MaskContent, (o, v) => o.MaskContent = v);

    public NotificationContent? MaskContent
    {
        get => _maskContent;
        set => SetAndRaise(MaskContentProperty, ref _maskContent, value);
    }

    private NotificationContent? _overlayContent;

    public static readonly DirectProperty<MainWindowLine, double> NotificationMaskProgressProperty =
        AvaloniaProperty.RegisterDirect<MainWindowLine, double>(nameof(NotificationMaskProgress), o => o.NotificationMaskProgress,
            (o, v) => o.NotificationMaskProgress = v);

    private double _notificationMaskProgress;

    public double NotificationMaskProgress
    {
        get => _notificationMaskProgress;
        private set => SetAndRaise(NotificationMaskProgressProperty, ref _notificationMaskProgress, value);
    }

    public static readonly DirectProperty<MainWindowLine, bool> IsNotificationMaskRevealingProperty =
        AvaloniaProperty.RegisterDirect<MainWindowLine, bool>(nameof(IsNotificationMaskRevealing), o => o.IsNotificationMaskRevealing,
            (o, v) => o.IsNotificationMaskRevealing = v);

    private bool _isNotificationMaskRevealing;

    public bool IsNotificationMaskRevealing
    {
        get => _isNotificationMaskRevealing;
        private set => SetAndRaise(IsNotificationMaskRevealingProperty, ref _isNotificationMaskRevealing, value);
    }

    public static readonly DirectProperty<MainWindowLine, bool> IsNotificationMaskVisibleProperty =
        AvaloniaProperty.RegisterDirect<MainWindowLine, bool>(nameof(IsNotificationMaskVisible), o => o.IsNotificationMaskVisible,
            (o, v) => o.IsNotificationMaskVisible = v);

    private bool _isNotificationMaskVisible;

    public bool IsNotificationMaskVisible
    {
        get => _isNotificationMaskVisible;
        private set => SetAndRaise(IsNotificationMaskVisibleProperty, ref _isNotificationMaskVisible, value);
    }

    public static readonly DirectProperty<MainWindowLine, double> NotificationAccentMaskProgressProperty =
        AvaloniaProperty.RegisterDirect<MainWindowLine, double>(nameof(NotificationAccentMaskProgress),
            o => o.NotificationAccentMaskProgress, (o, v) => o.NotificationAccentMaskProgress = v);

    private double _notificationAccentMaskProgress;

    public double NotificationAccentMaskProgress
    {
        get => _notificationAccentMaskProgress;
        private set => SetAndRaise(NotificationAccentMaskProgressProperty, ref _notificationAccentMaskProgress, value);
    }

    public static readonly DirectProperty<MainWindowLine, bool> IsNotificationAccentMaskVisibleProperty =
        AvaloniaProperty.RegisterDirect<MainWindowLine, bool>(nameof(IsNotificationAccentMaskVisible),
            o => o.IsNotificationAccentMaskVisible, (o, v) => o.IsNotificationAccentMaskVisible = v);

    private bool _isNotificationAccentMaskVisible;

    public bool IsNotificationAccentMaskVisible
    {
        get => _isNotificationAccentMaskVisible;
        private set => SetAndRaise(IsNotificationAccentMaskVisibleProperty, ref _isNotificationAccentMaskVisible, value);
    }

    public static readonly DirectProperty<MainWindowLine, bool> IsNotificationAccentMaskRevealingProperty =
        AvaloniaProperty.RegisterDirect<MainWindowLine, bool>(nameof(IsNotificationAccentMaskRevealing),
            o => o.IsNotificationAccentMaskRevealing, (o, v) => o.IsNotificationAccentMaskRevealing = v);

    private bool _isNotificationAccentMaskRevealing;

    public bool IsNotificationAccentMaskRevealing
    {
        get => _isNotificationAccentMaskRevealing;
        private set => SetAndRaise(IsNotificationAccentMaskRevealingProperty, ref _isNotificationAccentMaskRevealing, value);
    }

    public static readonly DirectProperty<MainWindowLine, NotificationContent?> OverlayContentProperty = AvaloniaProperty.RegisterDirect<MainWindowLine, NotificationContent?>(
        nameof(OverlayContent), o => o.OverlayContent, (o, v) => o.OverlayContent = v);

    public NotificationContent? OverlayContent
    {
        get => _overlayContent;
        set => SetAndRaise(OverlayContentProperty, ref _overlayContent, value);
    }

    public static readonly StyledProperty<double> CountdownProgressValueProperty = AvaloniaProperty.Register<MainWindowLine, double>(
        nameof(CountdownProgressValue));

    public double CountdownProgressValue
    {
        get => GetValue(CountdownProgressValueProperty);
        set => SetValue(CountdownProgressValueProperty, value);
    }

    public static readonly StyledProperty<NotificationRequest> CurrentNotificationRequestProperty = AvaloniaProperty.Register<MainWindowLine, NotificationRequest>(
        nameof(CurrentNotificationRequest), new NotificationRequest());

    public NotificationRequest CurrentNotificationRequest
    {
        get => GetValue(CurrentNotificationRequestProperty);
        set => SetValue(CurrentNotificationRequestProperty, value);
    }

    private bool _isOverlayOpen = false;
    private bool _isUnloading = false;
    private CancellationTokenSource? _notificationAnimationCancellation;
    private int _notificationAnimationVersion;
    
    private DateTime _firstProcessNotificationsTime = DateTime.MinValue;

    private INotificationHostService NotificationHostService { get; } = IAppHost.GetService<INotificationHostService>();

    private Queue<NotificationPlayingTicket> _notificationQueue = new();

    private List<NotificationPlayingTicket> _notificationPlayingTickets = [];

    private bool _isLoadCompleted = false;

    private bool _isTemplateApplied = false;

    private MainWindow? _mainWindow;

    public MainWindow MainWindow => _mainWindow ??= this.GetVisualRoot() as MainWindow ??
        this.FindAncestorOfType<MainWindow>() ??
        throw new InvalidOperationException("MainWindowLine is not attached to MainWindow.");

    public SettingsService SettingsService { get; } = IAppHost.GetService<SettingsService>();

    private DispatcherTimer TouchInFadingTimer { get; set; } = new();

    private ILogger<MainWindowLine> Logger { get; } = IAppHost.GetService<ILogger<MainWindowLine>>();

    private IComponentsService ComponentsService { get; } = IAppHost.GetService<IComponentsService>();

    private IExactTimeService ExactTimeService { get; } = IAppHost.GetService<IExactTimeService>();

    private ISpeechService SpeechService { get; } = IAppHost.GetService<ISpeechService>();

    private ITopmostEffectPlayer TopmostEffectWindow { get; } = IAppHost.GetService<ITopmostEffectPlayer>();

    private IAudioService AudioService { get; } = IAppHost.GetService<IAudioService>();

    private Grid? GridWrapper;
    
    private PixelPoint _centerPointCache = new PixelPoint(0, 0);

    private object TopmostLock { get; } = new();

    public static FuncValueConverter<double, Thickness> DoubleToThicknessTopConverter { get; } =
        new(x => new Thickness(0, x, 0, 0));
    
    public static FuncValueConverter<double, Thickness> DoubleToThicknessBottomConverter { get; } =
        new(x => new Thickness(0, 0, 0, x));

    private ObservableCollection<ComponentSettings>? _prevSubscription;

    public MainWindowLine()
    {
        Loaded += OnLoaded;
        Unloaded += OnUnloaded;
        ComponentPresenter.ComponentVisibilityChangedEvent.AddClassHandler(typeof(MainWindowLine), 
            UpdateVisibilityState, RoutingStrategies.Bubble);
        this.GetObservable(HidingRulesProperty).Subscribe(new AnonymousObserver<Core.Models.Ruleset.Ruleset?>(_ => UpdateRuleState()));
        this.GetObservable(HideOnRuleProperty).Subscribe(new AnonymousObserver<bool>(_ => UpdateRuleState()));
        this.GetObservable(WindowDockingLocationProperty)
            .Skip(1)
            .Subscribe(_ => UpdateStyleStates());
        this.GetObservable(IsMouseInProperty)
            .Skip(1)
            .Subscribe(_ => UpdateFadeStatus());
        this.GetObservable(PointerOverProperty)
            .Subscribe(_ => UpdateFadeStatus());
        this.GetObservable(SettingsProperty)
            .Subscribe(_ =>
            {
                if (Settings == null)
                {
                    return;
                }

                if (_prevSubscription != null)
                {
                    _prevSubscription.CollectionChanged -= ChildrenOnCollectionChanged;
                }

                _prevSubscription = Settings.Children;
                Settings.Children.CollectionChanged += ChildrenOnCollectionChanged;
                UpdateHiddenState();
            });
        this.GetObservable(IsVisibleProperty).Subscribe(_ =>
        {
            if (!IsVisible)
            {
                return;
            }

            PlayFadeInAnimation(this);
        });
        UpdateStyleStates();
    }
    private void UpdateRuleState()
    {
        if (HideOnRule)
        {
            CheckHideRule();
            RulesetService.StatusUpdated += RulesetServiceOnStatusUpdated;
        }
        else
        {
            RulesetService.StatusUpdated -= RulesetServiceOnStatusUpdated;
            IsVisibleInternal = true;
        }
        UpdateHiddenState();
    }
    private void RulesetServiceOnStatusUpdated(object? sender, EventArgs e)
    {
        CheckHideRule();
        UpdateHiddenState();
    }

    private void CheckHideRule()
    {
        if (!HideOnRule)
        {
            return;
        }
        if (HidingRules != null && RulesetService.IsRulesetSatisfied(HidingRules))
        {
            IsVisibleInternal = false;
        }
        else
        {
            IsVisibleInternal = true;
        }
    }
    private static void PlayFadeInAnimation(Control control)
    {
        if (IThemeService.AnimationLevel < 2)
        {
            return;
        }
        
        var compositionVisual = ElementComposition.GetElementVisual(control);
        if (compositionVisual == null)
        {
            return;
        }
        var compositor = compositionVisual.Compositor;
        var anim = compositor.CreateScalarKeyFrameAnimation();
        anim.InsertKeyFrame(0f, 0f);
        anim.InsertKeyFrame(1f, 1f, Easing.Parse("0.25, 1, 0.5, 1"));
        anim.Duration = TimeSpan.FromMilliseconds(250);
        anim.Target = nameof(compositionVisual.Opacity);
        compositionVisual.StartAnimation(nameof(compositionVisual.Opacity), anim);
    }

    private void ChildrenOnCollectionChanged(object? sender, NotifyCollectionChangedEventArgs e)
    {
        UpdateHiddenState();
    }

    private void UpdateHiddenState()
    {
        IsAllComponentsHid = Settings?.Children
            .Any(x => x.IsVisible) == false;
        if (Settings != null) Settings.IsVisible = IsVisibleInternal;
    }

    private void UpdateStyleStates()
    {
        PseudoClasses.Set(":dock-left", WindowDockingLocation is 0 or 3);
        PseudoClasses.Set(":dock-center", WindowDockingLocation is 1 or 4);
        PseudoClasses.Set(":dock-right", WindowDockingLocation is 2 or 5);
        PseudoClasses.Set(":dock-top", WindowDockingLocation is 0 or 1 or 2);
        PseudoClasses.Set(":dock-bottom", WindowDockingLocation is 3 or 4 or 5);
    }

    private void UpdateVisibilityState(object? sender, RoutedEventArgs args)
    {
        UpdateHiddenState();
        RaiseEvent(new RoutedEventArgs(LineVisibilityChangedEvent));
    }

    private void OnLoaded(object? sender, RoutedEventArgs e)
    {
        _isUnloading = false;
        _mainWindow = this.GetVisualRoot() as MainWindow ?? this.FindAncestorOfType<MainWindow>() ??
            throw new InvalidOperationException("MainWindowLine is not attached to MainWindow.");
        MainWindow.MousePosChanged += MainWindowOnMousePosChanged;
        MainWindow.RawInputEvent += MainWindowOnRawInputEvent;
        MainWindow.MainWindowAnimationEvent += MainWindowOnMainWindowAnimationEvent;
        SettingsService.Settings.PropertyChanged += SettingsOnPropertyChanged;
        UpdateHiddenState();
        UpdateFadeStatus();
        NotificationHostService.RegisterNotificationConsumer(this, Settings.IsMainLine ? -1 : LineNumber);
        if (Settings != null)
        {
            Settings.PropertyChanged -= MySettingsOnPropertyChanged;
            Settings.PropertyChanged += MySettingsOnPropertyChanged;
        }
        
        UpdateStyles();
        _isLoadCompleted = true;
    }

    private void OnUnloaded(object? sender, RoutedEventArgs e)
    {
        _isUnloading = true;
        MainWindow.MousePosChanged -= MainWindowOnMousePosChanged;
        MainWindow.RawInputEvent -= MainWindowOnRawInputEvent;
        MainWindow.MainWindowAnimationEvent -= MainWindowOnMainWindowAnimationEvent;
        SettingsService.Settings.PropertyChanged -= SettingsOnPropertyChanged;
        NotificationHostService.UnregisterNotificationConsumer(this);
        if (Settings != null)
        {
            Settings.PropertyChanged -= MySettingsOnPropertyChanged;
        }
        foreach (var ticket in _notificationPlayingTickets)
        {
            ticket.Cancel();
            Logger.LogTrace("Cancelled ticket id={}, {}", ticket.GetHashCode(), ticket.Request);
        }
        _notificationAnimationCancellation?.Cancel();
        _notificationAnimationCancellation?.Dispose();
        _notificationAnimationCancellation = null;
        ResetNotificationMaskState();
        _notificationQueue.Clear();
        _notificationPlayingTickets.Clear();
    }
    
    private void MySettingsOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        UpdateStyles();
    }

    private void UpdateStyles()
    {
        if (Settings == null || !IsLoaded) 
            return;
        MainWindowCustomizableNodeHelper.ApplyStyles(this, Settings);

        if (Settings.IslandSeparationMode != 0)
        {
            SetValue(MainWindowStylesAssist.IsIslandSeperatedProperty, Settings.IslandSeparationMode == 2);
        }
        else
        {
            ClearValue(MainWindowStylesAssist.IsIslandSeperatedProperty);
        }
    }

    private void SettingsOnPropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        if (e.PropertyName is nameof(SettingsService.Settings.IsMouseInFadingReversed)
            or nameof(SettingsService.Settings.IsMouseInFadingEnabled))
        {
            UpdateFadeStatus();
        }
    }

    private void UpdateFadeStatus()
    {
        var mouseIn = OperatingSystem.IsMacOS() ? PointerOver : IsMouseIn;
        IsLineFaded =
            SettingsService.Settings.IsMouseInFadingEnabled &&
            (mouseIn ^ SettingsService.Settings.IsMouseInFadingReversed);
    }

    private void MainWindowOnMainWindowAnimationEvent(object? sender, MainWindowAnimationEventArgs e)
    {
        if (!IsMainLine)
        {
            return;
        }
        // BeginStoryboard(e.StoryboardName);
    }

    private void MainWindowOnRawInputEvent(object? sender, RawInputEventArgs e)
    {
        switch (e.Data)
        {
            case RawInputDigitizerData digitizerData:
            {
                var contacts = digitizerData.Contacts;
                //Logger.LogTrace("TOUCH {}", string.Join(", ", contacts.ToList().Select(x => $"({x.X}, {x.Y} + {x.Width})")));
                var r = IsMouseIn =
                    contacts.ToList().Exists(x => GetMouseStatusByPos(new Point(x.X, x.Y)));
                if (SettingsService.Settings.TouchInFadingDurationMs > 0 && r)
                {
                    TouchInFadingTimer.Stop();
                    TouchInFadingTimer.Interval = TimeSpan.FromMilliseconds(SettingsService.Settings.TouchInFadingDurationMs);
                    TouchInFadingTimer.Start();
                }

                if (!r)
                {
                    TouchInFadingTimer.Stop();
                }
                break;
            }
            case RawInputMouseData mouseData:
                //Logger.LogTrace("MOUSE ({}, {}) {}", mouseData.Mouse.LastX, mouseData.Mouse.LastY, mouseData.Mouse.Buttons);
                //if (TouchInFadingTimer.IsEnabled)
                TouchInFadingTimer.Stop();
                UpdateMouseStatus();
                break;
        }
    }

    private void UpdateMouseStatus()
    {
        // if (PresentationSource.FromVisual(this) == null)
        // {
        //     return;
        // }

        try
        {
            var ptr = PlatformServices.WindowPlatformService.GetMousePos();
            IsMouseIn = GetMouseStatusByPos(ptr);
        }
        catch (Exception ex)
        {
            Logger.LogError(ex, "无法更新鼠标状态。");
        }
    }

    private void MainWindowOnMousePosChanged(object? sender, MousePosChangedEventArgs e)
    {
        IsMouseIn = GetMouseStatusByPos(e.Pos);
    }

    protected override void OnApplyTemplate(TemplateAppliedEventArgs e)
    {
        Logger.LogTrace("已应用控件模板");
        if (this.GetTemplateChildren().OfType<Grid>().FirstOrDefault(x => x.Name == "PART_GridWrapper") is { } wrapper)
        {
            if (GridWrapper is not null)
            {
                GridWrapper.SizeChanged -= WrapperOnSizeChanged;
            }
            GridWrapper = wrapper;
            wrapper.SizeChanged += WrapperOnSizeChanged;
            wrapper.Loaded += GridWrapperOnLoaded;
        }
        base.OnApplyTemplate(e);
    }

    private void GridWrapperOnLoaded(object? sender, RoutedEventArgs e)
    {
        if (GridWrapper != null)
        {
            GridWrapper.Loaded -= GridWrapperOnLoaded;
            GridWrapper.Unloaded -= GridWrapperOnUnloaded;
            GridWrapper.Unloaded += GridWrapperOnUnloaded;
        }
    }

    private void GridWrapperOnUnloaded(object? sender, RoutedEventArgs e)
    {
        if (GridWrapper != null)
        {
            GridWrapper.Unloaded -= GridWrapperOnUnloaded;
            GridWrapper.Loaded -= GridWrapperOnLoaded;
            GridWrapper.Loaded += GridWrapperOnLoaded;
        }

        Logger.LogTrace("GridWrapper Unloaded");
        _isTemplateApplied = false;
    }

    private async void WrapperOnSizeChanged(object? sender, SizeChangedEventArgs e)
    {
        BackgroundWidth = e.NewSize.Width;
    }

    private void ResetNotificationMaskState()
    {
        _notificationAnimationVersion++;
        PseudoClasses.Set(":mask-anim", false);
        PseudoClasses.Set(":mask-covered", false);
        PseudoClasses.Set(":mask-in", false);
        PseudoClasses.Set(":mask-out", false);
        IsNotificationAccentMaskVisible = false;
        IsNotificationAccentMaskRevealing = false;
        NotificationAccentMaskProgress = 0;
        IsNotificationMaskVisible = false;
        IsNotificationMaskRevealing = false;
        NotificationMaskProgress = 0;
    }

    private async Task AnimateProgressAsync(Action<double> setProgress, int duration, int version,
        CancellationToken cancellationToken)
    {
        if (IThemeService.AnimationLevel < 1)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotificationAnimationInvalid(version);
            setProgress(1);
            return;
        }

        setProgress(0);
        var start = DateTime.UtcNow;
        while (true)
        {
            cancellationToken.ThrowIfCancellationRequested();
            ThrowIfNotificationAnimationInvalid(version);
            var linearProgress = Math.Clamp((DateTime.UtcNow - start).TotalMilliseconds / duration, 0, 1);
            var progress = linearProgress * linearProgress * (3 - 2 * linearProgress);
            setProgress(progress);
            if (linearProgress >= 1)
            {
                return;
            }

            await Task.Delay(8, cancellationToken);
        }
    }

    private void ThrowIfNotificationAnimationInvalid(int version)
    {
        if (version != _notificationAnimationVersion || _isUnloading)
        {
            throw new OperationCanceledException();
        }
    }

    private async Task<Task> CoverNotificationMaskAsync(CancellationToken cancellationToken)
    {
        var version = ++_notificationAnimationVersion;
        IsNotificationAccentMaskVisible = false;
        IsNotificationAccentMaskRevealing = false;
        NotificationAccentMaskProgress = 0;
        IsNotificationMaskVisible = true;
        IsNotificationMaskRevealing = false;
        PseudoClasses.Set(":mask-anim", true);
        PseudoClasses.Set(":mask-in", false);
        PseudoClasses.Set(":mask-out", false);
        PseudoClasses.Set(":mask-covered", false);

        var whiteDuration = IThemeService.AnimationLevel >= 2 ? 360 : 420;
        var accentDuration = IThemeService.AnimationLevel >= 2 ? 520 : 600;
        var accentDelay = IThemeService.AnimationLevel < 1 ? 0 : (int)(whiteDuration * 2 / 3d);
        var accentTask = ShowNotificationAccentMaskAsync(
            accentDelay,
            accentDuration,
            version,
            cancellationToken);

        await AnimateProgressAsync(progress => NotificationMaskProgress = progress, whiteDuration, version,
            cancellationToken);
        ThrowIfNotificationAnimationInvalid(version);
        PseudoClasses.Set(":mask-covered", true);
        return accentTask;
    }

    private async Task ShowNotificationAccentMaskAsync(
        int delay,
        int duration,
        int version,
        CancellationToken cancellationToken)
    {
        if (delay > 0)
        {
            await Task.Delay(delay, cancellationToken);
        }

        ThrowIfNotificationAnimationInvalid(version);
        IsNotificationAccentMaskRevealing = false;
        IsNotificationAccentMaskVisible = true;
        await AnimateProgressAsync(
            progress => NotificationAccentMaskProgress = progress,
            duration,
            version,
            cancellationToken);
        ThrowIfNotificationAnimationInvalid(version);
    }

    private async Task RevealNotificationMaskAsync(CancellationToken cancellationToken)
    {
        var version = ++_notificationAnimationVersion;
        PseudoClasses.Set(":mask-covered", false);
        IsNotificationMaskVisible = true;
        IsNotificationMaskRevealing = false;
        IsNotificationAccentMaskVisible = true;
        IsNotificationAccentMaskRevealing = true;
        PseudoClasses.Set(":mask-anim", true);
        PseudoClasses.Set(":mask-in", false);
        PseudoClasses.Set(":mask-out", false);

        var accentDuration = IThemeService.AnimationLevel >= 2 ? 520 : 600;
        var whiteDuration = IThemeService.AnimationLevel >= 2 ? 520 : 600;
        var accentTask = AnimateProgressAsync(progress => NotificationAccentMaskProgress = progress, accentDuration, version, cancellationToken);
        if (IThemeService.AnimationLevel >= 1)
        {
            await Task.Delay(260, cancellationToken);
        }
        ThrowIfNotificationAnimationInvalid(version);

        IsNotificationMaskRevealing = true;
        var whiteTask = AnimateProgressAsync(progress => NotificationMaskProgress = progress, whiteDuration, version, cancellationToken);
        await Task.WhenAll(accentTask, whiteTask);
        ThrowIfNotificationAnimationInvalid(version);

        IsNotificationAccentMaskVisible = false;
        IsNotificationAccentMaskRevealing = false;
        NotificationAccentMaskProgress = 0;
        IsNotificationMaskVisible = false;
        IsNotificationMaskRevealing = false;
        NotificationMaskProgress = 0;
        PseudoClasses.Set(":mask-anim", false);
        PseudoClasses.Set(":mask-out", false);
    }

    private bool GetMouseStatusByPos(Point ptr)
    {
        if (GridWrapper == null || !GridWrapper.IsAttachedToVisualTree())
        {
            return false;
        }
        MainWindow.GetCurrentDpi(out var dpiX, out var dpiY);
        var scale = SettingsService.Settings.Scale;
        //Debug.WriteLine($"Window: {Left * dpiX} {Top * dpiY};; Cursor: {ptr.X} {ptr.Y} ;; dpi: {dpiX}");
        var root = GridWrapper.PointToScreen(new Point(0, 0));
        var cx = root.X;
        var cy = root.Y;
        var cw = GridWrapper.Bounds.Width * dpiX * scale;
        var ch = GridWrapper.Bounds.Height * dpiY * scale;
        var cr = cx + cw;
        var cb = cy + ch;

        return (cx <= ptr.X && cy <= ptr.Y && ptr.X <= cr && ptr.Y <= cb);
    }

    public void ReceiveNotifications(IReadOnlyList<NotificationPlayingTicket> notificationRequests)
    {
        if (_isUnloading)
        {
            foreach (var ticket in notificationRequests)
            {
                ticket.Cancel();
            }
            return;
        }
        foreach (var newRequest in notificationRequests)
        {
            _notificationQueue.Enqueue(newRequest);
            _notificationPlayingTickets.Add(newRequest);
        }

        ProcessNotification();
    }
    
    private void PreProcessNotificationContent(NotificationContent content)
    {
        if (content.ContentTemplateResourceKey != null && 
            this.TryFindResource(content.ContentTemplateResourceKey, out var template))
        {
            content.ContentTemplate = template as DataTemplate;
        }
    }
    
    private PixelPoint GetCenter()
    {
        // 在切换组件配置时可能出现找不到 GridWrapper 的情况，此时要使用上一次的数值
        if (GridWrapper?.GetVisualRoot() == null)
        {
            return _centerPointCache;
        }
        var p = GridWrapper?.PointToScreen(new Point(GridWrapper.Bounds.Width / 2, GridWrapper.Bounds.Height / 2));
        if (p == null)
        {
            return _centerPointCache;
        }
        return _centerPointCache = p.Value;
    }

    private async void ProcessNotification()
    {
        if (_isUnloading)
        {
            return;
        }
        if (_isOverlayOpen)
        {
            return;
        }
        _isOverlayOpen = true;  // 上锁

        var notificationsShowed = false;

        if (_firstProcessNotificationsTime == DateTime.MinValue)
            _firstProcessNotificationsTime = ExactTimeService.GetCurrentLocalDateTime();
        if (!SettingsService.Settings.IsNotificationEnabled ||
            (ExactTimeService.GetCurrentLocalDateTime() - _firstProcessNotificationsTime <= TimeSpan.FromSeconds(10) &&
             App.ApplicationCommand.Quiet) // 静默启动
           )
        {
            NotificationHostService.RequestQueue.Clear();
        }

        CancellationTokenSource? stopNotificationSoundCts = null;
        while (_notificationQueue.Count > 0)
        {
            var ticket = _notificationQueue.Dequeue();
            _notificationPlayingTickets.Add(ticket);
            var request = CurrentNotificationRequest = ticket.Request;
            var settings = ticket.Settings;
            Logger.LogTrace("nid = {notificationId}, tid={ticketId}", request.GetHashCode(), ticket.GetHashCode());
            
            var mask = request.MaskContent;
            var overlay = request.OverlayContent;
            Logger.LogInformation("处理通知请求：{} {}", request.MaskContent, request.OverlayContent);
            var cancellationToken = request.CancellationTokenSource.Token;

            PreProcessNotificationContent(mask);

            try
            {
                if (request.MaskContent.Duration > TimeSpan.Zero && !cancellationToken.IsCancellationRequested)
                {
                    _notificationAnimationCancellation?.Cancel();
                    _notificationAnimationCancellation?.Dispose();
                    _notificationAnimationCancellation = CancellationTokenSource.CreateLinkedTokenSource(cancellationToken);
                    var animationToken = _notificationAnimationCancellation.Token;
                    PseudoClasses.Set(":mask-anim", false);
                    PseudoClasses.Set(":overlay-out", false);
                    PseudoClasses.Set(":mask-in", false);
                    PseudoClasses.Set(":mask-out", false);
                    PseudoClasses.Set(":mask-covered", false);
                    notificationsShowed = true;
                    MaskContent = request.MaskContent;  // 加载 Mask 元素
                    if (settings.IsNotificationTopmostEnabled && SettingsService.Settings.AllowNotificationTopmost)
                    {
                        MainWindow.AcquireTopmostLock(TopmostLock);
                    }
                    else
                    {
                        MainWindow.ReleaseTopmostLock(TopmostLock);
                    }
                    
                    PseudoClasses.Set(":overlay-anim", false);
                    var accentMaskTask = await CoverNotificationMaskAsync(animationToken);

                    if (overlay is null || cancellationToken.IsCancellationRequested || overlay.Duration <= TimeSpan.Zero)
                    {
                        PseudoClasses.Set(":overlay-anim", true);
                        PseudoClasses.Set(":overlay-in", false);
                        PseudoClasses.Set(":overlay-out", true);
                    }
                    else
                    {
                        PreProcessNotificationContent(overlay);
                        OverlayContent = overlay;
                        PseudoClasses.Set(":overlay-anim", false);
                        PseudoClasses.Set(":overlay-out", false);
                        PseudoClasses.Set(":overlay-in", true);
                    }

                    // 播放提醒特效
                    if (settings.IsNotificationEffectEnabled && SettingsService.Settings.AllowNotificationEffect &&
                        !IsAllComponentsHid && SettingsService.Settings.IsMainWindowVisible && !request.MaskSession.HasSoundsPlayed)
                    {
                        var center = GetCenter();
                        TopmostEffectWindow.PlayEffect(new RippleEffect(center, MaskContent.Color));
                    }

                    var maskTask = ticket.ProcessMask();
                    await Task.WhenAll(accentMaskTask, maskTask);
                    await RevealNotificationMaskAsync(animationToken);

                    if (overlay is not null && !cancellationToken.IsCancellationRequested && overlay.Duration > TimeSpan.Zero)
                    {
                        await ticket.ProcessOverlay();
                    }
                }
            }
            catch (OperationCanceledException)
            {
                Logger.LogTrace("CANCELLED! tid={ticketId}, {}", ticket.GetHashCode(), request);
            }

            if (_isUnloading)
            {
                break;
            }

            if (NotificationHostService.RequestQueue.Count + _notificationQueue.Count < 1 && notificationsShowed)
            {
                PseudoClasses.Set(":overlay-anim", true);
                PseudoClasses.Set(":mask-out", true);
                PseudoClasses.Set(":mask-in", false);
                PseudoClasses.Set(":overlay-out", true);
                PseudoClasses.Set(":overlay-in", false);
            }
            
            _notificationPlayingTickets.Remove(ticket);
            _notificationAnimationCancellation?.Dispose();
            _notificationAnimationCancellation = null;
            var notifications = NotificationHostService.PullNotificationRequests();
            foreach (var newRequest in notifications)
            {
                _notificationQueue.Enqueue(newRequest);
                _notificationPlayingTickets.Add(newRequest);
            }
        }

        OverlayContent = null;
        MaskContent = null;
        ResetNotificationMaskState();
        _isOverlayOpen = false;
        if (stopNotificationSoundCts?.IsCancellationRequested == false)
        {
            await stopNotificationSoundCts.CancelAsync();
        }
        stopNotificationSoundCts?.Dispose();
        MainWindow.ReleaseTopmostLock(TopmostLock);
    }

    public int QueuedNotificationCount => _notificationQueue.Count;
    public bool AcceptsNotificationRequests => IsNotificationEnabled && !IsAllComponentsHid && !_isOverlayOpen && !_isUnloading;
}
