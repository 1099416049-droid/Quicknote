using System.Windows;
using System.Windows.Input;
using QuickNote.Helpers;
using QuickNote.Models;
using QuickNote.ViewModels;

namespace QuickNote.Views;

public partial class FloatingWindow : Window
{
    public FloatingWindow()
    {
        InitializeComponent();
    }

    private void Ball_MouseDown(object sender, MouseButtonEventArgs e)
    {
        var vm = DataContext as FloatingViewModel;
        if (vm == null) return;

        if (!vm.IsExpanded)
        {
            // Toggle expand on click (not drag)
            vm.ToggleExpandCommand.Execute(null);
            if (vm.IsExpanded) SetExpandedSize();
        }
    }

    public void EnableDrag()
    {
        BallControl.MouseLeftButtonDown += (s, e) =>
        {
            var vm = DataContext as FloatingViewModel;
            if (vm != null && !vm.IsExpanded && e.ClickCount == 1)
            {
                DragMove();
            }
        };
    }

    private void ClosePanel_Click(object sender, RoutedEventArgs e)
    {
        var vm = DataContext as FloatingViewModel;
        if (vm == null) return;

        AnimationHelper.FadeOut(ExpandedPanel, 150, () =>
        {
            Dispatcher.Invoke(() =>
            {
                vm.CollapseCommand.Execute(null);
                SetBallSize();
                ExpandedPanel.Visibility = Visibility.Collapsed;
                BallControl.Visibility = Visibility.Visible;
            });
        });
    }

    private void OpenMainWindow_Click(object sender, RoutedEventArgs e)
    {
        var mainWindow = Application.Current.MainWindow;
        if (mainWindow != null)
        {
            mainWindow.Show();
            mainWindow.WindowState = WindowState.Normal;
            mainWindow.Activate();
        }
    }

    private void NoteCard_Click(object sender, RoutedEventArgs e)
    {
        // Find the NoteCard that was clicked
        Note? note = null;
        if (e.OriginalSource is FrameworkElement el)
        {
            // Walk up the visual tree to find the NoteCard
            var current = el;
            while (current != null)
            {
                if (current.DataContext is Note n)
                {
                    note = n;
                    break;
                }
                current = current.Parent as FrameworkElement;
            }
        }

        if (note != null)
        {
            var vm = DataContext as FloatingViewModel;
            vm?.ShowNoteDetailCommand.Execute(note);
        }
    }

    protected override void OnDeactivated(EventArgs e)
    {
        base.OnDeactivated(e);
        var vm = DataContext as FloatingViewModel;
        if (vm != null && vm.IsExpanded)
        {
            AnimationHelper.FadeOut(ExpandedPanel, 120, () =>
            {
                Dispatcher.Invoke(() =>
                {
                    vm.CollapseCommand.Execute(null);
                    SetBallSize();
                    ExpandedPanel.Visibility = Visibility.Collapsed;
                    BallControl.Visibility = Visibility.Visible;
                });
            });
        }
    }

    private void SetBallSize() { Width = 44; Height = 44; }
    public void SetExpandedSize()
    {
        Width = 380; Height = 520;
        BallControl.Visibility = Visibility.Collapsed;
        ExpandedPanel.Visibility = Visibility.Visible;
        AnimationHelper.ElasticGrow(ExpandedPanel, 0.7, 1.0, 300);
        AnimationHelper.FadeIn(ExpandedPanel, 200);
    }
}
