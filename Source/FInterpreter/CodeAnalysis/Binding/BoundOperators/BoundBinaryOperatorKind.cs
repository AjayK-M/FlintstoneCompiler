namespace FInterpreter.CodeAnalysis.Binding;

internal enum BoundBinaryOperatorKind
{
    Error,
    Addition,
    Subtraction,
    Multiplication,
    Division,
    Equality,
    InEquality,
    LessThan,
    LessThanOrEqualTo,
    GreaterThan,
    GreaterThanOrEqualTo,
    Exponential,
    BitwiseAnd,
    BitwiseOr,
    BitwiseXor,
    LogicalAnd,
    LogicalOr,
}
