using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Lowering;

internal sealed class Lowerer : BoundTreeRewriter
{
    private Lowerer()
    {
    }

    public static BoundBlockStatement Lower(BoundBlockStatement rootBlockStatement)
    {
        var lowerer = new Lowerer();
        BoundBlockStatement result = lowerer.RewriteBlockStatement(rootBlockStatement);
        
        return Flatten(result);
    }

    private static BoundBlockStatement Flatten(BoundBlockStatement rootBlockStatement)
    {
        var statements = ImmutableArray.CreateBuilder<BoundStatement>();
        
        var statementStack = new Stack<BoundStatement>(rootBlockStatement.Statements.Reverse());
        while (statementStack.Count > 0)
        {
            var currentStatement = statementStack.Pop();
            if (currentStatement is BoundBlockStatement blockStatement)
            {
                foreach (var statement in blockStatement.Statements.Reverse())
                {
                    statementStack.Push(statement);
                }
            }
            else
            {
                statements.Add(currentStatement);
            }
        }

        return new BoundBlockStatement(statements.ToImmutableArray());
    }

    protected override BoundStatement RewriteIfStatement(BoundIfStatement statement)
    {
        var endLabel = new BoundLabel(Binder.GetLabelSting());
        var endLabelStatement = new BoundLabelStatement(endLabel);
        var endGotoStatement = new BoundGotoStatement(endLabel);

        var statements = ImmutableArray.CreateBuilder<BoundStatement>();
        for (var i = 0; i < statement.ConditionExpressions.Length; i++)
        {
            var conditionExpression = statement.ConditionExpressions[i] ?? new BoundLiteralExpression(true);

            var bodyLabel = new BoundLabel(Binder.GetLabelSting());
            var bodyLabelStatement = new BoundLabelStatement(bodyLabel);
            var bodyConditionalGotoStatement = new BoundConditionalGotoStatement(conditionExpression, bodyLabel);

            var checkLabel = new BoundLabel(Binder.GetLabelSting());
            var checkLabelStatement = new BoundLabelStatement(checkLabel);
            var checkGotoStatement = new BoundGotoStatement(checkLabel);

            var bodyStatement = RewriteBoundStatement(statement.BodyStatements[i]);

            var blockStatement = new BoundBlockStatement(
            [
                checkGotoStatement, bodyLabelStatement, bodyStatement, endGotoStatement, checkLabelStatement,
                bodyConditionalGotoStatement
            ]);
            statements.Add(blockStatement);
        }

        statements.Add(endLabelStatement);

        var result = new BoundBlockStatement(statements.ToImmutableArray());
        return RewriteBoundStatement(result);
    }

    protected override BoundStatement RewriteLoopStatement(BoundLoopStatement statement)
    {
        var bodyLabel = new BoundLabel(Binder.GetLabelSting());
        var bodyLabelStatement = new BoundLabelStatement(bodyLabel);
        var bodyGotoConditionalStatement = new BoundConditionalGotoStatement(statement.ConditionExpression, bodyLabel);

        var incrementLabel = statement.ContinueLabel;
        var incrementLabelStatement = new BoundLabelStatement(incrementLabel);

        var conditionLabel = new BoundLabel(Binder.GetLabelSting());
        var conditionLabelStatement = new BoundLabelStatement(conditionLabel);
        var conditionGotoStatement = new BoundGotoStatement(conditionLabel);

        var endLabel = statement.BreakLabel;
        var endLabelStatement = new BoundLabelStatement(endLabel);

        var statements = ImmutableArray.CreateBuilder<BoundStatement>();

        if (statement.InitializationStatement != null)
        {
            statements.Add(statement.InitializationStatement);
        }
        statements.Add(conditionGotoStatement);

        statements.Add(bodyLabelStatement);
        statements.Add(statement.BodyStatement);

        statements.Add(incrementLabelStatement);
        if (statement.IncrementStatement != null)
        {
            statements.Add(statement.IncrementStatement);
        }

        statements.Add(conditionLabelStatement);
        statements.Add(bodyGotoConditionalStatement);

        statements.Add(endLabelStatement);

        var result = new BoundBlockStatement(statements.ToImmutableArray());

        return RewriteBoundStatement(result);
    }

    protected override BoundStatement RewriteWhileStatement(BoundWhileStatement statement)
    {
        var continueLabel = statement.ContinueLabel;
        var breakLabel = statement.BreakLabel;

        var conditionExpression = statement.ConditionExpression;
        var bodyStatement = statement.BodyStatement;

        var loopStatement = new BoundLoopStatement(continueLabel, breakLabel, null, conditionExpression, null,
            bodyStatement);

        return RewriteBoundStatement(loopStatement);
    }

    protected override BoundStatement RewriteForStatement(BoundForStatement statement)
    {
        var continueLabel = statement.ContinueLabel;
        var breakLabel = statement.BreakLabel;

        var variableDeclarationStatement = new BoundVariableStatement(statement.Variable, statement.StartExpression);

        var variableExpression = new BoundVariableExpression(statement.Variable, []);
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