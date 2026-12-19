using BlunderKind.Application;
using BlunderKind.Domain;
using BlunderKind.Training;

namespace BlunderKind.UI;

internal sealed partial class PlayBoardViewModel
{
    public async Task<(IReadOnlyList<RepertoireCard> Cards, IReadOnlyList<RepertoireReview> Reviews)> ReadRepertoireTrainingAsync(
        Guid profileId, CancellationToken cancellationToken)
    {
        IReadOnlyList<RepertoireStudy> sources = await _store.ReadRepertoireStudiesAsync(profileId, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<RepertoireReview> reviews = await _store.ReadRepertoireReviewsAsync(profileId, cancellationToken).ConfigureAwait(false);
        IReadOnlyList<RepertoireCard> cards = await Task.Run(() =>
        {
            List<(AnalysisStudy Study, ChessColor Side)> studies = [];
            foreach (RepertoireStudy source in sources)
            {
                cancellationToken.ThrowIfCancellationRequested();
                if (source.Entry.RepertoireSide is ChessColor side)
                {
                    AnalysisStudy study = OpenAnalysisPgn(source.Pgn);
                    if (study.HasOpeningLineFor(side))
                        studies.Add((study, side));
                }
            }

            return RepertoireTraining.Build(studies);
        }, cancellationToken).ConfigureAwait(false);
        return (cards, reviews);
    }

    public Task<bool> SaveRepertoireReviewAsync(Guid profileId, RepertoireReview current, RepertoireReview? previous)
        => _store.SaveRepertoireReviewAsync(profileId, current, previous);
}
