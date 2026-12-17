using System.Diagnostics.CodeAnalysis;
using System.Globalization;
using System.Text;
using BlunderKind.Domain;

namespace BlunderKind.Rules;

/// <summary>Uses the standard board for all moves except Chess960 castling.</summary>
internal sealed class Chess960Game : IChessGame
{
    private readonly ChessPosition _initial;
    private readonly List<string> _notation = [];
    private ChessGame _board;
    private string _rights;

    public Chess960Game(string fen)
    {
        string[] fields = fen.Split(' ', StringSplitOptions.RemoveEmptyEntries);
        if (fields.Length != 6)
            throw new FormatException("Enter a FEN with six valid fields.");

        _rights = fields[2];
        fields[2] = "-";
        _board = ChessGame.FromFen(string.Join(' ', fields));
        _rights = ValidateRights(_board.Position.ReadPieces(), _rights);
        _initial = Position;
    }

    public ChessPosition Position
    {
        get
        {
            ChessPosition standard = _board.Position;
            string rights = _rights.Length == 0 ? "-" : _rights;
            return standard with { Fen = WithRights(standard.Fen, rights), RepetitionKey = WithRights(standard.RepetitionKey, rights) };
        }
    }

    public ChessOutcome? BoardOutcome
    {
        get
        {
            ChessOutcome? outcome = _board.BoardOutcome;
            return outcome?.Reason == ChessEndReason.Stalemate && ReadCastles().Any() ? null : outcome;
        }
    }

    public bool IsInCheck => _board.IsInCheck;

    public int MoveCount => _notation.Count;

    public string? LastMoveNotation => _notation.Count == 0 ? null : _notation[^1];

    public bool IsCheckmateImpossible(ChessColor color)
        => _rights.Length == 0 ? _board.IsCheckmateImpossible(color) : ChessGame.LacksMatingMaterial(Position.Fen, color);

    public IReadOnlyList<ChessMove> GetLegalMoves() => [.. _board.GetLegalMoves(), .. ReadCastles().Select(castle => castle.Move)];

    public bool TryPlay(ChessMove move)
    {
        if (move.Uci is null)
            return false;

        foreach (Castle castle in ReadCastles())
        {
            if (castle.Move == move)
            {
                PlayCastle(castle);
                return true;
            }
        }

        ChessPosition previous = _board.Position;
        if (!_board.TryPlay(move))
            return false;

        string san = _board.LastMoveNotation!;
        if (_rights.Length > 0)
        {
            bool white = previous.SideToMove == ChessColor.White;
            char movingPiece = previous.ReadPieces()[SquareIndex(move.Uci[0], move.Uci[1])];
            char from = FileRight(move.Uci[0], move.Uci[1]);
            char to = FileRight(move.Uci[2], move.Uci[3]);
            _rights = new([.. _rights.Where(right => right != from && right != to
                && (movingPiece is not ('K' or 'k') || char.IsUpper(right) != white))]);
        }

        _notation.Add(san);
        return true;
    }

    public ChessMove? TryPlaySan(string notation)
    {
        string san = notation.TrimEnd('+', '#').Replace('0', 'O');
        if (san is "O-O" or "O-O-O")
        {
            foreach (Castle castle in ReadCastles())
            {
                if (castle.KingSide == (san == "O-O"))
                {
                    PlayCastle(castle);
                    return castle.Move;
                }
            }

            return null;
        }

        ChessGame preview = ChessGame.FromFen(_board.Position.Fen);
        return preview.TryPlaySan(notation) is { } move && TryPlay(move) ? move : null;
    }

    public bool TryPreview(ChessMove move, [NotNullWhen(true)] out ChessPosition? position)
    {
        Chess960Game preview = new(Position.Fen);
        position = preview.TryPlay(move) ? preview.Position : null;
        return position is not null;
    }

    public string ToPgn()
    {
        string result = BoardOutcome switch
        {
            { Winner: ChessColor.White } => "1-0",
            { Winner: ChessColor.Black } => "0-1",
            not null => "1/2-1/2",
            _ => "*"
        };
        StringBuilder text = new();
        text.AppendLine("[Event \"?\"]").AppendLine("[Site \"?\"]").AppendLine("[Date \"????.??.??\"]")
            .AppendLine("[Round \"?\"]").AppendLine("[White \"?\"]").AppendLine("[Black \"?\"]")
            .AppendLine($"""[Result "{result}"]""").AppendLine("[Variant \"Chess960\"]")
            .AppendLine("[SetUp \"1\"]").AppendLine($"""[FEN "{_initial.Fen}"]""").AppendLine();

        int ply = (_initial.FullmoveNumber - 1) * 2 + (_initial.SideToMove == ChessColor.White ? 0 : 1);
        for (int index = 0; index < _notation.Count; index++, ply++)
        {
            if (ply % 2 == 0)
                text.Append(CultureInfo.InvariantCulture, $"{ply / 2 + 1}. ");
            else if (index == 0)
                text.Append(CultureInfo.InvariantCulture, $"{ply / 2 + 1}... ");
            text.Append(_notation[index]).Append(' ');
        }

        return text.AppendLine(result).ToString();
    }

    private IEnumerable<Castle> ReadCastles()
    {
        if (_rights.Length == 0 || IsInCheck)
            yield break;

        ChessPosition position = _board.Position;
        bool white = position.SideToMove == ChessColor.White;
        if (!_rights.Any(right => char.IsUpper(right) == white))
            yield break;

        char[] pieces = position.ReadPieces();
        int rank = white ? 56 : 0;
        int king = Array.IndexOf(pieces, white ? 'K' : 'k');
        foreach (char right in _rights.Where(right => char.IsUpper(right) == white))
        {
            int rook = rank + char.ToLowerInvariant(right) - 'a';
            bool kingSide = rook > king;
            Castle castle = new(king, rook, rank + (kingSide ? 6 : 2), rank + (kingSide ? 5 : 3));
            if (CanCastle(pieces, castle, white))
                yield return castle;
        }
    }

    private static bool CanCastle(char[] pieces, Castle castle, bool white)
    {
        char king = pieces[castle.King];
        char rook = pieces[castle.Rook];
        pieces[castle.King] = pieces[castle.Rook] = '\0';
        bool clear = IsPathClear(pieces, castle.King, castle.KingTarget)
            && IsPathClear(pieces, castle.Rook, castle.RookTarget);
        pieces[castle.Rook] = rook;

        // The rook stays in place while checking the king's path, then moves for the final attack test.
        bool safe = clear;
        for (int square = castle.King; safe && square != castle.KingTarget; square += Math.Sign(castle.KingTarget - castle.King))
            safe = !IsAttacked(pieces, square, byWhite: !white);

        pieces[castle.Rook] = '\0';
        if (safe)
        {
            pieces[castle.RookTarget] = rook;
            safe = !IsAttacked(pieces, castle.KingTarget, byWhite: !white);
            pieces[castle.RookTarget] = '\0';
        }

        pieces[castle.King] = king;
        pieces[castle.Rook] = rook;
        return safe;
    }

    private static bool IsPathClear(char[] pieces, int from, int to)
    {
        for (int square = Math.Min(from, to); square <= Math.Max(from, to); square++)
        {
            if (pieces[square] != '\0')
                return false;
        }

        return true;
    }

    private static bool IsAttacked(char[] pieces, int square, bool byWhite)
    {
        int row = square / 8;
        int file = square % 8;
        ReadOnlySpan<(int Row, int File)> knights = [(-2, -1), (-2, 1), (-1, -2), (-1, 2), (1, -2), (1, 2), (2, -1), (2, 1)];
        foreach ((int dr, int df) in knights)
        {
            if (At(row + dr, file + df) == 'N')
                return true;
        }

        ReadOnlySpan<(int Row, int File)> rays = [(-1, -1), (-1, 0), (-1, 1), (0, -1), (0, 1), (1, -1), (1, 0), (1, 1)];
        foreach ((int dr, int df) in rays)
        {
            bool diagonal = dr != 0 && df != 0;
            for (int r = row + dr, f = file + df; (uint)r < 8 && (uint)f < 8; r += dr, f += df)
            {
                if (pieces[r * 8 + f] == '\0')
                    continue;

                char attacker = At(r, f);
                if (attacker == 'Q' || attacker == (diagonal ? 'B' : 'R')
                    || (r == row + dr && f == file + df
                        && (attacker == 'K' || (attacker == 'P' && diagonal && dr == (byWhite ? 1 : -1)))))
                {
                    return true;
                }

                break;
            }
        }

        return false;

        char At(int r, int f)
        {
            char piece = (uint)r < 8 && (uint)f < 8 ? pieces[r * 8 + f] : '\0';
            return char.IsUpper(piece) == byWhite ? char.ToUpperInvariant(piece) : '\0';
        }
    }

    private void PlayCastle(Castle castle)
    {
        ChessPosition previous = _board.Position;
        char[] pieces = previous.ReadPieces();
        char king = pieces[castle.King];
        char rook = pieces[castle.Rook];
        pieces[castle.King] = pieces[castle.Rook] = '\0';
        pieces[castle.KingTarget] = king;
        pieces[castle.RookTarget] = rook;
        bool white = previous.SideToMove == ChessColor.White;
        string fen = string.Create(CultureInfo.InvariantCulture,
            $"{WritePlacement(pieces)} {(white ? 'b' : 'w')} - - {previous.HalfmoveClock + 1} {previous.FullmoveNumber + (white ? 0 : 1)}");
        _board = ChessGame.FromFen(fen);
        _rights = new([.. _rights.Where(right => char.IsUpper(right) != white)]);
        string check = IsInCheck ? GetLegalMoves().Count == 0 ? "#" : "+" : "";
        _notation.Add((castle.KingSide ? "O-O" : "O-O-O") + check);
    }

    private static string WritePlacement(char[] pieces)
    {
        StringBuilder fen = new();
        for (int rank = 0; rank < 8; rank++)
        {
            if (rank > 0)
                fen.Append('/');
            int empty = 0;
            foreach (char piece in pieces.AsSpan(rank * 8, 8))
            {
                if (piece == '\0')
                {
                    empty++;
                    continue;
                }

                if (empty > 0)
                    fen.Append((char)('0' + empty));
                empty = 0;
                fen.Append(piece);
            }

            if (empty > 0)
                fen.Append((char)('0' + empty));
        }

        return fen.ToString();
    }

    private static string ValidateRights(char[] pieces, string rights)
    {
        if (rights == "-")
            return "";
        if (rights.Length is 0 or > 4 || rights.Any(right => right is not (>= 'A' and <= 'H' or >= 'a' and <= 'h')))
            throw new FormatException("Use rook-file letters for Chess960 castling rights.");

        HashSet<(bool White, bool KingSide)> sides = [];
        foreach (char right in rights)
        {
            bool white = char.IsUpper(right);
            int rank = white ? 56 : 0;
            int king = Array.IndexOf(pieces, white ? 'K' : 'k');
            int rook = rank + char.ToLowerInvariant(right) - 'a';
            if (king < rank || king >= rank + 8 || pieces[rook] != (white ? 'R' : 'r')
                || !sides.Add((white, rook > king)))
            {
                throw new FormatException("Chess960 castling rights require a king and one rook per side of it on their back rank.");
            }
        }

        return new([.. rights.OrderByDescending(char.IsUpper).ThenByDescending(char.ToLowerInvariant)]);
    }

    private static int SquareIndex(char file, char rank) => ('8' - rank) * 8 + file - 'a';

    private static char FileRight(char file, char rank) => rank switch { '1' => char.ToUpperInvariant(file), '8' => file, _ => '\0' };

    private static string WithRights(string fen, string rights)
    {
        string[] fields = fen.Split(' ');
        fields[2] = rights;
        return string.Join(' ', fields);
    }

    private readonly record struct Castle(int King, int Rook, int KingTarget, int RookTarget)
    {
        public bool KingSide => King < Rook;

        public ChessMove Move => new(string.Create(4, this, static (uci, castle) =>
        {
            uci[0] = (char)('a' + castle.King % 8);
            uci[1] = uci[3] = (char)('8' - castle.King / 8);
            uci[2] = (char)('a' + castle.Rook % 8);
        }));
    }
}
