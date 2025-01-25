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
}