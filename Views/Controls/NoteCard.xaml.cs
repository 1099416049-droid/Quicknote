using System.Windows;
using System.Windows.Controls;
using QuickNote.Models;

namespace QuickNote.Views.Controls;

public partial class NoteCard : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty NoteProperty =
        DependencyProperty.Register("Note", typeof(Note), typeof(NoteCard));

    public Note? Note
    {
        get => (Note?)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    public event RoutedEventHandler Click
    {
        add => AddHandler(ClickEvent, value);
        remove => RemoveHandler(ClickEvent, value);
    }

    public static readonly RoutedEvent ClickEvent =
        EventManager.RegisterRoutedEvent("Click", RoutingStrategy.Bubble,
            typeof(RoutedEventHandler), typeof(NoteCard));

    public NoteCard()
    {
        InitializeComponent();
        DataContext = this;
    }

    protected override void OnMouseLeftButtonDown(System.Windows.Input.MouseButtonEventArgs e)
    {
        base.OnMouseLeftButtonDown(e);
        RaiseEvent(new RoutedEventArgs(ClickEvent, this));
    }
}
