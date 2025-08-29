using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArgumentSet(SourceText text, SyntaxExpression argumentExpression, SyntaxToken? commaToken)
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.ArgumentSet;

    public SyntaxExpression ArgumentExpression { get; } = argumentExpression;
    public SyntaxToken? CommaToken { get; } = commaToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return ArgumentExpression;
        if (CommaToken is not null)
            yield return CommaToken;
    }
}