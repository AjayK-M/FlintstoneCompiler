using FInterpreter.CodeAnalysis.Symbols;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class BoundForStatement(BoundLabel continueLabel, BoundLabel breakLabel, VariableSymbol variable,
                                        BoundExpression startExpression, BoundExpression endExpression,
                                        BoundStatement bodyStatement) 
: BoundLoopBaseStatement(continueLabel, breakLabel, bodyStatement)
{
    public override BoundNodeKind Kind => BoundNodeKind.ForStatement;

    public VariableSymbol Variable { get; } = variable;
    public BoundExpression StartExpression { get; } = startExpression;
    public BoundExpression EndExpression { get; } = endExpression;
}