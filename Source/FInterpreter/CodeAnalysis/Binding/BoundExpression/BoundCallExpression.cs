using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundCallExpression : BoundExpression
{
    private readonly TypeSymbol _type;

    public BoundCallExpression(FunctionSymbol function, ImportSymbol? import,
        ImmutableArray<BoundExpression> argumentExpressions, ImmutableArray<BoundExpression> indexExpressions)
    {
        Function = function;
        Import = import;
        ArgumentExpressions = argumentExpressions;
        IndexExpressions = indexExpressions;

        _type = function.Type;
        if (function.Type is ArrayTypeSymbol arrayType && indexExpressions.Length > 0)
        {
            var difference = arrayType.Dimension - indexExpressions.Length;
            _type = difference == 0 ? arrayType.Type : arrayType.Type.GetArrayType(difference);
        }
    }

    public override TypeSymbol Type => _type;

    public override BoundNodeKind Kind => BoundNodeKind.CallExpression;

    public FunctionSymbol Function { get; }
    public ImportSymbol? Import { get; }
    public ImmutableArray<BoundExpression> ArgumentExpressions { get; }
    public ImmutableArray<BoundExpression> IndexExpressions { get; }
}