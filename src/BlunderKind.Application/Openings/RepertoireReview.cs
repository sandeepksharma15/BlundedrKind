namespace BlunderKind.Application;

public sealed record RepertoireStudy(AnalysisStudyEntry Entry, string Pgn);

public sealed record RepertoireReview(string CardKey, int Level, DateTimeOffset DueAt);
