namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxParameterSet(SyntaxTree tree, SyntaxToken identifierToken, SyntaxToken? colonToken,
    SyntaxTypeSet? typeSet, SyntaxToken? commaToken) 
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ParameterSet;

    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken? ColonToken { get; } = colonToken;
    public SyntaxTypeSet? TypeSet { get; } = typeSet;
    public SyntaxToken? CommaToken { get; } = commaToken;
}