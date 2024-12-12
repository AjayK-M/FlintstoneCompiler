namespace FInterpreter.CodeAnalysis.Binding;

internal enum BoundUnaryOperatorKind
{
    Error,
    Identity,
    Negation,
    LogicalNegation,
    BitwiseNegation
}
