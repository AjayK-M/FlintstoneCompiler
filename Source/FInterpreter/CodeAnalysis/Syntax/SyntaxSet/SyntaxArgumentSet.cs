namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArgumentSet(SyntaxTree tree, SyntaxExpression argumentExpression, SyntaxToken? commaToken) 
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ArgumentSet;

    public SyntaxExpression ArgumentExpression { get; } = argumentExpression;
    public SyntaxToken? CommaToken { get; } = commaToken;
}