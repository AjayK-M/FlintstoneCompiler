using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundCallExpression(FunctionSymbol function, ImportSymbol? import,
  ImmutableArray<BoundExpression> argumentExpressions, ImmutableArray<BoundExpression> indexExpressions)
: BoundExpression
{
    public override TypeSymbol Type
    {
        get
        {
            var type = Function.Type;
            if (type is ArrayTypeSymbol arrayType && IndexExpressions.Length > 0)
            {
                var difference = arrayType.Dimension - IndexExpressions.Length;
                if (difference < 0)
                    throw new InvalidOperationException("Too many indices provided for array type.");

                type = difference == 0 ? arrayType.Type : arrayType.Type.GetArrayType(difference);
            }

            return type;
        }
    }

    public override BoundNodeKind Kind => BoundNodeKind.CallExpression;

    public FunctionSymbol Function { get; } = function;
    public ImportSymbol? Import { get; } = import;
    public ImmutableArray<BoundExpression> ArgumentExpressions { get; } = argumentExpressions;
    public ImmutableArray<BoundExpression> IndexExpressions { get; } = indexExpressions;
}