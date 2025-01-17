using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Syntax;

internal interface ISyntaxParameterizedComponent
{
    public ImmutableArray<SyntaxParameterSet> ParameterSets { get; }
    public SyntaxToken CloseParenthesisToken { get; }
}