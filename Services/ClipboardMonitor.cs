using System.Windows;

namespace QuickNote.Services;

public class ClipboardMonitor : IDisposable
{
    private CancellationTokenSource? _cts;
    private readonly TranslationService _translationService;
    private readonly Action<string, string> _onTranslated;
    private string? _lastText;

    public ClipboardMonitor(TranslationService translationService, Action<string, string> onTranslated)
    {
        _translationService = translationService;
        _onTranslated = onTranslated;
    }

    public void Start()
    {
        _cts = new CancellationTokenSource();
        var token = _cts.Token;
        Task.Run(() => MonitorLoop(token), token);
    }

    public void Stop()
    {
        _cts?.Cancel();
        _cts?.Dispose();
        _cts = null;
    }

    private async Task MonitorLoop(CancellationToken ct)
    {
        while (!ct.IsCancellationRequested)
        {
            try
            {
                await Task.Delay(500, ct);
                if (!Clipboard.ContainsText()) continue;

                var text = string.Empty;
                var gotText = await Application.Current.Dispatcher.InvokeAsync(() =>
                {
                    try { text = Clipboard.GetText(); return true; }
                    catch { return false; }
                });

                if (!gotText || string.IsNullOrEmpty(text) || text == _lastText) continue;
                _lastText = text;

                if (TranslationService.IsEnglish(text))
                {
                    var translated = await Task.Run(() => _translationService.Translate(text), ct);
                    if (!string.IsNullOrEmpty(translated))
                    {
                        await Application.Current.Dispatcher.InvokeAsync(() =>
                            _onTranslated?.Invoke(text, translated));
                    }
                }
            }
            catch (OperationCanceledException) { break; }
            catch { /* ignore clipboard exceptions */ }
        }
    }

    public void Dispose()
    {
        Stop();
    }
}
