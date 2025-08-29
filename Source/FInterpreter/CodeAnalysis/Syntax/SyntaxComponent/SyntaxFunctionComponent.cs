using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class SyntaxFunctionComponent(SourceText text, SyntaxToken? exportToken,
    SyntaxToken functionKeyword, SyntaxToken identifierToken, SyntaxToken openParenthesisToken,
    ImmutableArray<SyntaxParameterSet> parameterSets, SyntaxToken closeParenthesisToken, SyntaxToken? colonToken,
    SyntaxTypeSet? typeSet, SyntaxStatement bodyStatement)
: SyntaxComponent(text)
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

    protected override IEnumerable<SyntaxNode> GetChildren()
    {
        if (ExportToken is not null)
            yield return ExportToken;
        yield return FunctionKeyword;
        yield return IdentifierToken;
        yield return OpenParenthesisToken;
        foreach (var parameterSet in ParameterSets)
            yield return parameterSet;
        yield return CloseParenthesisToken;
        if (ColonToken is not null)
            yield return ColonToken;
        if (TypeSet is not null)
            yield return TypeSet;
        yield return BodyStatement;
    }
}