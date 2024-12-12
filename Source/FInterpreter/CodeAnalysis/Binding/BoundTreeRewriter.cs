
using System.Collections.Immutable;

namespace FInterpreter.CodeAnalysis.Binding;

internal abstract class BoundTreeRewriter
{
    public BoundExpression RewriteBoundExpression(BoundExpression expression)
    {
        return expression switch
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
    }

    private bool RewriteExpressionCollection(ImmutableArray<BoundExpression?> expressions, out ImmutableArray<BoundExpression?> rewrittenExpressions)
    {
        var rewrittenExpressionsBuilder = ImmutableArray.CreateBuilder<BoundExpression?>();
        for (int i = 0; i < expressions.Length; i++)
        {
            var expression = expressions[i];
            if (expression == null)
            {
                rewrittenExpressionsBuilder.Add(expression);
                continue;
            }

            var rewrittenExpression = RewriteBoundExpression(expression);
            if (rewrittenExpression != expression)
            {
                rewrittenExpressionsBuilder.Add(rewrittenExpression);

                for (int j = i + 1; j < expressions.Length; j++)
                {
                    expression = expressions[j];
                    if (expression == null)
                    {
                        rewrittenExpressionsBuilder.Add(expression);
                        continue;
                    }

                    rewrittenExpression = RewriteBoundExpression(expression);
                    rewrittenExpressionsBuilder.Add(rewrittenExpression);
                }

                break;
            }

            rewrittenExpressionsBuilder.Add(rewrittenExpression);

            if (i == expressions.Length - 1)
            {
                rewrittenExpressions = [];
                return false;
            }
        }

        rewrittenExpressions = rewrittenExpressionsBuilder.ToImmutableArray();
        return true;
    }

    protected virtual BoundErrorExpression RewriteErrorExpression(BoundErrorExpression expression)
    {
        return expression;
    }

    protected virtual BoundLiteralExpression RewriteLiteralExpression(BoundLiteralExpression expression)
    {
        return expression;
    }

    protected virtual BoundVariableExpression RewriteVariableExpression(BoundVariableExpression expression)
    {
        var indexExpressions = expression.IndexExpressions.Cast<BoundExpression?>().ToImmutableArray();
        var rewritten = RewriteExpressionCollection(indexExpressions, out var rewrittenExpressions);
        var rewrittenIndexExpressions = rewrittenExpressions.Cast<BoundExpression>().ToImmutableArray();

        return rewritten
            ? new BoundVariableExpression(expression.Variable, rewrittenIndexExpressions)
            : expression;
    }

    protected virtual BoundAssignmentExpression RewriteAssignmentExpression(BoundAssignmentExpression expression)
    {
        var variableExpression = RewriteVariableExpression(expression.VariableExpression);
        var sourceExpression = RewriteBoundExpression(expression.SourceExpression);
        return variableExpression != expression.VariableExpression || sourceExpression != expression.SourceExpression
            ? new BoundAssignmentExpression(variableExpression, sourceExpression)
            : expression;
    }

    protected virtual BoundUnaryExpression RewriteUnaryExpression(BoundUnaryExpression expression)
    {
        var operand = RewriteBoundExpression(expression.Operand);
        return operand != expression.Operand ? new BoundUnaryExpression(expression.Operator, operand) : expression;
    }

    protected virtual BoundBinaryExpression RewriteBinaryExpression(BoundBinaryExpression expression)
    {
        var leftOperand = RewriteBoundExpression(expression.LeftOperand);
        var rightOperand = RewriteBoundExpression(expression.RightOperand);
        return leftOperand != expression.LeftOperand || rightOperand != expression.RightOperand
            ? new BoundBinaryExpression(leftOperand, expression.Operator, rightOperand)
            : expression;
    }

    protected virtual BoundArrayExpression RewriteArrayExpression(BoundArrayExpression expression)
    {
        var elementExpressions = expression.ElementExpressions.Cast<BoundExpression?>().ToImmutableArray();
        bool rewritten = RewriteExpressionCollection(elementExpressions, out var rewrittenExpressions);
        var rewrittenElementExpressions = rewrittenExpressions.Cast<BoundExpression>().ToImmutableArray();

        return rewritten
            ? new BoundArrayExpression(expression.Type, rewrittenElementExpressions)
            : expression;
    }

    protected virtual BoundCallExpression RewriteCallExpression(BoundCallExpression expression)
    {
        var argumentExpressions = expression.ArgumentExpressions.Cast<BoundExpression?>().ToImmutableArray();
        bool rewritten = RewriteExpressionCollection(argumentExpressions, out var rewrittenExpressions);
        var rewrittenArgumentExpressions = rewrittenExpressions.Cast<BoundExpression>().ToImmutableArray();

        return rewritten
            ? new BoundCallExpression(expression.Function, expression.ImportVariable, rewrittenArgumentExpressions)
            : expression;
    }

    protected virtual BoundNewObjectExpression RewriteNewObjectExpression(BoundNewObjectExpression expression)
    {
        var argumentExpressions = expression.ArgumentExpressions.Cast<BoundExpression?>().ToImmutableArray();
        bool rewritten = RewriteExpressionCollection(argumentExpressions, out var rewrittenExpressions);
        var rewrittenArgumentExpressions = rewrittenExpressions.Cast<BoundExpression>().ToImmutableArray();

        return rewritten
            ? new BoundNewObjectExpression(expression.Class, expression.ImportVariable, rewrittenArgumentExpressions)
            : expression;
    }

    protected virtual BoundAccessExpression RewriteAccessExpression(BoundAccessExpression expression)
    {
        var memberExpression = RewriteBoundExpression(expression.MemberExpression);

        var variableExpressions = expression.VariableExpressions.Cast<BoundExpression?>().ToImmutableArray();
        var rewritten = RewriteExpressionCollection(variableExpressions, out var rewrittenExpressions);
        var rewrittenVariableExpressions = rewrittenExpressions.Cast<BoundVariableExpression>().ToImmutableArray();

        return memberExpression != expression.MemberExpression || rewritten
            ? new BoundAccessExpression(rewrittenVariableExpressions, memberExpression)
            : expression;
    }

    protected virtual BoundConversionExpression RewriteConversionExpression(BoundConversionExpression expression)
    {
        var conversionExpression = RewriteBoundExpression(expression.Expression);
        return conversionExpression != expression.Expression
            ? new BoundConversionExpression(expression.Type, conversionExpression)
            : expression;
    }

    public BoundStatement RewriteBoundStatement(BoundStatement statement)
    {
        return statement switch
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
    }

    private bool RewriteStatementCollection(ImmutableArray<BoundStatement> statements, out ImmutableArray<BoundStatement> rewrittenStatements)
    {
        var rewrittenStatementsBuilder = ImmutableArray.CreateBuilder<BoundStatement>();
        for (int i = 0; i < statements.Length; i++)
        {
            var statement = RewriteBoundStatement(statements[i]);
            if (statement != statements[i])
            {
                rewrittenStatementsBuilder.Add(statement);

                for (int j = i + 1; j < statements.Length; j++)
                {
                    statement = RewriteBoundStatement(statements[j]);
                    rewrittenStatementsBuilder.Add(statement);
                }

                break;
            }

            rewrittenStatementsBuilder.Add(statement);

            if (i == statements.Length - 1)
            {
                rewrittenStatements = [];
                return false;
            }
        }

        rewrittenStatements = rewrittenStatementsBuilder.ToImmutableArray();
        return true;
    }
    
    protected virtual BoundBlockStatement RewriteBlockStatement(BoundBlockStatement statement)
    {
        return RewriteStatementCollection(statement.Statements, out var statements)
            ? new BoundBlockStatement(statements)
            : statement;
    }

    protected virtual BoundExpressionStatement RewriteExpressionStatement(BoundExpressionStatement statement)
    {
        var expression = RewriteBoundExpression(statement.Expression);
        return expression != statement.Expression ? new BoundExpressionStatement(expression) : statement;
    }

    protected virtual BoundVariableStatement RewriteVariableDeclarationStatement(BoundVariableStatement statement)
    {
        var sourceExpression = RewriteBoundExpression(statement.SourceExpression);
        return sourceExpression != statement.SourceExpression
            ? new BoundVariableStatement(statement.Variable, sourceExpression)
            : statement;
    }

    protected virtual BoundStatement RewriteIfStatement(BoundIfStatement statement)
    {
        var conditionExpressionsRewritten = RewriteExpressionCollection(statement.ConditionExpressions,
                                                                        out var conditionExpressions);
        var bodyStatementsRewritten = RewriteStatementCollection(statement.BodyStatements, out var bodyStatements);

        return conditionExpressionsRewritten || bodyStatementsRewritten
            ? new BoundIfStatement(conditionExpressions, bodyStatements)
            : (BoundStatement)statement;
    }

    protected virtual BoundStatement RewriteLoopStatement(BoundLoopStatement statement)
    {
        var continueLabel = statement.ContinueLabel;
        var breakLabel = statement.BreakLabel;

        BoundStatement? initializationStatement = null;
        if (statement.InitializationStatement != null)
        {
            initializationStatement = RewriteBoundStatement(statement.InitializationStatement);
        }

        var conditionExpression = RewriteBoundExpression(statement.ConditionExpression);

        BoundStatement? incrementStatement = null;
        if (statement.IncrementStatement != null)
        {
            incrementStatement = RewriteBoundStatement(statement.IncrementStatement);
        }

        var bodyStatement = RewriteBoundStatement(statement.BodyStatement);

        return initializationStatement != statement.InitializationStatement
               || conditionExpression != statement.ConditionExpression
               || incrementStatement != statement.IncrementStatement
               || bodyStatement != statement.BodyStatement
            ? new BoundLoopStatement(continueLabel, breakLabel, initializationStatement, conditionExpression,
                                     incrementStatement, bodyStatement)
            : statement;
    }

    protected virtual BoundStatement RewriteWhileStatement(BoundWhileStatement statement)
    {
        var conditionExpression = RewriteBoundExpression(statement.ConditionExpression);
        var bodyStatement = RewriteBoundStatement(statement.BodyStatement);

        return conditionExpression != statement.ConditionExpression || bodyStatement != statement.BodyStatement
            ? new BoundWhileStatement(statement.ContinueLabel, statement.BreakLabel, conditionExpression, bodyStatement)
            : statement;
    }

    protected virtual BoundStatement RewriteForStatement(BoundForStatement statement)
    {
        var startExpression = RewriteBoundExpression(statement.StartExpression);
        var endExpression = RewriteBoundExpression(statement.EndExpression);
        var bodyStatement = RewriteBoundStatement(statement.BodyStatement);

        return startExpression != statement.StartExpression
               || endExpression != statement.EndExpression
               || bodyStatement != statement.BodyStatement
            ? new BoundForStatement(statement.ContinueLabel, statement.BreakLabel, statement.Variable, startExpression,
                                    endExpression, bodyStatement)
            : (BoundStatement)statement;
    }

    protected virtual BoundLabelStatement RewriteLabelStatement(BoundLabelStatement statement)
    {
        return statement;
    }

    protected virtual BoundGotoStatement RewriteGotoStatement(BoundGotoStatement statement)
    {
        return statement;
    }

    protected virtual BoundConditionalGotoStatement RewriteConditionalGotoStatement(BoundConditionalGotoStatement statement)
    {
        var conditionExpression = RewriteBoundExpression(statement.ConditionExpression);
        return conditionExpression != statement.ConditionExpression
            ? new BoundConditionalGotoStatement(conditionExpression, statement.Label)
            : statement;
    }

    protected virtual BoundReturnStatement RewriteReturnStatement(BoundReturnStatement statement)
    {
        var expression = statement.Expression != null ? RewriteBoundExpression(statement.Expression) : null;
        return expression != statement.Expression ? new BoundReturnStatement(expression) : statement;
    }
}