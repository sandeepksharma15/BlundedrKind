using System.Diagnostics;
using BlunderKind.Application;
using BlunderKind.Intelligence;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    #region Fields

    private CancellationTokenSource? _blunderAlertSearch;
    private Task _blunderAlertJob = Task.CompletedTask;

    #endregion

    #region Properties

    public bool CanUseBlunderAlerts => IsPractice && BlunderAnalysis is not null;

    public bool BlunderAlertsEnabled => CanUseBlunderAlerts && _settings.BlunderAlertsEnabled;

    public string? BlunderAlert { get; private set; }

    private FindComputerCandidates? BlunderAnalysis => FindMatchEngine(ComputerEngine.StockfishId)?.FindCandidates;

    #endregion

    #region Methods

    public void SetBlunderAlerts(bool enabled)
    {
        if (!CanUseBlunderAlerts || _settings.BlunderAlertsEnabled == enabled)
            return;

        _settings = _settings with { BlunderAlertsEnabled = enabled };
        ClearBlunderAlert();
        _ = PersistAsync();
        Publish();
    }

    private async Task CheckForBlunderAsync(FindComputerCandidates analyze, string[] moves, string notation, Task previousJob)
    {
        using CancellationTokenSource search = new();
        _blunderAlertSearch = search;
        try
        {
            await previousJob;
            search.Token.ThrowIfCancellationRequested();
            search.CancelAfter(TimeSpan.FromSeconds(5));
            BlunderAlertKind? result = await BlunderAlertEvaluator.EvaluateAsync(analyze, moves, search.Token);
            if (_blunderAlertSearch != search || search.IsCancellationRequested || !BlunderAlertsEnabled)
                return;

            BlunderAlert = result switch
            {
                BlunderAlertKind.AllowsForcedMate => $"Blunder alert · {notation} allows forced mate.",
                BlunderAlertKind.LargeEvaluationDrop => $"Blunder alert · {notation} makes the position much worse.",
                _ => null
            };
            if (BlunderAlert is not null)
                Publish();
        }
        catch (Exception error)
        {
            if (!search.IsCancellationRequested)
                Debug.WriteLine(error);
        }
        finally
        {
            if (_blunderAlertSearch == search)
                _blunderAlertSearch = null;
        }
    }

    private void ClearBlunderAlert()
    {
        CancellationTokenSource? search = _blunderAlertSearch;
        _blunderAlertSearch = null;
        search?.Cancel();
        BlunderAlert = null;
    }

    #endregion
}
