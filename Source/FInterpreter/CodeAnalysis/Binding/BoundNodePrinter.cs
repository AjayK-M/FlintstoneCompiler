using System.CodeDom.Compiler;
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Provides utility methods to write bound nodes to a text writer in a human readable form.
/// </summary>
internal static class BoundNodePrinter
{
    /// <summary>
    /// Writes the text representation of the specified bound node to the provided <see cref="TextWriter"/>.
    /// </summary>
    /// <param name="node">The bound node to write.</param>
    /// <param name="textWriter">The target text writer.</param>
    public static void WriteTo(this BoundNode node, TextWriter textWriter)
    {
        ArgumentNullException.ThrowIfNull(node);
        if (textWriter is IndentedTextWriter indentedTextWriter)
            WriteTo(node, indentedTextWriter);
        else
            WriteTo(node, new IndentedTextWriter(textWriter));
    }

    /// <summary>
    /// Writes the text representation of the specified bound node using an <see cref="IndentedTextWriter"/>.
    /// </summary>
    /// <param name="node">The bound node to write.</param>
    /// <param name="textWriter">The indented text writer to use.</param>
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
            case BoundNodeKind.AccessExpression:
                WriteAccessExpression((BoundAccessExpression)node, textWriter);
                break;
            case BoundNodeKind.ConversionExpression:
                WriteConversionExpression((BoundConversionExpression)node, textWriter);
                break;
            default:
                throw new ArgumentOutOfRangeException(nameof(node), $"Unexpected bound node kind: {node.Kind}");
        }
    }

    /// <summary>
    /// Writes a delimited list of items using the specified write action and separator.
    /// </summary>
    /// <typeparam name="T">The type of items to write.</typeparam>
    /// <param name="textWriter">The writer used to emit text.</param>
    /// <param name="items">The items to write.</param>
    /// <param name="writeItem">The action used to write each item.</param>
    /// <param name="separator">The separator syntax kind to use between items.</param>
    private static void WriteDelimited<T>(IndentedTextWriter textWriter, IEnumerable<T> items, Action<T> writeItem,
      SyntaxKind separator = SyntaxKind.CommaToken)
    {
        bool first = true;
        foreach (var item in items)
        {
            if (!first)
            {
                textWriter.WritePunctuation(SyntaxFacts.GetText(separator));
                textWriter.WriteSpace();
            }
            writeItem(item);
            first = false;
        }
    }

    /// <summary>
    /// Writes an expression while preserving necessary parentheses according to operator precedence.
    /// </summary>
    /// <param name="textWriter">The writer used to emit text.</param>
    /// <param name="parentPrecedence">The precedence level of the parent expression.</param>
    /// <param name="expression">The expression to write.</param>
    private static void WriteNestedExpression(this IndentedTextWriter textWriter, int parentPrecedence,
      BoundExpression expression)
    {
        switch (expression)
        {
            case BoundUnaryExpression unaryExpression:
                {
                    int precedence = SyntaxFacts.GetUnaryOperatorPrecedence(unaryExpression.Operator.SyntaxKind);
                    textWriter.WriteNestedExpression(parentPrecedence, precedence, unaryExpression);
                    break;
                }
            case BoundBinaryExpression binaryExpression:
                {
                    int precedence = SyntaxFacts.GetBinaryOperatorPrecedence(binaryExpression.Operator.SyntaxKind);
                    textWriter.WriteNestedExpression(parentPrecedence, precedence, binaryExpression);
                    break;
                }
            default:
                expression.WriteTo(textWriter);
                break;
        }
    }

    /// <summary>
    /// Writes an expression and wraps it in parentheses when the parent's precedence requires it.
    /// </summary>
    /// <param name="textWriter">The writer used to emit text.</param>
    /// <param name="parentPrecedence">The precedence level of the parent expression.</param>
    /// <param name="precedence">The precedence of the expression being written.</param>
    /// <param name="expression">The expression to write.</param>
    private static void WriteNestedExpression(this IndentedTextWriter textWriter, int parentPrecedence, int precedence,
      BoundExpression expression)
    {
        var needsParenthesis = parentPrecedence >= precedence;

        if (needsParenthesis)
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));

        expression.WriteTo(textWriter);

        if (needsParenthesis)
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }

    /// <summary>
    /// Writes a statement, expanding block statements in-place and indenting non-block statements.
    /// </summary>
    /// <param name="textWriter">The writer used to emit text.</param>
    /// <param name="statement">The statement to write.</param>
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

    /// <summary>
    /// Writes a block statement with braces and indentation.
    /// </summary>
    /// <param name="node">The block statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteBlockStatement(BoundBlockStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenBraceToken));
        textWriter.WriteLine();
        textWriter.Indent++;

        foreach (var statement in node.Statements)
            statement.WriteTo(textWriter);

        textWriter.Indent--;
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseBraceToken));
        textWriter.WriteLine();
    }

    /// <summary>
    /// Writes an expression statement followed by a newline.
    /// </summary>
    /// <param name="node">The expression statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteExpressionStatement(BoundExpressionStatement node, IndentedTextWriter textWriter)
    {
        node.Expression.WriteTo(textWriter);
        textWriter.WriteLine();
    }

    /// <summary>
    /// Writes a variable declaration statement (let/const) with its initializer.
    /// </summary>
    /// <param name="node">The variable statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteVariableDeclarationStatement(BoundVariableStatement node, IndentedTextWriter textWriter)
    {
        string? keyword = !node.Variable.ReadOnly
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

    /// <summary>
    /// Writes an if / else-if / else chain.
    /// </summary>
    /// <param name="node">The if statement node containing conditions and bodies.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteIfStatement(BoundIfStatement node, IndentedTextWriter textWriter)
    {
        var ifKeyword = SyntaxFacts.GetText(SyntaxKind.IfKeyword);
        var elseKeyword = SyntaxFacts.GetText(SyntaxKind.ElseKeyword);
        var elseIfKeyword = SyntaxFacts.GetText(SyntaxKind.ElseIfCompound);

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

    /// <summary>
    /// Writes a while statement with its condition and body.
    /// </summary>
    /// <param name="node">The while statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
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

    /// <summary>
    /// Writes a for loop header and body.
    /// </summary>
    /// <param name="node">The for statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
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

    /// <summary>
    /// Writes a label declaration at the top indentation level.
    /// </summary>
    /// <param name="node">The label statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteLabelStatement(BoundLabelStatement node, IndentedTextWriter textWriter)
    {
        var indent = textWriter.Indent;

        textWriter.Indent -= indent;

        textWriter.WriteIdentifier(Constants.label);
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Label.Name);
        textWriter.WritePunctuation(Constants.Colon);
        textWriter.WriteLine();

        textWriter.Indent += indent;
    }

    /// <summary>
    /// Writes a goto statement.
    /// </summary>
    /// <param name="node">The goto statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteGotoStatement(BoundGotoStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(Constants.@goto);
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Label.Name);
        textWriter.WriteLine();
    }

    /// <summary>
    /// Writes a conditional goto (goto ... if ...).
    /// </summary>
    /// <param name="node">The conditional goto node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteConditionalGotoStatement(
      BoundConditionalGotoStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(Constants.@goto);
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

    /// <summary>
    /// Writes a return statement with its optional expression.
    /// </summary>
    /// <param name="node">The return statement node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteReturnStatement(BoundReturnStatement node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.ReturnKeyword));
        textWriter.WriteSpace();
        node.Expression?.WriteTo(textWriter);
        textWriter.WriteLine();
    }

    /// <summary>
    /// Writes a representation for an error expression.
    /// </summary>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteErrorExpression(IndentedTextWriter textWriter) =>
        textWriter.WriteKeyword(Constants.QuestionMark);

    /// <summary>
    /// Writes a literal value formatted according to its type.
    /// </summary>
    /// <param name="node">The literal expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteLiteralExpression(BoundLiteralExpression node, IndentedTextWriter textWriter)
    {
        var value = node.Value?.ToString() ?? "";

        if (node.Type == BuiltInTypes.Error)
            textWriter.WriteKeyword(Constants.QuestionMark);
        else if (node.Type == BuiltInTypes.Bool)
            textWriter.WriteKeyword(value);
        else if (node.Type == BuiltInTypes.Int || node.Type == BuiltInTypes.Double)
            textWriter.WriteNumber(value);
        else if (node.Type == BuiltInTypes.String)
            textWriter.WriteString(value);
        else
            throw new Exception($"Unexpected literal expression type: {node.Type}.");
    }

    /// <summary>
    /// Writes a variable expression including its name and any index expressions.
    /// </summary>
    /// <param name="node">The variable expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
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

    /// <summary>
    /// Writes an assignment expression including the left-hand target and the source expression.
    /// </summary>
    /// <param name="node">The assignment expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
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

    /// <summary>
    /// Writes a unary expression, taking operator precedence into account.
    /// </summary>
    /// <param name="node">The unary expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteUnaryExpression(BoundUnaryExpression node, IndentedTextWriter textWriter)
    {
        var precedence = SyntaxFacts.GetUnaryOperatorPrecedence(node.Operator.SyntaxKind);
        var @operator = SyntaxFacts.GetText(node.Operator.SyntaxKind) ?? "";

        textWriter.WritePunctuation(@operator);
        textWriter.WriteNestedExpression(precedence, node.Operand);
    }

    /// <summary>
    /// Writes a binary expression with appropriate spacing and nested parenthesis as required.
    /// </summary>
    /// <param name="node">The binary expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteBinaryExpression(BoundBinaryExpression node, IndentedTextWriter textWriter)
    {
        var precedence = SyntaxFacts.GetBinaryOperatorPrecedence(node.Operator.SyntaxKind);
        var @operator = SyntaxFacts.GetText(node.Operator.SyntaxKind) ?? "";

        textWriter.WriteNestedExpression(precedence, node.LeftOperand);
        textWriter.WriteSpace();
        textWriter.WritePunctuation(@operator);
        textWriter.WriteSpace();
        textWriter.WriteNestedExpression(precedence, node.RightOperand);
    }

    /// <summary>
    /// Writes an array expression including its elements.
    /// </summary>
    /// <param name="node">The array expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteArrayExpression(BoundArrayExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenSquareBracketToken));
        WriteDelimited(textWriter, node.ElementExpressions, e => e.WriteTo(textWriter), separator: SyntaxKind.CommaToken);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseSquareBracketToken));
    }

    /// <summary>
    /// Writes a call expression with its argument list.
    /// </summary>
    /// <param name="node">The call expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteCallExpression(BoundCallExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteIdentifier(node.Function.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        WriteDelimited(textWriter, node.ArgumentExpressions, a => a.WriteTo(textWriter), separator: SyntaxKind.CommaToken);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }

    /// <summary>
    /// Writes a new object creation expression including constructor arguments.
    /// </summary>
    /// <param name="node">The new object expression node.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteNewObjectExpression(BoundNewObjectExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteKeyword(SyntaxFacts.GetText(SyntaxKind.NewKeyword));
        textWriter.WriteSpace();
        textWriter.WriteIdentifier(node.Class.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        WriteDelimited(textWriter, node.ArgumentExpressions, a => a.WriteTo(textWriter), separator: SyntaxKind.CommaToken);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }

    /// <summary>
    /// Writes an access expression (member accesses) as a dotted sequence.
    /// </summary>
    /// <param name="node">The access expression node to write.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteAccessExpression(BoundAccessExpression node, IndentedTextWriter textWriter)
    {
        foreach (var expression in node.AccessExpressions)
        {
            expression.WriteTo(textWriter);
            textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.PeriodToken));
        }
        node.MemberExpression.WriteTo(textWriter);
    }

    /// <summary>
    /// Writes a conversion expression showing the target type and the inner expression.
    /// </summary>
    /// <param name="node">The conversion expression node to write.</param>
    /// <param name="textWriter">The writer used to emit text.</param>
    private static void WriteConversionExpression(BoundConversionExpression node, IndentedTextWriter textWriter)
    {
        textWriter.WriteIdentifier(node.Type.Name);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        node.Expression.WriteTo(textWriter);
        textWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
    }
}