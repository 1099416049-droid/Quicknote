using System.Windows;
using System.Windows.Controls;
using Newtonsoft.Json;
using QuickNote.Helpers;
using QuickNote.Models;
using QuickNote.ViewModels;
using QuickNote.Views;

namespace QuickNote.Views.Controls;

public partial class NoteDetailPanel : System.Windows.Controls.UserControl
{
    public static readonly DependencyProperty NoteProperty =
        DependencyProperty.Register("Note", typeof(Note), typeof(NoteDetailPanel),
            new PropertyMetadata(null, OnNoteChanged));

    public Note? Note
    {
        get => (Note?)GetValue(NoteProperty);
        set => SetValue(NoteProperty, value);
    }

    public NoteDetailPanel()
    {
        InitializeComponent();
    }

    private static void OnNoteChanged(DependencyObject d, DependencyPropertyChangedEventArgs e)
    {
        var panel = d as NoteDetailPanel;
        if (panel == null) return;

        var note = e.NewValue as Note;
        if (note != null)
        {
            panel.TitleBlock.Text = note.Title;
            try
            {
                var tags = JsonConvert.DeserializeObject<string[]>(note.Tags) ?? Array.Empty<string>();
                panel.MetaBlock.Text = $"🏷️ {string.Join(", ", tags)}";
            }
            catch { panel.MetaBlock.Text = ""; }
            panel.ContentBlock.Text = note.Content;
            panel.Dispatcher.BeginInvoke(() => AnimationHelper.SlideFromRight(panel, 360, 250));
        }
    }

    private void Back_Click(object sender, RoutedEventArgs e)
    {
        var window = Window.GetWindow(this);
        if (window is FloatingWindow fw && fw.DataContext is FloatingViewModel vm)
            vm.CloseDetailCommand.Execute(null);
    }

    private void Copy_Click(object sender, RoutedEventArgs e)
    {
        if (Note != null)
            Clipboard.SetText(Note.Content);
    }
}
