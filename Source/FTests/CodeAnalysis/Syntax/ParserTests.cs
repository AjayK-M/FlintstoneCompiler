using FInterpreter.CodeAnalysis.Syntax;
using Xunit;

namespace FTests.CodeAnalysis.Syntax;

public class ParserTests
{
    [Theory]
    [MemberData(nameof(GetUnaryOperatorPairsData))]
    internal void Parser_UnaryExpression_Precedences(SyntaxKind unaryOperator, SyntaxKind binaryOperator)
    {
        var unaryPrecedence = SyntaxFacts.GetUnaryOperatorPrecedence(unaryOperator);
        var binaryPrecedence = SyntaxFacts.GetBinaryOperatorPrecedence(binaryOperator);

        var unaryText = SyntaxFacts.GetText(unaryOperator);
        var binaryText = SyntaxFacts.GetText(binaryOperator);

        var text = $"{unaryText}a {binaryText} b;";
        var rootComponent = SyntaxTree.Parse(text).Root;

        if (unaryPrecedence >= binaryPrecedence)
        {
            using var e = new AssertingEnumerator(rootComponent);
            e.AssertNode(SyntaxKind.RootComponent);
            e.AssertNode(SyntaxKind.StatementComponent);
            e.AssertNode(SyntaxKind.ExpressionStatement);
            e.AssertNode(SyntaxKind.BinaryExpression);
            e.AssertNode(SyntaxKind.UnaryExpression);
            e.AssertToken(unaryOperator, unaryText);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "a");
            e.AssertToken(binaryOperator, binaryText);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "b");
            e.AssertToken(SyntaxKind.EndOfLineToken, string.Empty);
        }
        else
        {
            using var e = new AssertingEnumerator(rootComponent);
            e.AssertNode(SyntaxKind.RootComponent);
            e.AssertNode(SyntaxKind.StatementComponent);
            e.AssertNode(SyntaxKind.ExpressionStatement);
            e.AssertNode(SyntaxKind.UnaryExpression);
            e.AssertToken(unaryOperator, unaryText);
            e.AssertNode(SyntaxKind.BinaryExpression);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "a");
            e.AssertToken(binaryOperator, binaryText);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "b");
            e.AssertToken(SyntaxKind.EndOfLineToken, string.Empty);
        }
    }

    [Theory]
    [MemberData(nameof(GetBinaryOperatorPairsData))]
    internal void Parser_BinaryExpression_Precedences(SyntaxKind operator1, SyntaxKind operator2)
    {
        var precedence1 = SyntaxFacts.GetBinaryOperatorPrecedence(operator1);
        var precedence2 = SyntaxFacts.GetBinaryOperatorPrecedence(operator2);

        var text1 = SyntaxFacts.GetText(operator1);
        var text2 = SyntaxFacts.GetText(operator2);

        var text = $"a {text1} b {text2} c;";
        var root = SyntaxTree.Parse(text).Root;

        if (precedence1 >= precedence2)
        {
            using var e = new AssertingEnumerator(root);
            e.AssertNode(SyntaxKind.RootComponent);
            e.AssertNode(SyntaxKind.StatementComponent);
            e.AssertNode(SyntaxKind.ExpressionStatement);
            e.AssertNode(SyntaxKind.BinaryExpression);
            e.AssertNode(SyntaxKind.BinaryExpression);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "a");
            e.AssertToken(operator1, text1);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "b");
            e.AssertToken(operator2, text2);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "c");
            e.AssertToken(SyntaxKind.EndOfLineToken, string.Empty);
        }
        else
        {
            using var e = new AssertingEnumerator(root);
            e.AssertNode(SyntaxKind.RootComponent);
            e.AssertNode(SyntaxKind.StatementComponent);
            e.AssertNode(SyntaxKind.ExpressionStatement);
            e.AssertNode(SyntaxKind.BinaryExpression);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "a");
            e.AssertToken(operator1, text1);
            e.AssertNode(SyntaxKind.BinaryExpression);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "b");
            e.AssertToken(operator2, text2);
            e.AssertNode(SyntaxKind.VariableExpression);
            e.AssertToken(SyntaxKind.IdentifierToken, "c");
            e.AssertToken(SyntaxKind.EndOfLineToken, string.Empty);
        }
    }

    public static IEnumerable<object[]> GetUnaryOperatorPairsData()
    {
        foreach (var operator1 in SyntaxFacts.GetUnaryOperatorKinds())
        {
            foreach (var operator2 in SyntaxFacts.GetBinaryOperatorKinds())
            {
                yield return new object[] { operator1, operator2 };
            }
        }
    }

    public static IEnumerable<object[]> GetBinaryOperatorPairsData()
    {
        foreach (var operator1 in SyntaxFacts.GetBinaryOperatorKinds())
        {
            foreach (var operator2 in SyntaxFacts.GetBinaryOperatorKinds())
            {
                yield return new object[] { operator1, operator2 };
            }
        }
    }
}