namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxLiteralExpression(SyntaxTree tree, SyntaxToken literalToken, object value) 
: SyntaxExpression(tree)
{
    public override SyntaxKind Kind => SyntaxKind.LiteralExpression;

    public SyntaxToken LiteralToken { get; } = literalToken;
    public object Value { get; } = value;
}