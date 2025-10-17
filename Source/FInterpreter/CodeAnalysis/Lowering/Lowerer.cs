using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Lowering;

/// <summary>
/// Lowers high-level bound statements (if/while/for/loop constructs) to a simpler
/// set of primitive bound statements and labels suitable for code generation.
/// Inherits from <see cref="BoundTreeRewriter"/> and performs structural rewrites.
/// </summary>
internal sealed class Lowerer : BoundTreeRewriter
{
    /// <summary>
    /// Prevents external construction. Use <see cref="Lower(BoundBlockStatement)"/> to lower a block.
    /// </summary>
    private Lowerer() { }

    /// <summary>
    /// Lowers the provided root block statement by rewriting complex constructs and
    /// flattening nested blocks into a single top-level <see cref="BoundBlockStatement"/>.
    /// </summary>
    /// <param name="rootBlockStatement">The block statement to lower. Must not be null.</param>
    /// <returns>A lowered and flattened <see cref="BoundBlockStatement"/>.</returns>
    public static BoundBlockStatement Lower(BoundBlockStatement rootBlockStatement)
    {
        ArgumentNullException.ThrowIfNull(rootBlockStatement);

        var lowerer = new Lowerer();
        BoundBlockStatement result = lowerer.RewriteBlockStatement(rootBlockStatement);

        return Flatten(result);
    }

    /// <summary>
    /// Flattens nested block statements into a single block by performing a depth-first traversal.
    /// </summary>
    /// <param name="rootBlockStatement">The block statement to flatten. Must not be null.</param>
    /// <returns>A new <see cref="BoundBlockStatement"/> containing a flat sequence of statements.</returns>
    private static BoundBlockStatement Flatten(BoundBlockStatement rootBlockStatement)
    {
        ArgumentNullException.ThrowIfNull(rootBlockStatement);

        var statements = ImmutableArray.CreateBuilder<BoundStatement>();

        var statementStack = new Stack<BoundStatement>(rootBlockStatement.Statements.Reverse());
        while (statementStack.Count > 0)
        {
            var currentStatement = statementStack.Pop();
            if (currentStatement is BoundBlockStatement blockStatement)
            {
                foreach (var statement in blockStatement.Statements.Reverse())
                    statementStack.Push(statement);
            }
            else
            {
                statements.Add(currentStatement);
            }
        }

        return new BoundBlockStatement(statements.ToImmutableArray());
    }

    /// <summary>
    /// Rewrites an <see cref="BoundIfStatement"/> into low-level blocks and conditional gotos.
    /// </summary>
    /// <param name="statement">The if statement to rewrite. Must not be null.</param>
    /// <returns>A rewritten statement representing the lowered if chain.</returns>
    protected override BoundStatement RewriteIfStatement(BoundIfStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var endLabel = new BoundLabel(Binder.GetLabelString());
        var endLabelStatement = new BoundLabelStatement(endLabel);
        var endGotoStatement = new BoundGotoStatement(endLabel);

        var statementsBuilder = ImmutableArray.CreateBuilder<BoundStatement>();
        for (var i = 0; i < statement.ConditionExpressions.Length; i++)
        {
            var conditionExpression = statement.ConditionExpressions[i] ?? new BoundLiteralExpression(true);

            var bodyLabel = new BoundLabel(Binder.GetLabelString());
            var bodyLabelStatement = new BoundLabelStatement(bodyLabel);
            var bodyConditionalGotoStatement = new BoundConditionalGotoStatement(conditionExpression, bodyLabel);

            var checkLabel = new BoundLabel(Binder.GetLabelString());
            var checkLabelStatement = new BoundLabelStatement(checkLabel);
            var checkGotoStatement = new BoundGotoStatement(checkLabel);

            var bodyStatement = RewriteBoundStatement(statement.BodyStatements[i]);

            var blockStatement = new BoundBlockStatement(
            [
              checkGotoStatement, bodyLabelStatement, bodyStatement, endGotoStatement, checkLabelStatement,
              bodyConditionalGotoStatement
            ]);

            statementsBuilder.Add(blockStatement);
        }

        statementsBuilder.Add(endLabelStatement);

        var result = new BoundBlockStatement(statementsBuilder.ToImmutableArray());
        return RewriteBoundStatement(result);
    }

    /// <summary>
    /// Lowers a generic loop construct into label/goto/layout form.
    /// </summary>
    /// <param name="statement">The loop statement to lower. Must not be null.</param>
    /// <returns>A lowered statement representing the loop.</returns>
    protected override BoundStatement RewriteLoopStatement(BoundLoopStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var bodyLabel = new BoundLabel(Binder.GetLabelString());
        var bodyLabelStatement = new BoundLabelStatement(bodyLabel);
        var bodyGotoConditionalStatement = new BoundConditionalGotoStatement(statement.ConditionExpression, bodyLabel);

        var incrementLabel = statement.ContinueLabel;
        var incrementLabelStatement = new BoundLabelStatement(incrementLabel);

        var conditionLabel = new BoundLabel(Binder.GetLabelString());
        var conditionLabelStatement = new BoundLabelStatement(conditionLabel);
        var conditionGotoStatement = new BoundGotoStatement(conditionLabel);

        var endLabel = statement.BreakLabel;
        var endLabelStatement = new BoundLabelStatement(endLabel);

        var statements = ImmutableArray.CreateBuilder<BoundStatement>();

        if (statement.InitializationStatement != null)
            statements.Add(statement.InitializationStatement);

        statements.Add(conditionGotoStatement);

        statements.Add(bodyLabelStatement);
        statements.Add(statement.BodyStatement);

        statements.Add(incrementLabelStatement);
        if (statement.IncrementStatement != null)
            statements.Add(statement.IncrementStatement);

        statements.Add(conditionLabelStatement);
        statements.Add(bodyGotoConditionalStatement);

        statements.Add(endLabelStatement);

        var result = new BoundBlockStatement(statements.ToImmutableArray());

        return RewriteBoundStatement(result);
    }

    /// <summary>
    /// Lowers a while statement into the generic loop representation.
    /// </summary>
    /// <param name="statement">The while statement to lower. Must not be null.</param>
    /// <returns>A lowered statement (loop) representing the while.</returns>
    protected override BoundStatement RewriteWhileStatement(BoundWhileStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var continueLabel = statement.ContinueLabel;
        var breakLabel = statement.BreakLabel;

        var conditionExpression = statement.ConditionExpression;
        var bodyStatement = statement.BodyStatement;

        var loopStatement = new BoundLoopStatement(continueLabel, breakLabel, null, conditionExpression, null,
          bodyStatement);

        return RewriteBoundStatement(loopStatement);
    }

    /// <summary>
    /// Lowers a for statement into initialization, condition, increment and body using the loop primitive.
    /// </summary>
    /// <param name="statement">The for statement to lower. Must not be null.</param>
    /// <returns>A lowered statement representing the for loop.</returns>
    protected override BoundStatement RewriteForStatement(BoundForStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var continueLabel = statement.ContinueLabel;
        var breakLabel = statement.BreakLabel;

        var variableDeclarationStatement = new BoundVariableStatement(statement.Variable, statement.StartExpression);

        var variableExpression = new BoundVariableExpression(statement.Variable, ImmutableArray<BoundExpression>.Empty);
        var binaryOperator = BoundBinaryOperator.Bind(SyntaxKind.LessThanOrEqualToToken, variableExpression.Type,
          statement.EndExpression.Type);
        var conditionExpression = new BoundBinaryExpression(variableExpression, binaryOperator, statement.EndExpression);

        var literalExpression = new BoundLiteralExpression(value: 1);
        binaryOperator = BoundBinaryOperator.Bind(SyntaxKind.PlusToken, variableExpression.Type, literalExpression.Type);
        var binaryExpression = new BoundBinaryExpression(variableExpression, binaryOperator, literalExpression);
        var incrementExpression = new BoundAssignmentExpression(variableExpression, binaryExpression);
        var incrementStatement = new BoundExpressionStatement(incrementExpression);

        var bodyStatement = statement.BodyStatement;

        var loopStatement = new BoundLoopStatement(continueLabel, breakLabel, variableDeclarationStatement,
          conditionExpression, incrementStatement, bodyStatement);

        return RewriteBoundStatement(loopStatement);
    }
}