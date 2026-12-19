using System.Diagnostics;
using BlunderKind.Application;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    public LocalRatingChange? CompletedRatingChange { get; private set; }
    public bool RatedGameEndedEarly => IsFinished && _settings.Rules == PlayRules.Rated && _played.Count < 2;

    public Task<LocalRatingSummary> ReadLocalRatingsAsync(Guid profileId, CancellationToken cancellationToken)
        => _store.ReadLocalRatingsAsync(profileId, cancellationToken);

    public Task<IReadOnlyDictionary<Guid, LocalRatingChange>> ReadLocalRatingChangesAsync(Guid profileId, CancellationToken cancellationToken)
        => _store.ReadLocalRatingChangesAsync(profileId, cancellationToken: cancellationToken);

    private async Task RefreshCompletedRatingAsync(Guid profileId, ChessGameSave save)
    {
        if (save.Id != _id || CompletedRatingChange is not null || LocalRating.Score(save) is null)
            return;

        try
        {
            IReadOnlyDictionary<Guid, LocalRatingChange> changes = await _store.ReadLocalRatingChangesAsync(profileId, save.Id);
            if (save.Id == _id && Profile?.Id == profileId && CompletedRatingChange is null && changes.TryGetValue(save.Id, out LocalRatingChange? change))
            {
                CompletedRatingChange = change;
                Publish();
            }
        }
        catch (Exception error)
        {
            Debug.WriteLine(error);
        }
    }
}
