using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxFunctionComponent(SyntaxTree tree, SyntaxToken? exportToken,
    SyntaxToken functionKeyword, SyntaxToken identifierToken, SyntaxToken openParenthesisToken,
    ImmutableArray<SyntaxParameterSet> parameterSets, SyntaxToken closeParenthesisToken, SyntaxToken? colonToken,
    SyntaxTypeSet? typeSet, SyntaxStatement bodyStatement)
: SyntaxComponent(tree), ISyntaxParameterizedComponent
{
    public override SyntaxKind Kind => SyntaxKind.FunctionComponent;

    public SyntaxToken? ExportToken { get; } = exportToken;
    public SyntaxToken FunctionKeyword { get; } = functionKeyword;
    public SyntaxToken IdentifierToken { get; } = identifierToken;
    public SyntaxToken OpenParenthesisToken { get; } = openParenthesisToken;
    public ImmutableArray<SyntaxParameterSet> ParameterSets { get; } = parameterSets;
    public SyntaxToken CloseParenthesisToken { get; } = closeParenthesisToken;
    public SyntaxToken? ColonToken { get; } = colonToken;
    public SyntaxTypeSet? TypeSet { get; } = typeSet;
    public SyntaxStatement BodyStatement { get; } = bodyStatement;
}