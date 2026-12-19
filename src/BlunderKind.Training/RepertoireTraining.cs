using System.Security.Cryptography;
using System.Text;
using BlunderKind.Application;
using BlunderKind.Domain;

namespace BlunderKind.Training;

public sealed record RepertoireCard(string Key, LessonMove Exercise);

public sealed record RepertoireExercise : LessonMove
{
    internal RepertoireExercise(ChessPosition position, string[] moves, string savedNotation)
        : base($"{position.SideToMove} to move. Play a move from your repertoire.",
            moves.Length == 1 ? $"Your saved move is {savedNotation}." : $"Your saved moves are {savedNotation}.",
            position.Fen, moves[0])
    {
        SideToMove = position.SideToMove;
        SavedNotation = savedNotation;
        Alternatives = moves[1..];
    }

    public ChessColor SideToMove { get; }

    public string SavedNotation { get; }
}

public static class RepertoireTraining
{
    private static readonly int[] _days = [1, 3, 7, 14, 30, 60, 120];

    public static IReadOnlyList<RepertoireCard> Build(IEnumerable<(AnalysisStudy Study, ChessColor Side)> studies)
    {
        Dictionary<string, CardPosition> cards = [with(StringComparer.Ordinal)];
        foreach ((AnalysisStudy study, ChessColor side) in studies)
        {
            Stack<AnalysisNode> pending = new();
            pending.Push(study.Root);
            while (pending.TryPop(out AnalysisNode? node))
            {
                foreach (AnalysisNode branch in node.Variations)
                    pending.Push(branch);

                if (node.Position.SideToMove != side || node.Variations.Count == 0)
                    continue;

                string positionKey = node.Position.RepetitionKey;
                if (!cards.TryGetValue(positionKey, out CardPosition? card))
                {
                    card = new(node.Position);
                    cards.Add(positionKey, card);
                }

                foreach (AnalysisNode branch in node.Variations)
                {
                    if (branch.Move is { } move)
                        card.Moves.TryAdd(move.Uci, branch.Notation ?? move.Uci);
                }
            }
        }

        return [.. cards.Values.Select(CreateCard)];
    }

    public static RepertoireReview Schedule(string cardKey, RepertoireReview? previous, bool recalled, DateTimeOffset now)
    {
        if (!recalled)
            return new(cardKey, 0, now.AddMinutes(10));

        int level = Math.Clamp(previous?.Level ?? 0, 0, _days.Length - 1);
        return new(cardKey, Math.Min(level + 1, _days.Length), now.AddDays(_days[level]));
    }

    private static RepertoireCard CreateCard(CardPosition card)
    {
        string[] moves = [.. card.Moves.Keys];
        string identity = card.Position.RepetitionKey + "|" + string.Join(' ', moves);
        string key = Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(identity)));
        string notation = string.Join(", ", card.Moves.Values);
        RepertoireExercise exercise = new(card.Position, moves, notation);
        return new(key, exercise);
    }

    private sealed record CardPosition(ChessPosition Position)
    {
        public SortedDictionary<string, string> Moves { get; } = [with(StringComparer.Ordinal)];
    }
}
