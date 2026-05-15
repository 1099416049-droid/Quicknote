using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuickNote.Models;
using QuickNote.Services;

namespace QuickNote.ViewModels;

public partial class FloatingViewModel : ObservableObject
{
    private NoteService? _noteService;

    public FloatingViewModel()
    {
        // Will be set via property injection from App
    }

    public FloatingViewModel(NoteService noteService)
    {
        _noteService = noteService;
    }

    public void SetServices(NoteService noteService)
    {
        // For property injection when default constructor is used
        _noteService = noteService;
    }

    [ObservableProperty]
    private bool _isExpanded;

    [ObservableProperty]
    private bool _isShowingDetail;

    [ObservableProperty]
    private Note? _detailNote;

    [ObservableProperty]
    private int _selectedTab;

    [ObservableProperty]
    private ObservableCollection<Note> _pinnedNotes = new();

    [ObservableProperty]
    private ObservableCollection<TranslationRecord> _translationRecords = new();

    [ObservableProperty]
    private string _latestTranslation = string.Empty;

    [ObservableProperty]
    private string _latestSourceText = string.Empty;

    [ObservableProperty]
    private ObservableCollection<string> _allTags = new();

    [ObservableProperty]
    private string? _selectedTagFilter;

    [ObservableProperty]
    private ObservableCollection<Note> _tagFilteredNotes = new();

    [RelayCommand]
    public void ToggleExpand()
    {
        IsExpanded = !IsExpanded;
        if (IsExpanded) RefreshData();
        IsShowingDetail = false;
    }

    [RelayCommand]
    public void Collapse()
    {
        IsExpanded = false;
        IsShowingDetail = false;
    }

    public void RefreshData()
    {
        if (_noteService == null) return;
        PinnedNotes = new ObservableCollection<Note>(_noteService.GetPinnedNotes());
        TranslationRecords = new ObservableCollection<TranslationRecord>(_noteService.GetTranslationHistory(10));
        AllTags = new ObservableCollection<string>(_noteService.GetAllTags());
    }

    [RelayCommand]
    public void SwitchTab(string tabIndexStr)
    {
        if (!int.TryParse(tabIndexStr, out var tabIndex)) return;
        SelectedTab = tabIndex;
        IsShowingDetail = false;
    }

    [RelayCommand]
    public void ShowNoteDetail(Note note)
    {
        DetailNote = note;
        IsShowingDetail = true;
    }

    [RelayCommand]
    public void CloseDetail()
    {
        IsShowingDetail = false;
        DetailNote = null;
    }

    [RelayCommand]
    public void FilterByTag(string tag)
    {
        if (_noteService == null) return;
        SelectedTagFilter = tag;
        var notes = _noteService.GetNotes(tag);
        TagFilteredNotes = new ObservableCollection<Note>(notes);
    }

    public void AddTranslation(string source, string translated)
    {
        LatestSourceText = source;
        LatestTranslation = translated;
        var record = new TranslationRecord
        {
            SourceText = source,
            TranslatedText = translated
        };
        _noteService?.SaveTranslation(record);
        TranslationRecords.Insert(0, record);
        SelectedTab = 1;
    }
}
