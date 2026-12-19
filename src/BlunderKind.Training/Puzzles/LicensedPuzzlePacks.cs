using BlunderKind.Domain;

namespace BlunderKind.Training;

public static class LicensedPuzzlePacks
{
    private static readonly Lazy<IReadOnlyList<ChessLesson>> _packs = new(ReadPacks);

    public static IReadOnlyList<ChessLesson> All => _packs.Value;

    private static IReadOnlyList<ChessLesson> ReadPacks()
    {
        using Stream resource = typeof(LicensedPuzzlePacks).Assembly
            .GetManifestResourceStream("BlunderKind.Training.Puzzles.Lichess.tsv")
            ?? throw new InvalidDataException("The bundled puzzle data is missing.");
        using StreamReader reader = new(resource);
        List<LessonExercise> mateInOne = [];
        List<LessonExercise> mateInTwo = [];
        List<LessonExercise> tactics = [];
        while (reader.ReadLine() is { } row)
        {
            if (row.Split('\t') is not [var pack, var id, var rating, var fen, var coordinates, var notation])
                throw new InvalidDataException("A bundled puzzle row is invalid.");

            ChessColor turn = fen.Split(' ', 3)[1] == "w" ? ChessColor.White : ChessColor.Black;
            (List<LessonExercise> exercises, string goal, bool endsInMate) = pack switch
            {
                "mate-one" => (mateInOne, "Find mate in one.", true),
                "mate-two" => (mateInTwo, "Find mate in two.", true),
                "tactics" => (tactics, "Find the tactical continuation.", false),
                _ => throw new InvalidDataException($"Unknown puzzle pack {pack}.")
            };
            LessonPuzzle exercise = new($"{turn} to move. {goal}",
                $"Recorded line {notation}. Lichess puzzle {id} · Rating {rating}.",
                fen, coordinates.Split(' '), endsInMate)
            {
                Source = new(id, rating, notation, turn)
            };
            exercises.Add(exercise);
        }

        return
        [
            new("Mate in one", "Find a checkmating move. Any legal mate counts.", mateInOne),
            new("Mate in two", "Find the first move, then deliver mate after the recorded reply.", mateInTwo),
            new("Tactical combinations", "Find the best move and continue after the recorded reply.", tactics)
        ];
    }
}
