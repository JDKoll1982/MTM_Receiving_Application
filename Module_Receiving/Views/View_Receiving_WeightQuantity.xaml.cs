using System;
using System.ComponentModel;
using System.Linq;
using Microsoft.UI.Xaml;
using Microsoft.UI.Xaml.Controls;
using Microsoft.UI.Xaml.Media.Animation;
using Microsoft.UI.Xaml.Media;
using MTM_Receiving_Application.Module_Core.Contracts.Services;
using MTM_Receiving_Application.Module_Receiving.ViewModels;
using Windows.UI.ViewManagement;

namespace MTM_Receiving_Application.Module_Receiving.Views;
public sealed partial class View_Receiving_WeightQuantity : UserControl, IReceivingWorkflowFocusable
{
    private readonly Storyboard _currentTotalReminderStoryboard = new();
    private readonly SolidColorBrush _currentTotalReminderBorderBrush = new(
        Windows.UI.Color.FromArgb(255, 0, 0, 0));
    private bool _isViewLoaded;

    public ViewModel_Receiving_WeightQuantity ViewModel
    {
        get => (ViewModel_Receiving_WeightQuantity)GetValue(ViewModelProperty);
        private set => SetValue(ViewModelProperty, value);
    }

    public static readonly DependencyProperty ViewModelProperty = DependencyProperty.Register(
        nameof(ViewModel),
        typeof(ViewModel_Receiving_WeightQuantity),
        typeof(View_Receiving_WeightQuantity),
        new PropertyMetadata(null)
    );
    private readonly IService_Focus _focusService;
    private readonly IService_AdaptiveLayout _adaptiveLayout;

    public View_Receiving_WeightQuantity(
        ViewModel_Receiving_WeightQuantity viewModel,
        IService_Focus focusService,
        IService_AdaptiveLayout adaptiveLayout
    )
    {
        ArgumentNullException.ThrowIfNull(viewModel);
        ArgumentNullException.ThrowIfNull(focusService);
        ArgumentNullException.ThrowIfNull(adaptiveLayout);

        ViewModel = viewModel;
        _focusService = focusService;
        _adaptiveLayout = adaptiveLayout;
        DataContext = ViewModel;
        this.InitializeComponent();
        ViewModel.AnimationsEnabled = new UISettings().AnimationsEnabled;
        Loaded += View_Receiving_WeightQuantity_Loaded;
        Unloaded += View_Receiving_WeightQuantity_Unloaded;
        InitializeCurrentTotalReminderAnimation();
        CurrentTotalReminderCard.BorderBrush = _currentTotalReminderBorderBrush;
    }

    /// <summary>
    /// Moves focus to the first weight or quantity input whenever guided mode re-enters this step.
    /// </summary>
    public bool FocusForAccess()
    {
        return FocusFirstLoadQuantityInput();
    }

    private bool FocusFirstLoadQuantityInput()
    {
        if (this.Visibility != Visibility.Visible)
        {
            return false;
        }

        var target = FindDescendant<TextBox>(LoadsItemsControl);
        return target is not null && _focusService.TrySetFocus(target);
    }

    /// <summary>
    /// Blocks any keystroke that would put a non-digit character into a weight or quantity box,
    /// so the live Current Total can never be computed from unparseable input.
    /// </summary>
    private void WeightQuantityTextBox_BeforeTextChanging(
        TextBox sender,
        TextBoxBeforeTextChangingEventArgs args
    )
    {
        _ = sender;
        args.Cancel = args.NewText.Any(character => !char.IsDigit(character));
    }

    private void View_Receiving_WeightQuantity_Unloaded(object sender, RoutedEventArgs e)
    {
        _isViewLoaded = false;
        StopCurrentTotalReminderAnimation();
        ViewModel.CurrentTotalCueRequested -= ViewModel_CurrentTotalCueRequested;
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        ViewModel.StepHidden -= ViewModel_StepHidden;
        SizeChanged -= View_Receiving_WeightQuantity_SizeChanged;
    }

    private void View_Receiving_WeightQuantity_Loaded(object sender, RoutedEventArgs e)
    {
        _isViewLoaded = true;
        ViewModel.CurrentTotalCueRequested -= ViewModel_CurrentTotalCueRequested;
        ViewModel.CurrentTotalCueRequested += ViewModel_CurrentTotalCueRequested;
        ViewModel.PropertyChanged -= ViewModel_PropertyChanged;
        ViewModel.PropertyChanged += ViewModel_PropertyChanged;
        ViewModel.StepHidden -= ViewModel_StepHidden;
        ViewModel.StepHidden += ViewModel_StepHidden;
        SizeChanged -= View_Receiving_WeightQuantity_SizeChanged;
        SizeChanged += View_Receiving_WeightQuantity_SizeChanged;
        ApplyAdaptiveLayout();
        ApplyCurrentTotalReminderState();
    }

    private void ViewModel_StepHidden(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        StopCurrentTotalReminderAnimation();
        ApplyCurrentTotalReminderState();
    }

    private void ViewModel_PropertyChanged(object? sender, PropertyChangedEventArgs e)
    {
        _ = sender;
        if (e.PropertyName == nameof(ViewModel_Receiving_WeightQuantity.IsReceiverQuantityMatched))
        {
            ApplyCurrentTotalReminderState();
        }
    }

    private void View_Receiving_WeightQuantity_SizeChanged(object sender, SizeChangedEventArgs e)
    {
        _ = sender;
        _ = e;
        ApplyAdaptiveLayout();
    }

    private void ApplyAdaptiveLayout()
    {
        var state = _adaptiveLayout.ResolveReceivingLayoutState(ActualWidth);
        _ = VisualStateManager.GoToState(this, state, false);
    }

    private void ViewModel_CurrentTotalCueRequested(object? sender, EventArgs e)
    {
        _ = sender;
        _ = e;
        if (_isViewLoaded is false || Visibility != Visibility.Visible)
        {
            return;
        }

        ApplyCurrentTotalReminderState();
        if (ViewModel.ShowStaticCurrentTotal || ViewModel.IsReceiverQuantityMatched)
        {
            return;
        }

        StartCurrentTotalReminderAnimation();
    }

    private void ApplyCurrentTotalReminderState()
    {
        if (ViewModel.IsReceiverQuantityMatched)
        {
            StopCurrentTotalReminderAnimation();
            CurrentTotalReminderCard.BorderBrush = ResolveThemeBrush("SystemFillColorSuccessBrush");
            return;
        }

        CurrentTotalReminderCard.BorderBrush = _currentTotalReminderBorderBrush;
        _currentTotalReminderBorderBrush.Color = ViewModel.ShowStaticCurrentTotal
            ? Windows.UI.Color.FromArgb(255, 204, 0, 0)
            : Windows.UI.Color.FromArgb(255, 0, 0, 0);
    }

    private static Brush ResolveThemeBrush(string resourceKey)
    {
        if (
            Application.Current?.Resources.TryGetValue(resourceKey, out var value) is true
            && value is Brush themeBrush
        )
        {
            return themeBrush;
        }

        return new SolidColorBrush(Windows.UI.Color.FromArgb(255, 16, 137, 62));
    }

    private void InitializeCurrentTotalReminderAnimation()
    {
        var cycle = new ColorAnimationUsingKeyFrames();
        Storyboard.SetTarget(cycle, _currentTotalReminderBorderBrush);
        Storyboard.SetTargetProperty(cycle, "Color");

        // One short cue: black to red and back to rest, then the storyboard ends.
        cycle.KeyFrames.Add(
            new LinearColorKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.Zero),
                Value = Windows.UI.Color.FromArgb(255, 0, 0, 0),
            }
        );
        cycle.KeyFrames.Add(
            new LinearColorKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(200)),
                Value = Windows.UI.Color.FromArgb(255, 204, 0, 0),
            }
        );
        cycle.KeyFrames.Add(
            new LinearColorKeyFrame
            {
                KeyTime = KeyTime.FromTimeSpan(TimeSpan.FromMilliseconds(600)),
                Value = Windows.UI.Color.FromArgb(255, 0, 0, 0),
            }
        );

        _currentTotalReminderStoryboard.Children.Add(cycle);
    }


    private void StartCurrentTotalReminderAnimation()
    {
        _currentTotalReminderStoryboard.Stop();
        _currentTotalReminderStoryboard.Begin();
    }

    private void StopCurrentTotalReminderAnimation()
    {
        _currentTotalReminderStoryboard.Stop();
        _currentTotalReminderBorderBrush.Color = Windows.UI.Color.FromArgb(255, 0, 0, 0);
    }

    private static T? FindDescendant<T>(DependencyObject parent)
        where T : DependencyObject
    {
        var childCount = VisualTreeHelper.GetChildrenCount(parent);
        for (var index = 0; index < childCount; index++)
        {
            var child = VisualTreeHelper.GetChild(parent, index);
            if (child is T match)
            {
                return match;
            }

            var nestedMatch = FindDescendant<T>(child);
            if (nestedMatch != null)
            {
                return nestedMatch;
            }
        }

        return null;
    }
}
