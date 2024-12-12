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
    MemberExpression,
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
    FileComponent,
    RootComponent,
    ImportComponent,
    ClassComponent,
    FunctionComponent,
    StatementComponent
}