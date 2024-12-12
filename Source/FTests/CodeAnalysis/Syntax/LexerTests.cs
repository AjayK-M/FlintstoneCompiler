using FInterpreter.CodeAnalysis.Syntax;
using Xunit;

namespace FTests.CodeAnalysis.Syntax;

public class LexerTest
{
    [Fact]
    internal void Lexer_Covers_AllSyntaxTokens()
    {
        var tokenKinds = Enum.GetValues(typeof(SyntaxKind)).Cast<SyntaxKind>()
                             .Where(static k => k.ToString().EndsWith("Token") || k.ToString().EndsWith("Keyword"));

        var testedTokenKind = GetSyntaxTokens().Concat(GetSeparators()).Select(static t => t.syntaxKind);

        var untestedTokenKind = new SortedSet<SyntaxKind>(tokenKinds);
        untestedTokenKind.Remove(SyntaxKind.BadToken);
        untestedTokenKind.Remove(SyntaxKind.EndOfLineToken);
        untestedTokenKind.Remove(SyntaxKind.EndOfFileToken);
        untestedTokenKind.ExceptWith(testedTokenKind);

        Assert.Empty(untestedTokenKind);
    }

    [Theory]
    [MemberData(nameof(GetSyntaxTokensData))]
    internal void Lexer_Lex_SyntaxToken(SyntaxKind kind, string text)
    {
        var tokens = SyntaxTree.ParseTokens(text).ToArray();

        var token = Assert.Single(tokens);
        Assert.Equal(kind, token.Kind);
        Assert.Equal(text, token.Text);
    }

    [Theory]
    [MemberData(nameof(GetSyntaxTokenPairsData))]
    internal void Lexer_Lex_SyntaxTokenPairs(SyntaxKind syntaxKind1, string text1, SyntaxKind syntaxKind2, string text2)
    {
        var tokens = SyntaxTree.ParseTokens(text1 + text2).ToArray();

        Assert.Equal(2, tokens.Length);
        Assert.Equal(syntaxKind1, tokens[0].Kind);
        Assert.Equal(text1, tokens[0].Text);
        Assert.Equal(syntaxKind2, tokens[1].Kind);
        Assert.Equal(text2, tokens[1].Text);
    }

    [Theory]
    [MemberData(nameof(GetSyntaxTokenPairsWithSeparatorData))]
    internal void Lexer_Lex_SyntaxTokenPairsWithSeparator(SyntaxKind syntaxKind1, string text1,
                                                          SyntaxKind separatorKind, string separatorText,
                                                          SyntaxKind syntaxKind2, string text2)
    {
        var tokens = SyntaxTree.ParseTokens(text1 + separatorText + text2).ToArray();

        Assert.Equal(3, tokens.Length);
        Assert.Equal(syntaxKind1, tokens[0].Kind);
        Assert.Equal(text1, tokens[0].Text);
        Assert.Equal(separatorKind, tokens[1].Kind);
        Assert.Equal(separatorText, tokens[1].Text);
        Assert.Equal(syntaxKind2, tokens[2].Kind);
        Assert.Equal(text2, tokens[2].Text);
    }

    public static IEnumerable<object[]> GetSyntaxTokensData()
    {
        foreach (var (syntaxKind, text) in GetSyntaxTokens())
        {
            yield return new object[] { syntaxKind, text };
        }
    }

    public static IEnumerable<object[]> GetSyntaxTokenPairsData()
    {
        foreach (var syntaxTokenPair in GetSyntaxTokenPairs())
        {
            yield return new object[]
            {
                syntaxTokenPair.syntaxKind1,
                syntaxTokenPair.text1,
                syntaxTokenPair.syntaxKind2,
                syntaxTokenPair.text2
            };
        }
    }

    public static IEnumerable<object[]> GetSyntaxTokenPairsWithSeparatorData()
    {
        foreach (var separatedSyntaxTokenPair in GetSyntaxTokenPairsWithSeparator())
        {
            yield return new object[]
            {
                separatedSyntaxTokenPair.syntaxKind1, separatedSyntaxTokenPair.text1,
                separatedSyntaxTokenPair.separatorKind, separatedSyntaxTokenPair.separatorText,
                separatedSyntaxTokenPair.syntaxKind2, separatedSyntaxTokenPair.text2
            };
        }
    }

    private static IEnumerable<(SyntaxKind syntaxKind, string text)> GetSyntaxTokens()
    {
        var fixedTokens = Enum.GetValues(typeof(SyntaxKind)).Cast<SyntaxKind>()
                              .Select(static k => (syntaxKind: k, text: SyntaxFacts.GetText(k) ?? string.Empty))
                              .Where(static t => !SyntaxFacts.IsCompound(t.syntaxKind) && t.text != string.Empty);

        var dynamicTokens = new[]
        {
            (SyntaxKind.IntegerToken, "1"),
            (SyntaxKind.IntegerToken, "123"),
            (SyntaxKind.DoubleToken, "1.2"),
            (SyntaxKind.IdentifierToken, "a"),
            (SyntaxKind.IdentifierToken, "abc"),
            (SyntaxKind.StringToken, "\"abc\""),
            (SyntaxKind.StringToken, "\"abc123\""),
        };

        return fixedTokens.Concat(dynamicTokens);
    }

    private static IEnumerable<(SyntaxKind syntaxKind, string text)> GetSeparators()
    {
        return
        [
            (SyntaxKind.WhitespaceToken, " "),
            (SyntaxKind.WhitespaceToken, "  ")
        ];
    }

    private static bool RequiresSeparator(SyntaxKind syntaxKind1, SyntaxKind syntaxKind2)
    {
        return (SyntaxFacts.IsKeyword(syntaxKind1) && SyntaxFacts.IsKeyword(syntaxKind2))
            || (SyntaxFacts.IsKeyword(syntaxKind1) && syntaxKind2 == SyntaxKind.IdentifierToken)
            || (SyntaxFacts.IsKeyword(syntaxKind1) && syntaxKind2 == SyntaxKind.IntegerToken)
            || (SyntaxFacts.IsKeyword(syntaxKind1) && syntaxKind2 == SyntaxKind.DoubleToken)
            || syntaxKind1 switch
            {
                SyntaxKind.EqualsToken when syntaxKind2 == SyntaxKind.EqualsToken => true,
                SyntaxKind.EqualsToken when syntaxKind2 == SyntaxKind.EqualsEqualsToken => true,
                SyntaxKind.BangToken when syntaxKind2 == SyntaxKind.EqualsToken => true,
                SyntaxKind.BangToken when syntaxKind2 == SyntaxKind.EqualsEqualsToken => true,
                SyntaxKind.LessThanToken when syntaxKind2 == SyntaxKind.EqualsToken => true,
                SyntaxKind.LessThanToken when syntaxKind2 == SyntaxKind.EqualsEqualsToken => true,
                SyntaxKind.GreaterThanToken when syntaxKind2 == SyntaxKind.EqualsToken => true,
                SyntaxKind.GreaterThanToken when syntaxKind2 == SyntaxKind.EqualsEqualsToken => true,
                SyntaxKind.AmpersandToken when syntaxKind2 == SyntaxKind.AmpersandToken => true,
                SyntaxKind.AmpersandToken when syntaxKind2 == SyntaxKind.AmpersandAmpersandToken => true,
                SyntaxKind.PipeToken when syntaxKind2 == SyntaxKind.PipeToken => true,
                SyntaxKind.PipeToken when syntaxKind2 == SyntaxKind.PipePipeToken => true,

                SyntaxKind.IdentifierToken when syntaxKind2 == SyntaxKind.IdentifierToken => true,
                SyntaxKind.IdentifierToken when syntaxKind2 == SyntaxKind.IntegerToken => true,
                SyntaxKind.IdentifierToken when syntaxKind2 == SyntaxKind.DoubleToken => true,
                SyntaxKind.IdentifierToken when SyntaxFacts.IsKeyword(syntaxKind2) => true,

                SyntaxKind.IntegerToken when syntaxKind2 == SyntaxKind.IntegerToken => true,
                SyntaxKind.IntegerToken when syntaxKind2 == SyntaxKind.DoubleToken => true,
                SyntaxKind.IntegerToken when syntaxKind2 == SyntaxKind.PeriodToken => true,

                SyntaxKind.DoubleToken when syntaxKind2 == SyntaxKind.DoubleToken => true,
                SyntaxKind.DoubleToken when syntaxKind2 == SyntaxKind.IntegerToken => true,

                _ => false,
            };
    }

    private struct SyntaxTokenPair(SyntaxKind syntaxKind1, string text1, SyntaxKind syntaxKind2, string text2)
    {
        public SyntaxKind syntaxKind1 = syntaxKind1;
        public string text1 = text1;
        public SyntaxKind syntaxKind2 = syntaxKind2;
        public string text2 = text2;
    }

    private static IEnumerable<SyntaxTokenPair> GetSyntaxTokenPairs()
    {
        foreach (var (syntaxKind1, text1) in GetSyntaxTokens())
        {
            foreach (var (syntaxKind2, text2) in GetSyntaxTokens())
            {
                if (!RequiresSeparator(syntaxKind1, syntaxKind2))
                {
                    yield return new SyntaxTokenPair(syntaxKind1, text1, syntaxKind2, text2);
                }
            }
        }
    }

    internal struct SeparatedSyntaxTokenPair(SyntaxKind syntaxKind1, string text1, SyntaxKind separatorKind,
                                             string separatorText, SyntaxKind syntaxKind2, string text2)
    {
        public SyntaxKind syntaxKind1 = syntaxKind1;
        public string text1 = text1;
        public SyntaxKind separatorKind = separatorKind;
        public string separatorText = separatorText;
        public SyntaxKind syntaxKind2 = syntaxKind2;
        public string text2 = text2;
    }

    private static IEnumerable<SeparatedSyntaxTokenPair> GetSyntaxTokenPairsWithSeparator()
    {
        foreach (var (syntaxKind1, text1) in GetSyntaxTokens())
        {
            foreach (var (syntaxKind2, text2) in GetSyntaxTokens())
            {
                if (RequiresSeparator(syntaxKind1, syntaxKind2))
                {
                    foreach (var (separatorKind, separatorText) in GetSeparators())
                    {
                        yield return new SeparatedSyntaxTokenPair(syntaxKind1, text1, separatorKind, separatorText,
                                                                  syntaxKind2, text2);
                    }
                }
            }
        }
    }
}