namespace FInterpreter.CodeAnalysis.Syntax;

internal static class SyntaxFacts
{
    public static IEnumerable<SyntaxKind> GetUnaryOperatorKinds()
    {
        var syntaxKinds = (SyntaxKind[])Enum.GetValues(typeof(SyntaxKind));

        foreach (var syntaxKind in syntaxKinds)
        {
            if (GetUnaryOperatorPrecedence(syntaxKind) > 0)
            {
                yield return syntaxKind;
            }
        }
    }

    public static int GetUnaryOperatorPrecedence(this SyntaxKind kind)
    {
        return kind switch
        {
            SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.BangToken or SyntaxKind.TildeToken => 6,
            _ => 0,
        };
    }

    public static IEnumerable<SyntaxKind> GetBinaryOperatorKinds()
    {
        var syntaxKinds = (SyntaxKind[])Enum.GetValues(typeof(SyntaxKind));

        foreach (var syntaxKind in syntaxKinds)
        {
            if (GetBinaryOperatorPrecedence(syntaxKind) > 0)
            {
                yield return syntaxKind;
            }
        }
    }

    public static int GetBinaryOperatorPrecedence(this SyntaxKind kind)
    {
        return kind switch
        {
            SyntaxKind.StarToken or SyntaxKind.ForwardSlashToken => 5,
            SyntaxKind.PlusToken or SyntaxKind.MinusToken => 4,
            SyntaxKind.EqualsEqualsToken or SyntaxKind.BangEqualsToken => 3,
            SyntaxKind.LessThanToken or SyntaxKind.LessThanOrEqualToToken => 3,
            SyntaxKind.GreaterThanToken or SyntaxKind.GreaterThanOrEqualToToken => 3,
            SyntaxKind.AmpersandToken or SyntaxKind.AmpersandAmpersandToken => 2,
            SyntaxKind.PipeToken or SyntaxKind.PipePipeToken or SyntaxKind.CaretToken => 1,
            _ => 0,
        };
    }

    public static SyntaxKind GetKeywordKind(string text)
    {
        return text switch
        {
            "false" => SyntaxKind.FalseKeyword,
            "true" => SyntaxKind.TrueKeyword,
            "let" => SyntaxKind.LetKeyword,
            "const" => SyntaxKind.ConstKeyword,
            "if" => SyntaxKind.IfKeyword,
            "else" => SyntaxKind.ElseKeyword,
            "while" => SyntaxKind.WhileKeyword,
            "for" => SyntaxKind.ForKeyword,
            "to" => SyntaxKind.ToKeyword,
            "continue" => SyntaxKind.ContinueKeyword,
            "break" => SyntaxKind.BreakKeyword,
            "import" => SyntaxKind.ImportKeyword,
            "from" => SyntaxKind.FromKeyword,
            "as" => SyntaxKind.AsKeyword,
            "export" => SyntaxKind.ExportKeyword,
            "function" => SyntaxKind.FunctionKeyword,
            "return" => SyntaxKind.ReturnKeyword,
            "class" => SyntaxKind.ClassKeyword,
            "new" => SyntaxKind.NewKeyword,
            _ => SyntaxKind.IdentifierToken,
        };
    }

    public static string? GetText(SyntaxKind kind)
    {
        return kind switch
        {
            SyntaxKind.OpenParenthesisToken => "(",
            SyntaxKind.CloseParenthesisToken => ")",
            SyntaxKind.OpenBraceToken => "{",
            SyntaxKind.CloseBraceToken => "}",
            SyntaxKind.OpenSquareBracketToken => "[",
            SyntaxKind.CloseSquareBracketToken => "]",
            SyntaxKind.ColonToken => ":",
            SyntaxKind.CommaToken => ",",
            SyntaxKind.PlusToken => "+",
            SyntaxKind.MinusToken => "-",
            SyntaxKind.StarToken => "*",
            SyntaxKind.ForwardSlashToken => "/",
            SyntaxKind.PercentageToken => "%",
            SyntaxKind.TildeToken => "~",
            SyntaxKind.CaretToken => "^",
            SyntaxKind.AmpersandToken => "&",
            SyntaxKind.AmpersandAmpersandToken => "&&",
            SyntaxKind.PipeToken => "|",
            SyntaxKind.PipePipeToken => "||",
            SyntaxKind.BangToken => "!",
            SyntaxKind.EqualsToken => "=",
            SyntaxKind.EqualsEqualsToken => "==",
            SyntaxKind.BangEqualsToken => "!=",
            SyntaxKind.LessThanToken => "<",
            SyntaxKind.LessThanOrEqualToToken => "<=",
            SyntaxKind.GreaterThanToken => ">",
            SyntaxKind.GreaterThanOrEqualToToken => ">=",
            SyntaxKind.PeriodToken => ".",
            SyntaxKind.FalseKeyword => "false",
            SyntaxKind.TrueKeyword => "true",
            SyntaxKind.LetKeyword => "let",
            SyntaxKind.ConstKeyword => "const",
            SyntaxKind.IfKeyword => "if",
            SyntaxKind.ElseKeyword => "else",
            SyntaxKind.WhileKeyword => "while",
            SyntaxKind.ForKeyword => "for",
            SyntaxKind.ToKeyword => "to",
            SyntaxKind.ContinueKeyword => "continue",
            SyntaxKind.BreakKeyword => "break",
            SyntaxKind.ImportKeyword => "import",
            SyntaxKind.FromKeyword => "from",
            SyntaxKind.AsKeyword => "as",
            SyntaxKind.ExportKeyword => "export",
            SyntaxKind.FunctionKeyword => "function",
            SyntaxKind.ReturnKeyword => "return",
            SyntaxKind.ClassKeyword => "class",
            SyntaxKind.NewKeyword => "new",
            SyntaxKind.ElseIfCompound => "else if",
            _ => null,
        };
    }

    public static bool IsOperator(SyntaxKind kind)
    {
        return GetUnaryOperatorKinds().Contains(kind)
               || GetBinaryOperatorKinds().Contains(kind)
               || kind == SyntaxKind.EqualsToken;
    }

    public static bool IsBracket(SyntaxKind kind)
    {
        return kind == SyntaxKind.OpenParenthesisToken
               || kind == SyntaxKind.CloseParenthesisToken
               || kind == SyntaxKind.OpenBraceToken
               || kind == SyntaxKind.CloseBraceToken;
    }

    public static bool IsKeyword(SyntaxKind kind)
    {
        return kind.ToString().EndsWith("Keyword");
    }

    public static bool IsCompound(SyntaxKind kind)
    {
        return kind.ToString().EndsWith("Compound");
    }
}