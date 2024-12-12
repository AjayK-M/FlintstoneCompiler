using System.CodeDom.Compiler;
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal static class BoundNodePrinter
{
    public static void WriteTo(this BoundNode node, TextWriter textWriter)
    {
        if (textWriter is IndentedTextWriter indentedTextWriter)
        {
            WriteTo(node, indentedTextWriter);
        }
        else
        {
            WriteTo(node, new IndentedTextWriter(textWriter));
        }
    }

    private static void WriteTo(this BoundNode node, IndentedTextWriter textWriter)
    {
        switch (node.Kind)
        {
            case BoundNodeKind.BlockStatement:
                WriteBlockStatement((BoundBlockStatement)node, textWriter);
                break;
            case BoundNodeKind.ExpressionStatement:
                WriteExpressionStatement((BoundExpressionStatement)node, textWriter);
                break;
            case BoundNodeKind.VariableStatement:
                WriteVariableDeclarationStatement((BoundVariableStatement)node, textWriter);
                break;
            case BoundNodeKind.IfStatement:
                WriteIfStatement((BoundIfStatement)node, textWriter);
                break;
            case BoundNodeKind.WhileStatement:
                WriteWhileStatement((BoundWhileStatement)node, textWriter);
                break;
            case BoundNodeKind.ForStatement:
                WriteForStatement((BoundForStatement)node, textWriter);
                break;
            case BoundNodeKind.LabelStatement:
                WriteLabelStatement((BoundLabelStatement)node, textWriter);
                break;
            case BoundNodeKind.GotoStatement:
                WriteGotoStatement((BoundGotoStatement)node, textWriter);
                break;
            case BoundNodeKind.ConditionalGotoStatement:
                WriteConditionalGotoStatement((BoundConditionalGotoStatement)node, textWriter);
                break;
            case BoundNodeKind.ReturnStatement:
                WriteReturnStatement((BoundReturnStatement)node, textWriter);
                break;
            case BoundNodeKind.ErrorExpression:
                WriteErrorExpression(textWriter);
                break;
            case BoundNodeKind.LiteralExpression:
                WriteLiteralExpression((BoundLiteralExpression)node, textWriter);
                break;
            case BoundNodeKind.VariableExpression:
                WriteVariableExpression((BoundVariableExpression)node, textWriter);
                break;
            case BoundNodeKind.AssignmentExpression:
                WriteAssignmentExpression((BoundAssignmentExpression)node, textWriter);
                break;
            case BoundNodeKind.UnaryExpression:
                WriteUnaryExpression((BoundUnaryExpression)node, textWriter);
                break;
            case BoundNodeKind.BinaryExpression:
                WriteBinaryExpression((BoundBinaryExpression)node, textWriter);
                break;
            case BoundNodeKind.ArrayExpression:
                WriteArrayExpression((BoundArrayExpression)node, textWriter);
                break;
            case BoundNodeKind.CallExpression:
                WriteCallExpression((BoundCallExpression)node, textWriter);
                break;
            case BoundNodeKind.NewObjectExpression:
                WriteNewObjectExpression((BoundNewObjectExpression)node, textWriter);
                break;
            case BoundNodeKind.MemberExpression:
                WriteAccessExpression((BoundAccessExpression)node, textWriter);
                break;
            case BoundNodeKind.ConversionExpression:
                WriteConversionExpression((BoundConversionExpression)node, textWriter);
                break;
        }
    }

    private static void WriteNestedExpression(this IndentedTextWriter textWriter, int parentPrecedence,
                                              BoundExpression expression)
    {
        if (expression is BoundUnaryExpression unaryExpression)
        {
            int precedence = SyntaxFacts.GetUnaryOperatorPrecedence(unaryExpression.Operator.SyntaxKind);
            textWriter.WriteNestedExpression(parentPrecedence, precedence, unaryExpression);
        }
        else if (expression is BoundBinaryExpression binaryExpression)
        {
            int precedence = SyntaxFacts.GetBinaryOperatorPrecedence(binaryExpression.Operator.SyntaxKind);
            textWriter.WriteNestedExpression(parentPrecedence, precedence, binaryExpression);
        }
        else
        {
            expression.WriteTo(textWriter);
        }
    }

    private static void WriteNestedExpression(this IndentedTextWriter textWriter, int parentPrecedence, int precedence,
                                              BoundExpression expression)
    {
        var needsParenthesis = parentPrecedence >= precedence;

        if (needsParenthesis)
        {
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        }

        expression.WriteTo(textWriter);

        if (needsParenthesis)
        {
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
        }
    }

    private static void WriteNestedStatement(this IndentedTextWriter textWriter, BoundStatement statement)
    {
        if (statement is BoundBlockStatement blockStatement)
        {
            WriteBlockStatement(blockStatement, textWriter);
        }
        else
        {
            textWriter.Indent++;
            statement.WriteTo(textWriter);
            textWriter.Indent--;
        }
    }

    private static void WriteBlockStatement(BoundBlockStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenBraceToken));
        textWriter.WriteLine();
        textWriter.Indent++;

        foreach (var statement in node.Statements)
        {
            statement.WriteTo(textWriter);
        }

        textWriter.Indent--;
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseBraceToken));
        textWriter.WriteLine();
    }

    private static void WriteExpressionStatement(BoundExpressionStatement node, IndentedTextWriter textWriter)
    {
        node.Expression.WriteTo(textWriter);
        textWriter.WriteLine();
    }

    private static void WriteVariableDeclarationStatement(BoundVariableStatement node, IndentedTextWriter textWriter)
    {
        string? keyword = !node.Variable.IsReadOnly
            ? SyntaxFacts.GetText(SyntaxKind.LetKeyword)
            : SyntaxFacts.GetText(SyntaxKind.ConstKeyword);

        textWriter.WriteKeyword(keyword);
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Variable.Name);
        textWriter.WriteSpace();
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.EqualsToken));
        textWriter.WriteSpace();
        node.SourceExpression.WriteTo(textWriter);
        textWriter.WriteLine();
    }

    private static void WriteIfStatement(BoundIfStatement node, IndentedTextWriter textWriter)
    {
        var ifKeyword = SyntaxFacts.GetText(SyntaxKind.IfKeyword);
        var elseKeyword = SyntaxFacts.GetText(SyntaxKind.ElseKeyword);
        var elseIfKeyword = ifKeyword + " " + elseKeyword;

        for (int i = 0; i < node.ConditionExpressions.Length; i++)
        {
            var conditionExpression = node.ConditionExpressions[i];
            var bodyStatement = node.BodyStatements[i];

            textWriter.WriteKeyword(i == 0 ? ifKeyword : conditionExpression == null ? elseKeyword : elseIfKeyword);
            textWriter.WriteSpace();
            if (conditionExpression != null)
            {
                textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
                conditionExpression.WriteTo(textWriter);
                textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
            }
            textWriter.WriteLine();

            textWriter.WriteNestedStatement(bodyStatement);
        }
    }

    private static void WriteWhileStatement(BoundWhileStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.WhileKeyword));
        textWriter.WriteSpace();
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        node.ConditionExpression.WriteTo(textWriter);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
        textWriter.WriteLine();

        textWriter.WriteNestedStatement(node.BodyStatement);
    }

    private static void WriteForStatement(BoundForStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ForKeyword));
        textWriter.WriteSpace();
        node.StartExpression.WriteTo(textWriter);
        textWriter.WriteSpace();
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ToKeyword));
        textWriter.WriteSpace();
        node.EndExpression.WriteTo(textWriter);
        textWriter.WriteLine();

        textWriter.WriteNestedStatement(node.BodyStatement);
    }

    private static void WriteLabelStatement(BoundLabelStatement node, IndentedTextWriter textWriter)
    {
        var indent = textWriter.Indent;

        textWriter.Indent -= indent;

        textWriter.WriteIdentifier($"label");
        textWriter.WriteSpace();
        textWriter.WriteIdentifier($"{node.Label.Name}");
        textWriter.WritePunctuation(":");
        textWriter.WriteLine();

        textWriter.Indent += indent;
    }

    private static void WriteGotoStatement(BoundGotoStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword("goto");
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Label.Name);
        textWriter.WriteLine();
    }

    private static void WriteConditionalGotoStatement(BoundConditionalGotoStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword("goto");
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Label.Name);
        textWriter.WriteSpace();
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.IfKeyword));
        textWriter.WriteSpace();
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        node.ConditionExpression.WriteTo(textWriter);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
        textWriter.WriteLine();
    }

    private static void WriteReturnStatement(BoundReturnStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ReturnKeyword));
        textWriter.WriteSpace();
        node.Expression?.WriteTo(textWriter);
        textWriter.WriteLine();
    }

    private static void WriteErrorExpression(IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword("?");
    }

    private static void WriteLiteralExpression(BoundLiteralExpression node, IndentedTextWriter textWriter)
    {
        var value = node.Value.ToString() ?? string.Empty;

        if (node.Type == BuiltInTypes.Error)
        {
            textWriter.WriteKeyword("?");
        }
        else if (node.Type == BuiltInTypes.Bool)
        {
            textWriter.WriteKeyword(value);
        }
        else if (node.Type == BuiltInTypes.Int || node.Type == BuiltInTypes.Double)
        {
            textWriter.WriteNumber(value);
        }
        else if (node.Type == BuiltInTypes.String)
        {
            textWriter.WriteString(value);
        }
        else
        {
            throw new Exception($"Unexpected literal expression type: {node.Type}.");
        }
    }

    private static void WriteVariableExpression(BoundVariableExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteIdentifier(node.Variable.Name);
        foreach (var IndexExpression in node.IndexExpressions)
        {
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenSquareBracketToken));
            IndexExpression.WriteTo(textWriter);
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseSquareBracketToken));
        }
    }

    private static void WriteAssignmentExpression(BoundAssignmentExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteIdentifier(node.VariableExpression.Variable.Name);
        foreach (var IndexExpression in node.VariableExpression.IndexExpressions)
        {
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenSquareBracketToken));
            IndexExpression.WriteTo(textWriter);
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseSquareBracketToken));
        }
        textWriter.WriteSpace();
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.EqualsToken));
        textWriter.WriteSpace();
        node.SourceExpression.WriteTo(textWriter);
    }

    private static void WriteUnaryExpression(BoundUnaryExpression node, IndentedTextWriter textWriter)
    {
        var precedence = SyntaxFacts.GetUnaryOperatorPrecedence(node.Operator.SyntaxKind);
        var @operator = SyntaxFacts.GetText(node.Operator.SyntaxKind) ?? string.Empty;

        textWriter.WritePunctuation(@operator);
        textWriter.WriteNestedExpression(precedence, node.Operand);
    }

    private static void WriteBinaryExpression(BoundBinaryExpression node, IndentedTextWriter textWriter)
    {
        var precedence = SyntaxFacts.GetBinaryOperatorPrecedence(node.Operator.SyntaxKind);
        var @operator = SyntaxFacts.GetText(node.Operator.SyntaxKind) ?? string.Empty;

        textWriter.WriteNestedExpression(precedence, node.LeftOperand);
        textWriter.WriteSpace();
        textWriter.WritePunctuation(@operator);
        textWriter.WriteSpace();
        textWriter.WriteNestedExpression(precedence, node.RightOperand);
    }

    private static void WriteArrayExpression(BoundArrayExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenSquareBracketToken));
        for (int i = 0; i < node.ElementExpressions.Length; i++)
        {
            var elementExpression = node.ElementExpressions[i];
            elementExpression.WriteTo(textWriter);

            if (i != node.ElementExpressions.Length - 1)
            {
                textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CommaToken));
                textWriter.WriteSpace();
            }
        }
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseSquareBracketToken));
    }

    private static void WriteCallExpression(BoundCallExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteIdentifier(node.Function.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        for (int i = 0; i < node.ArgumentExpressions.Length; i++)
        {
            var argumentExpression = node.ArgumentExpressions[i];
            argumentExpression.WriteTo(textWriter);

            if (i != node.ArgumentExpressions.Length - 1)
            {
                textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CommaToken));
                textWriter.WriteSpace();
            }
        }
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }

    private static void WriteNewObjectExpression(BoundNewObjectExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.NewKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Class.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        for (int i = 0; i < node.ArgumentExpressions.Length; i++)
        {
            var argumentExpression = node.ArgumentExpressions[i];
            argumentExpression.WriteTo(textWriter);

            if (i != node.ArgumentExpressions.Length - 1)
            {
                textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CommaToken));
                textWriter.WriteSpace();
            }
        }
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }

    private static void WriteAccessExpression(BoundAccessExpression node, IndentedTextWriter textWriter)
    {
        foreach (var variableExpression in node.VariableExpressions)
        {
            variableExpression.WriteTo(textWriter);
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.PeriodToken));
        }
        node.MemberExpression.WriteTo(textWriter);
    }

    private static void WriteConversionExpression(BoundConversionExpression node, IndentedTextWriter textWriter)
    {
        textWriter.Write(node.Type.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        node.Expression.WriteTo(textWriter);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }
}
