namespace FInterpreter.CodeAnalysis.Binding;

internal enum BoundNodeKind
{
    // Expressions
    ErrorExpression,
    LiteralExpression,
    UnaryExpression,
    BinaryExpression,
    VariableExpression,
    AssignmentExpression,
    ArrayExpression,
    CallExpression,
    NewObjectExpression,
    AccessExpression,
    ConversionExpression,

    // Statements
    BlockStatement,
    ExpressionStatement,
    VariableStatement,
    IfStatement,
    LoopStatement,
    WhileStatement,
    ForStatement,
    LabelStatement,
    GotoStatement,
    ConditionalGotoStatement,
    ReturnStatement,

    // Components
    StatementComponent,
    PropertyComponent,
    FunctionComponent,
    ClassComponent,
    ImportComponent,
    RootComponent
}