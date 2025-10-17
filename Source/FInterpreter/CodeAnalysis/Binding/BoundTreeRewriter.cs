using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Provides a base class for rewriting bound trees. Implementers can override
/// the relevant visit methods to transform bound expressions and statements.
/// The default implementation returns the original nodes unless a child node
/// was rewritten, in which case a new node is created with the rewritten children.
/// </summary>
internal abstract class BoundTreeRewriter
{
    /// <summary>
    /// Rewrites the provided <paramref name="expression"/> by dispatching to the more specific rewrite methods.
    /// </summary>
    /// <param name="expression">The bound expression to rewrite.</param>
    /// <returns>The rewritten bound expression (may be the same instance if no changes were made).</returns>
    public BoundExpression RewriteBoundExpression(BoundExpression expression) => expression switch
    {
        BoundErrorExpression errorExpression => RewriteErrorExpression(errorExpression),
        BoundLiteralExpression literalExpression => RewriteLiteralExpression(literalExpression),
        BoundVariableExpression variableExpression => RewriteVariableExpression(variableExpression),
        BoundAssignmentExpression assignmentExpression => RewriteAssignmentExpression(assignmentExpression),
        BoundUnaryExpression unaryExpression => RewriteUnaryExpression(unaryExpression),
        BoundBinaryExpression binaryExpression => RewriteBinaryExpression(binaryExpression),
        BoundArrayExpression arrayExpression => RewriteArrayExpression(arrayExpression),
        BoundCallExpression callExpression => RewriteCallExpression(callExpression),
        BoundNewObjectExpression newObjectExpression => RewriteNewObjectExpression(newObjectExpression),
        BoundAccessExpression memberExpression => RewriteAccessExpression(memberExpression),
        BoundConversionExpression conversionExpression => RewriteConversionExpression(conversionExpression),
        _ => throw new Exception($"Unexpected bound expression kind: {expression.Kind}.")
    };

    /// <summary>
    /// Helper that rewrites a collection of items and produces a new immutable array only if any element changed.
    /// </summary>
    /// <typeparam name="T">The type of items in the collection.</typeparam>
    /// <param name="items">The original items.</param>
    /// <param name="rewrite">The rewrite function to apply to each item.</param>
    /// <param name="rewritten">Outputs the rewritten items or the original array when no changes occurred.</param>
    /// <returns><c>true</c> when any item was rewritten; otherwise <c>false</c>.</returns>
    private static bool RewriteCollection<T>(ImmutableArray<T> items, Func<T, T> rewrite, out ImmutableArray<T> rewritten)
    {
        if (items.IsDefaultOrEmpty)
        {
            rewritten = items;
            return false;
        }

        // Find first changed element
        int i = 0;
        for (; i < items.Length; i++)
        {
            var originalItem = items[i];
            var rewrittenItem = rewrite(originalItem);
            if (!ReferenceEquals(rewrittenItem, originalItem))
                break;
        }

        if (i == items.Length)
        {
            rewritten = items;
            return false;
        }

        // Build result: copy unchanged prefix, then add rewritten current and remaining rewritten items
        var builder = ImmutableArray.CreateBuilder<T>(items.Length);
        for (int j = 0; j < i; j++)
            builder.Add(items[j]);

        // add rewritten for the first changed and the rest (avoid double-rewriting the prefix)
        for (int j = i; j < items.Length; j++)
            builder.Add(rewrite(items[j]));

        rewritten = builder.MoveToImmutable();
        return true;
    }

    /// <summary>
    /// Helper that rewrites a collection of expressions and produces a new immutable array only if any element changed.
    /// </summary>
    private bool RewriteExpressionCollection(
      ImmutableArray<BoundExpression> expressions, out ImmutableArray<BoundExpression> rewrittenExpressions) =>
        RewriteCollection(expressions, RewriteBoundExpression, out rewrittenExpressions);

    /// <summary>
    /// Rewrites an error expression. Default implementation returns the original expression.
    /// </summary>
    /// <param name="expression">The <see cref="BoundErrorExpression"/> to rewrite.</param>
    /// <returns>The rewritten expression.</returns>
    protected virtual BoundErrorExpression RewriteErrorExpression(BoundErrorExpression expression) => expression;

    /// <summary>
    /// Rewrites a literal expression. Default implementation returns the original expression.
    /// </summary>
    /// <param name="expression">The <see cref="BoundLiteralExpression"/> to rewrite.</param>
    /// <returns>The rewritten expression.</returns>
    protected virtual BoundLiteralExpression RewriteLiteralExpression(BoundLiteralExpression expression) => expression;

    /// <summary>
    /// Rewrites a variable expression, including any index expressions.
    /// </summary>
    /// <param name="expression">The <see cref="BoundVariableExpression"/> to rewrite.</param>
    /// <returns>The rewritten expression (or the original instance if unchanged).</returns>
    protected virtual BoundVariableExpression RewriteVariableExpression(BoundVariableExpression expression)
    {
        var anyRewritten = RewriteExpressionCollection(expression.IndexExpressions, out var rewrittenIndices);
        return anyRewritten ? new BoundVariableExpression(expression.Variable, rewrittenIndices) : expression;
    }

    /// <summary>
    /// Rewrites an assignment expression by rewriting the variable and source expressions.
    /// </summary>
    /// <param name="expression">The <see cref="BoundAssignmentExpression"/> to rewrite.</param>
    /// <returns>The rewritten assignment expression or the original if unchanged.</returns>
    protected virtual BoundAssignmentExpression RewriteAssignmentExpression(BoundAssignmentExpression expression)
    {
        var variableExpression = RewriteVariableExpression(expression.VariableExpression);
        var sourceExpression = RewriteBoundExpression(expression.SourceExpression);

        return variableExpression != expression.VariableExpression || sourceExpression != expression.SourceExpression
            ? new BoundAssignmentExpression(variableExpression, sourceExpression) : expression;
    }

    /// <summary>
    /// Rewrites a unary expression by rewriting its operand.
    /// </summary>
    /// <param name="expression">The <see cref="BoundUnaryExpression"/> to rewrite.</param>
    /// <returns>The rewritten unary expression or the original if unchanged.</returns>
    protected virtual BoundUnaryExpression RewriteUnaryExpression(BoundUnaryExpression expression)
    {
        var operand = RewriteBoundExpression(expression.Operand);
        return operand != expression.Operand ? new BoundUnaryExpression(expression.Operator, operand) : expression;
    }

    /// <summary>
    /// Rewrites a binary expression by rewriting its left and right operands.
    /// </summary>
    /// <param name="expression">The <see cref="BoundBinaryExpression"/> to rewrite.</param>
    /// <returns>The rewritten binary expression or the original if unchanged.</returns>
    protected virtual BoundBinaryExpression RewriteBinaryExpression(BoundBinaryExpression expression)
    {
        var leftOperand = RewriteBoundExpression(expression.LeftOperand);
        var rightOperand = RewriteBoundExpression(expression.RightOperand);

        return leftOperand != expression.LeftOperand || rightOperand != expression.RightOperand
            ? new BoundBinaryExpression(leftOperand, expression.Operator, rightOperand) : expression;
    }

    /// <summary>
    /// Rewrites an array expression by rewriting its element expressions.
    /// </summary>
    /// <param name="expression">The <see cref="BoundArrayExpression"/> to rewrite.</param>
    /// <returns>The rewritten array expression or the original if unchanged.</returns>
    protected virtual BoundArrayExpression RewriteArrayExpression(BoundArrayExpression expression)
    {
        bool rewritten = RewriteExpressionCollection(expression.ElementExpressions, out var rewrittenElements);
        return rewritten ? new BoundArrayExpression(expression.Type, rewrittenElements) : expression;
    }

    /// <summary>
    /// Rewrites a call expression by rewriting its arguments and index expressions.
    /// </summary>
    /// <param name="expression">The <see cref="BoundCallExpression"/> to rewrite.</param>
    /// <returns>The rewritten call expression or the original if unchanged.</returns>
    protected virtual BoundCallExpression RewriteCallExpression(BoundCallExpression expression)
    {
        var argumentsRewritten = RewriteExpressionCollection(
          expression.ArgumentExpressions, out var rewrittenArguments);
        var indicesRewritten = RewriteExpressionCollection(expression.IndexExpressions, out var rewrittenIndices);

        return argumentsRewritten || indicesRewritten
            ? new BoundCallExpression(expression.Function, expression.Import, rewrittenArguments, rewrittenIndices)
            : expression;
    }

    /// <summary>
    /// Rewrites a new-object expression by rewriting its constructor arguments.
    /// </summary>
    /// <param name="expression">The <see cref="BoundNewObjectExpression"/> to rewrite.</param>
    /// <returns>The rewritten new-object expression or the original if unchanged.</returns>
    protected virtual BoundNewObjectExpression RewriteNewObjectExpression(BoundNewObjectExpression expression)
    {
        bool rewritten = RewriteExpressionCollection(expression.ArgumentExpressions, out var rewrittenArguments);
        return rewritten
            ? new BoundNewObjectExpression(expression.Class, expression.Import, rewrittenArguments) : expression;
    }

    /// <summary>
    /// Rewrites an access expression by rewriting the member expression and any access expressions.
    /// </summary>
    /// <param name="expression">The <see cref="BoundAccessExpression"/> to rewrite.</param>
    /// <returns>The rewritten access expression or the original if unchanged.</returns>
    protected virtual BoundAccessExpression RewriteAccessExpression(BoundAccessExpression expression)
    {
        var memberExpression = RewriteBoundExpression(expression.MemberExpression);
        var anyRewritten = RewriteExpressionCollection(expression.AccessExpressions, out var rewrittenAccessExpressions);

        return memberExpression != expression.MemberExpression || anyRewritten
            ? new BoundAccessExpression(rewrittenAccessExpressions, memberExpression) : expression;
    }

    /// <summary>
    /// Rewrites a conversion expression by rewriting the inner expression.
    /// </summary>
    /// <param name="expression">The <see cref="BoundConversionExpression"/> to rewrite.</param>
    /// <returns>The rewritten conversion expression or the original if unchanged.</returns>
    protected virtual BoundConversionExpression RewriteConversionExpression(BoundConversionExpression expression)
    {
        var rewrittenInner = RewriteBoundExpression(expression.Expression);
        return rewrittenInner != expression.Expression
            ? new BoundConversionExpression(expression.Type, rewrittenInner) : expression;
    }

    /// <summary>
    /// Rewrites the provided <paramref name="statement"/> by dispatching to the more specific rewrite methods.
    /// </summary>
    /// <param name="statement">The bound statement to rewrite.</param>
    /// <returns>The rewritten bound statement (may be the same instance if no changes were made).</returns>
    public BoundStatement RewriteBoundStatement(BoundStatement statement) => statement switch
    {
        BoundBlockStatement blockStatement => RewriteBlockStatement(blockStatement),
        BoundExpressionStatement expressionStatement => RewriteExpressionStatement(expressionStatement),
        BoundVariableStatement variableDeclarationStatement => RewriteVariableDeclarationStatement(variableDeclarationStatement),
        BoundIfStatement ifStatement => RewriteIfStatement(ifStatement),
        BoundLoopStatement loopStatement => RewriteLoopStatement(loopStatement),
        BoundWhileStatement whileStatement => RewriteWhileStatement(whileStatement),
        BoundForStatement forStatement => RewriteForStatement(forStatement),
        BoundLabelStatement labelStatement => RewriteLabelStatement(labelStatement),
        BoundGotoStatement gotoStatement => RewriteGotoStatement(gotoStatement),
        BoundConditionalGotoStatement conditionalGotoStatement => RewriteConditionalGotoStatement(conditionalGotoStatement),
        BoundReturnStatement returnStatement => RewriteReturnStatement(returnStatement),
        _ => throw new Exception($"Unexpected bound statement kind: {statement.Kind}."),
    };

    /// <summary>
    /// Helper that rewrites a collection of statements and produces a new immutable array only if any element changed.
    /// </summary>
    /// <param name="statements">The original statements.</param>
    /// <param name="rewrittenStatements">Outputs the rewritten statements or the original array when no changes occurred.</param>
    /// <returns><c>true</c> when any statement was rewritten; otherwise <c>false</c>.</returns>
    private bool RewriteStatementCollection(
      ImmutableArray<BoundStatement> statements, out ImmutableArray<BoundStatement> rewrittenStatements) =>
        RewriteCollection(statements, RewriteBoundStatement, out rewrittenStatements);

    /// <summary>
    /// Rewrites a block statement by rewriting its child statements.
    /// </summary>
    /// <param name="statement">The <see cref="BoundBlockStatement"/> to rewrite.</param>
    /// <returns>The rewritten block statement or the original if unchanged.</returns>
    protected virtual BoundBlockStatement RewriteBlockStatement(BoundBlockStatement statement)
    {
        return RewriteStatementCollection(statement.Statements, out var statements)
            ? new BoundBlockStatement(statements) : statement;
    }

    /// <summary>
    /// Rewrites an expression statement by rewriting its contained expression.
    /// </summary>
    /// <param name="statement">The <see cref="BoundExpressionStatement"/> to rewrite.</param>
    /// <returns>The rewritten expression statement or the original if unchanged.</returns>
    protected virtual BoundExpressionStatement RewriteExpressionStatement(BoundExpressionStatement statement)
    {
        var expression = RewriteBoundExpression(statement.Expression);
        return expression != statement.Expression ? new BoundExpressionStatement(expression) : statement;
    }

    /// <summary>
    /// Rewrites a variable declaration statement by rewriting its initializer/source expression.
    /// </summary>
    /// <param name="statement">The <see cref="BoundVariableStatement"/> to rewrite.</param>
    /// <returns>The rewritten variable statement or the original if unchanged.</returns>
    protected virtual BoundVariableStatement RewriteVariableDeclarationStatement(BoundVariableStatement statement)
    {
        var sourceExpression = RewriteBoundExpression(statement.SourceExpression);
        return sourceExpression != statement.SourceExpression
            ? new BoundVariableStatement(statement.Variable, sourceExpression) : statement;
    }

    /// <summary>
    /// Rewrites an if statement by rewriting its conditions and body statements.
    /// </summary>
    /// <param name="statement">The <see cref="BoundIfStatement"/> to rewrite.</param>
    /// <returns>The rewritten if statement or the original if unchanged.</returns>
    protected virtual BoundStatement RewriteIfStatement(BoundIfStatement statement)
    {
        var conditionsRewritten = RewriteExpressionCollection(statement.ConditionExpressions, out var conditionExpressions);
        var bodiesRewritten = RewriteStatementCollection(statement.BodyStatements, out var bodyStatements);

        return conditionsRewritten || bodiesRewritten
            ? new BoundIfStatement(conditionExpressions, bodyStatements) : statement;
    }

    /// <summary>
    /// Rewrites a loop statement by rewriting initialization, condition, increment and body as present.
    /// </summary>
    /// <param name="statement">The <see cref="BoundLoopStatement"/> to rewrite.</param>
    /// <returns>The rewritten loop statement or the original if unchanged.</returns>
    protected virtual BoundStatement RewriteLoopStatement(BoundLoopStatement statement)
    {
        var continueLabel = statement.ContinueLabel;
        var breakLabel = statement.BreakLabel;

        BoundStatement? initializationStatement = null;
        if (statement.InitializationStatement != null)
            initializationStatement = RewriteBoundStatement(statement.InitializationStatement);

        var conditionExpression = RewriteBoundExpression(statement.ConditionExpression);

        BoundStatement? incrementStatement = null;
        if (statement.IncrementStatement != null)
            incrementStatement = RewriteBoundStatement(statement.IncrementStatement);

        var bodyStatement = RewriteBoundStatement(statement.BodyStatement);

        return initializationStatement != statement.InitializationStatement
               || conditionExpression != statement.ConditionExpression
               || incrementStatement != statement.IncrementStatement
               || bodyStatement != statement.BodyStatement
            ? new BoundLoopStatement(continueLabel, breakLabel, initializationStatement, conditionExpression,
              incrementStatement, bodyStatement) : statement;
    }

    /// <summary>
    /// Rewrites a while statement by rewriting its condition and body.
    /// </summary>
    /// <param name="statement">The <see cref="BoundWhileStatement"/> to rewrite.</param>
    /// <returns>The rewritten while statement or the original if unchanged.</returns>
    protected virtual BoundStatement RewriteWhileStatement(BoundWhileStatement statement)
    {
        var conditionExpression = RewriteBoundExpression(statement.ConditionExpression);
        var bodyStatement = RewriteBoundStatement(statement.BodyStatement);

        return conditionExpression != statement.ConditionExpression || bodyStatement != statement.BodyStatement
            ? new BoundWhileStatement(statement.ContinueLabel, statement.BreakLabel, conditionExpression, bodyStatement)
            : statement;
    }

    /// <summary>
    /// Rewrites a for statement by rewriting the start/end expressions and the body.
    /// </summary>
    /// <param name="statement">The <see cref="BoundForStatement"/> to rewrite.</param>
    /// <returns>The rewritten for statement or the original if unchanged.</returns>
    protected virtual BoundStatement RewriteForStatement(BoundForStatement statement)
    {
        var startExpression = RewriteBoundExpression(statement.StartExpression);
        var endExpression = RewriteBoundExpression(statement.EndExpression);
        var bodyStatement = RewriteBoundStatement(statement.BodyStatement);

        return startExpression != statement.StartExpression
               || endExpression != statement.EndExpression
               || bodyStatement != statement.BodyStatement
            ? new BoundForStatement(statement.ContinueLabel, statement.BreakLabel, statement.Variable, startExpression,
              endExpression, bodyStatement) : statement;
    }

    /// <summary>
    /// Rewrites a label statement. Default implementation returns the original statement.
    /// </summary>
    /// <param name="statement">The <see cref="BoundLabelStatement"/> to rewrite.</param>
    /// <returns>The rewritten label statement.</returns>
    protected virtual BoundLabelStatement RewriteLabelStatement(BoundLabelStatement statement) => statement;

    /// <summary>
    /// Rewrites a goto statement. Default implementation returns the original statement.
    /// </summary>
    /// <param name="statement">The <see cref="BoundGotoStatement"/> to rewrite.</param>
    /// <returns>The rewritten goto statement.</returns>
    protected virtual BoundGotoStatement RewriteGotoStatement(BoundGotoStatement statement) => statement;

    /// <summary>
    /// Rewrites a conditional goto by rewriting its condition expression.
    /// </summary>
    /// <param name="statement">The <see cref="BoundConditionalGotoStatement"/> to rewrite.</param>
    /// <returns>The rewritten conditional goto or the original if unchanged.</returns>
    protected virtual BoundConditionalGotoStatement RewriteConditionalGotoStatement(BoundConditionalGotoStatement statement)
    {
        var conditionExpression = RewriteBoundExpression(statement.ConditionExpression);
        return conditionExpression != statement.ConditionExpression
            ? new BoundConditionalGotoStatement(conditionExpression, statement.Label) : statement;
    }

    /// <summary>
    /// Rewrites a return statement by rewriting its return expression if present.
    /// </summary>
    /// <param name="statement">The <see cref="BoundReturnStatement"/> to rewrite.</param>
    /// <returns>The rewritten return statement or the original if unchanged.</returns>
    protected virtual BoundReturnStatement RewriteReturnStatement(BoundReturnStatement statement)
    {
        var expression = statement.Expression != null ? RewriteBoundExpression(statement.Expression) : null;
        return expression != statement.Expression ? new BoundReturnStatement(expression) : statement;
    }
}