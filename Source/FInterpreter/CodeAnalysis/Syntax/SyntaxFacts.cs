namespace FInterpreter.CodeAnalysis.Syntax;

/// <summary>
/// Provides facts and helper methods for syntax kinds, tokens, keywords, and operator precedence.
/// </summary>
internal static class SyntaxFacts
{
    /// <summary>
    /// Maps single-character tokens to their corresponding <see cref="SyntaxKind"/>.
    /// </summary>
    public static readonly Dictionary<char, SyntaxKind> SingleCharTokens = new()
    {
        ['\0'] = SyntaxKind.EndOfFileToken,
        [';'] = SyntaxKind.EndOfLineToken,
        ['('] = SyntaxKind.OpenParenthesisToken,
        [')'] = SyntaxKind.CloseParenthesisToken,
        ['{'] = SyntaxKind.OpenBraceToken,
        ['}'] = SyntaxKind.CloseBraceToken,
        ['['] = SyntaxKind.OpenSquareBracketToken,
        [']'] = SyntaxKind.CloseSquareBracketToken,
        [':'] = SyntaxKind.ColonToken,
        [','] = SyntaxKind.CommaToken,
        ['+'] = SyntaxKind.PlusToken,
        ['-'] = SyntaxKind.MinusToken,
        ['*'] = SyntaxKind.StarToken,
        ['/'] = SyntaxKind.ForwardSlashToken,
        ['%'] = SyntaxKind.PercentageToken,
        ['~'] = SyntaxKind.TildeToken,
        ['^'] = SyntaxKind.CaretToken,
        ['&'] = SyntaxKind.AmpersandToken,
        ['|'] = SyntaxKind.PipeToken,
        ['='] = SyntaxKind.EqualsToken,
        ['!'] = SyntaxKind.BangToken,
        ['<'] = SyntaxKind.LessThanToken,
        ['>'] = SyntaxKind.GreaterThanToken,
        ['.'] = SyntaxKind.PeriodToken
    };

    /// <summary>
    /// Maps multi-character tokens to their corresponding <see cref="SyntaxKind"/>.
    /// </summary>
    public static readonly Dictionary<string, SyntaxKind> MultiCharTokens = new()
    {
        ["&&"] = SyntaxKind.AmpersandAmpersandToken,
        ["||"] = SyntaxKind.PipePipeToken,
        ["=="] = SyntaxKind.EqualsEqualsToken,
        ["!="] = SyntaxKind.BangEqualsToken,
        ["<="] = SyntaxKind.LessThanOrEqualToToken,
        [">="] = SyntaxKind.GreaterThanOrEqualToToken
    };

    /// <summary>
    /// Maps keyword strings to their corresponding <see cref="SyntaxKind"/>.
    /// </summary>
    public static Dictionary<string, SyntaxKind> Keywords = new()
    {
        ["false"] = SyntaxKind.FalseKeyword,
        ["true"] = SyntaxKind.TrueKeyword,
        ["let"] = SyntaxKind.LetKeyword,
        ["const"] = SyntaxKind.ConstKeyword,
        ["if"] = SyntaxKind.IfKeyword,
        ["else"] = SyntaxKind.ElseKeyword,
        ["while"] = SyntaxKind.WhileKeyword,
        ["for"] = SyntaxKind.ForKeyword,
        ["to"] = SyntaxKind.ToKeyword,
        ["continue"] = SyntaxKind.ContinueKeyword,
        ["break"] = SyntaxKind.BreakKeyword,
        ["import"] = SyntaxKind.ImportKeyword,
        ["from"] = SyntaxKind.FromKeyword,
        ["as"] = SyntaxKind.AsKeyword,
        ["export"] = SyntaxKind.ExportKeyword,
        ["function"] = SyntaxKind.FunctionKeyword,
        ["return"] = SyntaxKind.ReturnKeyword,
        ["class"] = SyntaxKind.ClassKeyword,
        ["new"] = SyntaxKind.NewKeyword
    };

    /// <summary>
    /// Maps compound keyword strings to their corresponding <see cref="SyntaxKind"/>.
    /// </summary>
    private static readonly Dictionary<string, SyntaxKind> Compounds =
        new() { ["else if"] = SyntaxKind.ElseIfCompound };

    /// <summary>
    /// Contains all <see cref="SyntaxKind"/> values that are unary operators.
    /// </summary>
    private static readonly HashSet<SyntaxKind> UnaryOperatorKinds =
        [.. Enum.GetValues<SyntaxKind>().Where(static k => GetUnaryOperatorPrecedence(k) > 0)];

    /// <summary>
    /// Gets all <see cref="SyntaxKind"/> values that are unary operators.
    /// </summary>
    public static IEnumerable<SyntaxKind> GetUnaryOperatorKinds() => UnaryOperatorKinds;

    /// <summary>
    /// Gets the precedence of a unary operator <see cref="SyntaxKind"/>.
    /// Returns 0 if the kind is not a unary operator.
    /// </summary>
    public static int GetUnaryOperatorPrecedence(this SyntaxKind kind) => kind switch
    {
        SyntaxKind.PlusToken or SyntaxKind.MinusToken or SyntaxKind.BangToken or SyntaxKind.TildeToken => 6,
        _ => 0,
    };

    /// <summary>
    /// Contains all <see cref="SyntaxKind"/> values that are binary operators.
    /// </summary>
    private static readonly HashSet<SyntaxKind> BinaryOperatorKinds =
        [.. Enum.GetValues<SyntaxKind>().Where(static k => GetBinaryOperatorPrecedence(k) > 0)];

    /// <summary>
    /// Gets all <see cref="SyntaxKind"/> values that are binary operators.
    /// </summary>
    public static IEnumerable<SyntaxKind> GetBinaryOperatorKinds() => BinaryOperatorKinds;

    /// <summary>
    /// Gets the precedence of a binary operator <see cref="SyntaxKind"/>.
    /// Returns 0 if the kind is not a binary operator.
    /// </summary>
    public static int GetBinaryOperatorPrecedence(this SyntaxKind kind) => kind switch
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

    /// <summary>
    /// Maps <see cref="SyntaxKind"/> values to their textual representations.
    /// </summary>
    private static readonly Dictionary<SyntaxKind, string> NameLookup = CreateSyntaxKindToText();

    /// <summary>
    /// Creates a mapping from <see cref="SyntaxKind"/> to its textual representation.
    /// </summary>
    private static Dictionary<SyntaxKind, string> CreateSyntaxKindToText()
    {
        var nameLookup = new Dictionary<SyntaxKind, string>();
        foreach (var singleCharToken in SingleCharTokens)
            nameLookup[singleCharToken.Value] = singleCharToken.Key.ToString();
        foreach (var multiCharToken in MultiCharTokens)
            nameLookup[multiCharToken.Value] = multiCharToken.Key;
        foreach (var keyword in Keywords)
            nameLookup[keyword.Value] = keyword.Key;
        foreach (var compound in Compounds)
            nameLookup[compound.Value] = compound.Key;
        return nameLookup;
    }

    /// <summary>
    /// Gets the textual representation of a <see cref="SyntaxKind"/>, or null if none exists.
    /// </summary>
    public static string? GetText(SyntaxKind kind) =>
        NameLookup.TryGetValue(kind, out var text) ? text != "\0" ? text : null : null;

    /// <summary>
    /// Determines whether the specified <see cref="SyntaxKind"/> is an operator.
    /// </summary>
    public static bool IsOperator(SyntaxKind kind) =>
            GetUnaryOperatorKinds().Contains(kind)
            || GetBinaryOperatorKinds().Contains(kind)
            || kind == SyntaxKind.EqualsToken;

    /// <summary>
    /// Determines whether the specified <see cref="SyntaxKind"/> is a bracket token.
    /// </summary>
    public static bool IsBracket(SyntaxKind kind) => kind switch
    {
        SyntaxKind.OpenParenthesisToken or SyntaxKind.CloseParenthesisToken
        or SyntaxKind.OpenBraceToken or SyntaxKind.CloseBraceToken
        or SyntaxKind.OpenSquareBracketToken or SyntaxKind.CloseSquareBracketToken => true,
        _ => false
    };

    /// <summary>
    /// Contains all <see cref="SyntaxKind"/> values that are keywords.
    /// </summary>
    private static readonly HashSet<SyntaxKind> KeywordKinds = [.. Keywords.Values];

    /// <summary>
    /// Determines whether the specified <see cref="SyntaxKind"/> is a keyword.
    /// </summary>
    public static bool IsKeyword(SyntaxKind kind) => KeywordKinds.Contains(kind);

    /// <summary>
    /// Contains all <see cref="SyntaxKind"/> values that are compound keywords.
    /// </summary>
    private static readonly HashSet<SyntaxKind> CompoundKinds = [.. Compounds.Values];

    /// <summary>
    /// Determines whether the specified <see cref="SyntaxKind"/> is a compound keyword.
    /// </summary>
    public static bool IsCompound(SyntaxKind kind) => CompoundKinds.Contains(kind);
}