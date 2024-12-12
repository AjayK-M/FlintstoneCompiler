using FInterpreter.CodeAnalysis.Syntax;
using Xunit;

namespace FTests.CodeAnalysis.Syntax;

public class SyntaxFactTests
{
    [Theory]
    [MemberData(nameof(GetSyntaxKindData))]
    internal void SyntaxFacts_GetText_RoundTrips(SyntaxKind kind)
    {
        var text = SyntaxFacts.GetText(kind);
        if (text == null)
        {
            return;
        }

        var tokens = SyntaxTree.ParseTokens(text).ToArray();

        var token = Assert.Single(tokens);
        Assert.Equal(kind, token.Kind);
        Assert.Equal(text, token.Text);
    }

    public static IEnumerable<object[]> GetSyntaxKindData()
    {
        var syntaxKinds = (SyntaxKind[])Enum.GetValues(typeof(SyntaxKind));
        foreach (var syntaxKind in syntaxKinds)
        {
            if (SyntaxFacts.IsCompound(syntaxKind))
            {
                continue;
            }

            yield return new object[] { syntaxKind };
        }
    }
}