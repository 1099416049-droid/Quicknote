using System.Windows;
using System.Windows.Controls;
using QuickNote.ViewModels;

namespace QuickNote.Views.Controls;

public partial class FloatingBall : System.Windows.Controls.UserControl
{
    public FloatingBall()
    {
        InitializeComponent();
    }

    private void Ball_Click(object sender, RoutedEventArgs e)
    {
        var vm = DataContext as FloatingViewModel;
        vm?.ToggleExpandCommand.Execute(null);
    }
}
