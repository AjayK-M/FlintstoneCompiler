using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxParameterSet(SourceText text, SyntaxToken identifierToken, SyntaxToken? colonToken,
    SyntaxTypeSet? typeSet, SyntaxToken? commaToken)
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.ParameterSet;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken? ColonToken { get; } = colonToken;
    public SyntaxTypeSet? TypeSet { get; } = typeSet;
    public SyntaxToken? CommaToken { get; } = commaToken;

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        yield return IdentifierToken;
        if (ColonToken is not null)
            yield return ColonToken;
        if (TypeSet is not null)
            yield return TypeSet;
        if (CommaToken is not null)
            yield return CommaToken;
    }
}