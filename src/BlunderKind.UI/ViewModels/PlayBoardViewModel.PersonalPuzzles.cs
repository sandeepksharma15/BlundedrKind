using BlunderKind.Application;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    public Task<IReadOnlyList<PersonalPuzzleReview>> ReadPersonalPuzzlesAsync(Guid profileId, CancellationToken cancellationToken)
        => _store.ReadPersonalPuzzlesAsync(profileId, cancellationToken);

    public Task<bool> SavePersonalPuzzleAsync(Guid profileId, PersonalPuzzleReview previous, PersonalPuzzleSchedule schedule)
        => _store.UpdatePersonalPuzzleAsync(profileId, previous, schedule);
}
