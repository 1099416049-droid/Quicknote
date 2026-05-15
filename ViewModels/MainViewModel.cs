using System.Collections.ObjectModel;
using CommunityToolkit.Mvvm.ComponentModel;
using CommunityToolkit.Mvvm.Input;
using QuickNote.Models;
using QuickNote.Services;

namespace QuickNote.ViewModels;

public partial class MainViewModel : ObservableObject
{
    private readonly NoteService _noteService;

    public MainViewModel(NoteService noteService)
    {
        _noteService = noteService;
        LoadNotes();
        LoadTags();
    }

    // --- Note list ---
    [ObservableProperty] private ObservableCollection<Note> _notes = new();
    [ObservableProperty] private Note? _selectedNote;
    [ObservableProperty] private string _searchText = string.Empty;
    [ObservableProperty] private string? _selectedTag;

    // --- Editor ---
    [ObservableProperty] private string _editTitle = string.Empty;
    [ObservableProperty] private string _editContent = string.Empty;
    [ObservableProperty] private string _editTags = string.Empty;
    [ObservableProperty] private bool _editIsPinned;

    // --- Tags ---
    [ObservableProperty] private ObservableCollection<string> _tags = new();

    // --- Vault ---
    [ObservableProperty] private bool _isVaultUnlocked;
    [ObservableProperty] private string _vaultPassword = string.Empty;
    [ObservableProperty] private bool _showVaultUnlockDialog;

    // --- View mode ---
    [ObservableProperty] private bool _isVaultMode;

    public void LoadNotes()
    {
        var notes = _noteService.GetNotes(SelectedTag, SearchText);
        Notes = new ObservableCollection<Note>(notes);
    }

    public void LoadTags()
    {
        var allTags = _noteService.GetAllTags();
        Tags = new ObservableCollection<string>(allTags);
    }

    partial void OnSearchTextChanged(string value) => LoadNotes();
    partial void OnSelectedTagChanged(string? value) => LoadNotes();

    partial void OnSelectedNoteChanged(Note? value)
    {
        if (value == null)
        {
            EditTitle = EditContent = EditTags = string.Empty;
            EditIsPinned = false;
            return;
        }
        EditTitle = value.Title;
        EditContent = value.Content;
        EditTags = value.Tags;
        EditIsPinned = value.IsPinned;
    }

    [RelayCommand]
    private void NewNote()
    {
        var note = new Note { Title = "New Note", Content = string.Empty, Tags = "[]" };
        _noteService.SaveNote(note);
        LoadNotes();
        SelectedNote = note;
    }

    [RelayCommand]
    private void SaveNote()
    {
        if (SelectedNote == null) return;
        SelectedNote.Title = EditTitle;
        SelectedNote.Content = EditContent;
        SelectedNote.Tags = EditTags;
        SelectedNote.IsPinned = EditIsPinned;

        if (IsVaultMode && IsVaultUnlocked)
            _noteService.SaveVaultNote(SelectedNote);
        else
            _noteService.SaveNote(SelectedNote);

        LoadNotes();
        LoadTags();
    }

    [RelayCommand]
    private void DeleteNote()
    {
        if (SelectedNote == null) return;
        _noteService.DeleteNote(SelectedNote.Id);
        SelectedNote = null;
        LoadNotes();
        LoadTags();
    }

    [RelayCommand]
    private void TogglePin()
    {
        if (SelectedNote == null) return;
        EditIsPinned = !EditIsPinned;
        SaveNote();
    }

    [RelayCommand]
    private void FilterByTag(string tag)
    {
        SelectedTag = (SelectedTag == tag) ? null : tag;
    }

    [RelayCommand]
    private void ShowAllNotes()
    {
        SelectedTag = null;
        IsVaultMode = false;
        LoadNotes();
    }

    [RelayCommand]
    private void ShowPinnedNotes()
    {
        var pinned = _noteService.GetPinnedNotes();
        Notes = new ObservableCollection<Note>(pinned);
    }

    [RelayCommand]
    private void UnlockVault()
    {
        if (_noteService.UnlockVault(VaultPassword))
        {
            IsVaultUnlocked = true;
            IsVaultMode = true;
            ShowVaultUnlockDialog = false;
            VaultPassword = string.Empty;
            var vaultNotes = _noteService.GetVaultNotes();
            Notes = new ObservableCollection<Note>(vaultNotes);
        }
    }

    [RelayCommand]
    private void ShowVault()
    {
        if (IsVaultUnlocked)
        {
            IsVaultMode = true;
            var vaultNotes = _noteService.GetVaultNotes();
            Notes = new ObservableCollection<Note>(vaultNotes);
        }
        else
        {
            ShowVaultUnlockDialog = true;
        }
    }

    [RelayCommand]
    private void LockVault()
    {
        _noteService.LockVault();
        IsVaultUnlocked = false;
        IsVaultMode = false;
        LoadNotes();
    }
}
