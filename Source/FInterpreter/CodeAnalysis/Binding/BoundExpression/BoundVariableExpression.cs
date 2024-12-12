using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundVariableExpression : BoundExpression
{
    private readonly TypeSymbol _type;

    public BoundVariableExpression(VariableSymbol variable, ImmutableArray<BoundExpression> indexExpressions)
    {
        Variable = variable;
        IndexExpressions = indexExpressions;
        
        _type = variable.Type;
        if (variable.Type is ArrayTypeSymbol arrayType && indexExpressions.Length > 0)
        {
            var difference = arrayType.Dimension - indexExpressions.Length;
            _type = difference == 0 ? arrayType.Type : arrayType.Type.GetArrayType(difference);
        }
    }

    public override TypeSymbol Type => _type;
    public override BoundNodeKind Kind => BoundNodeKind.VariableExpression;

    public VariableSymbol Variable { get; }
    public ImmutableArray<BoundExpression> IndexExpressions { get; }
}