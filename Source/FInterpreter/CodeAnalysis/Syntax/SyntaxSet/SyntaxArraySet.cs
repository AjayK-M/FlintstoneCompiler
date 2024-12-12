namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxArraySet(SyntaxTree tree, SyntaxExpression elementExpression, SyntaxToken? commaToken) 
: SyntaxSet(tree)
{
    public override SyntaxKind Kind => SyntaxKind.ArraySet;
    
    public SyntaxExpression ElementExpression { get; } = elementExpression;
    public SyntaxToken? CommaToken { get; } = commaToken;
}