using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArgumentSet(SourceText text, SyntaxExpression argumentExpression, SyntaxToken? commaToken) 
: SyntaxSet(text)
{
    public override SyntaxKind Kind => SyntaxKind.ArgumentSet;

    public SyntaxExpression ArgumentExpression { get; } = argumentExpression;
    public SyntaxToken? CommaToken { get; } = commaToken;
}