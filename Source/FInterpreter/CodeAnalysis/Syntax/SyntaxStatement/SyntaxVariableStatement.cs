namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxVariableStatement(SyntaxTree _tree, SyntaxToken keyword, SyntaxToken identifierToken,
    SyntaxToken? colonToken, SyntaxTypeSet? typeSet, SyntaxToken equalsOperator, SyntaxExpression sourceExpression,
    SyntaxToken endOfLineToken) 
: SyntaxStatement(_tree)
{
    public override SyntaxKind Kind => SyntaxKind.VariableStatement;

    public SyntaxToken Keyword { get; } = keyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken? ColonToken { get; } = colonToken;
    public SyntaxTypeSet? TypeSet { get; } = typeSet;
    public SyntaxToken EqualsOperator { get; } = equalsOperator;
    public SyntaxExpression SourceExpression { get; } = sourceExpression;
    public SyntaxToken EndOfLineToken { get; } = endOfLineToken;
}