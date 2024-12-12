namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxIndexSet(SyntaxTree tree, SyntaxToken openSquareBracketToken,
    SyntaxExpression indexExpression, SyntaxToken closeSquareBracketToken)
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.IndexSet;

    public SyntaxToken OpenSquareBracketToken { get; } = openSquareBracketToken;
    public SyntaxExpression IndexExpression { get; } = indexExpression;
    public SyntaxToken CloseSquareBracketToken { get; } = closeSquareBracketToken;
}