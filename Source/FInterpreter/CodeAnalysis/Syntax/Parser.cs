using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

internal sealed class Parser
{
    private readonly SourceText _text;
    private readonly SyntaxToken[] _tokens;
    private int _position;

    /// <summary>
    /// Initializes a new instance of the <see cref="Parser"/> class with the specified source text.
    /// </summary>
    /// <param name="text">The source text to parse.</param>
    public Parser(SourceText text)
    {
        _text = text;

        var tokens = new List<SyntaxToken>();
        var lexer = new Lexer(text);

        SyntaxToken token;
        do
        {
            token = lexer.Lex();

            if (token.Kind is not SyntaxKind.WhitespaceToken and not SyntaxKind.BadToken)
            {
                tokens.Add(token);
            }
        } while (token.Kind != SyntaxKind.EndOfFileToken);

        _tokens = [.. tokens];
        Diagnostics.AddRange(lexer.Diagnostics);
    }

    private SyntaxToken Current => Peek(0);

    /// <summary>
    /// Gets the diagnostic bag containing parsing errors and warnings.
    /// </summary>
    public DiagnosticBag Diagnostics { get; } = new();

    private SyntaxToken Peek(int offset)
    {
        var index = _position + offset;
        return index >= _tokens.Length ? _tokens[^1] : _tokens[index];
    }

    private SyntaxToken NextToken()
    {
        var current = Current;
        _position++;
        return current;
    }

    private SyntaxToken MatchToken(SyntaxKind kind)
    {
        if (Current.Kind == kind)
        {
            return NextToken();
        }

        Diagnostics.ReportUnexpectedToken(Current.Location, Current.Kind.ToString(), kind.ToString());
        return new SyntaxToken(_text, kind, Current.Position, "", value: null, isMissing: true);
    }

    private SyntaxToken? MatchPossibleToken(SyntaxKind kind)
    {
        return Current.Kind == kind ? NextToken() : null;
    }

    /// <summary>
    /// Parses the source text and returns the root syntax component.
    /// </summary>
    /// <returns>The root syntax component representing the parsed source.</returns>
    public SyntaxRootComponent Parse()
    {
        var components = ParseRoot();
        _ = MatchToken(SyntaxKind.EndOfFileToken);

        return new SyntaxRootComponent(_text, components);
    }

    private ImmutableArray<SyntaxComponent> ParseRoot()
    {
        var components = ImmutableArray.CreateBuilder<SyntaxComponent>();

        components.AddRange(ParseImportComponents());
        if (Current.Kind == SyntaxKind.EndOfFileToken)
        {
            return components.ToImmutableArray();
        }

        do
        {
            var startToken = Current;

            var exportToken = MatchPossibleToken(SyntaxKind.ExportKeyword);

            SyntaxComponent component =
                Current.Kind == SyntaxKind.FunctionKeyword
                ? ParseFunctionComponent(exportToken)
                : Current.Kind == SyntaxKind.ClassKeyword
                ? ParseClassComponent(exportToken)
                : exportToken == null ? ParseStatementComponent() : ParsePropertyComponent(exportToken);

            components.Add(component);

            if (Current == startToken)
            {
                NextToken();
            }
        } while (Current.Kind != SyntaxKind.EndOfFileToken);

        return components.ToImmutableArray();
    }

    private ImmutableArray<SyntaxImportComponent> ParseImportComponents()
    {
        var importComponents = ImmutableArray.CreateBuilder<SyntaxImportComponent>();
        while (Current.Kind == SyntaxKind.ImportKeyword)
        {
            var startToken = Current;

            var importKeyword = MatchToken(SyntaxKind.ImportKeyword);
            var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
            var fromKeyword = MatchToken(SyntaxKind.FromKeyword);
            var location = MatchToken(SyntaxKind.StringToken);
            var asKeyword = MatchPossibleToken(SyntaxKind.AsKeyword);
            var proxyToken = asKeyword != null ? MatchToken(SyntaxKind.IdentifierToken) : null;
            var endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);

            var importComponent = new SyntaxImportComponent(_text, importKeyword, identifierToken, fromKeyword, location,
                asKeyword, proxyToken, endOfLineToken);

            importComponents.Add(importComponent);

            if (Current == startToken)
            {
                NextToken();
            }
        }

        return importComponents.ToImmutableArray();
    }

    private SyntaxPropertyComponent ParsePropertyComponent(SyntaxToken exportToken)
    {
        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
        var colonToken = MatchPossibleToken(SyntaxKind.ColonToken);
        var typeSet = colonToken != null ? ParseType() : null;
        var equalsOperator = MatchToken(SyntaxKind.EqualsToken);
        var sourceExpression = ParseExpression();
        var endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);

        return new SyntaxPropertyComponent(_text, exportToken, identifierToken, colonToken, typeSet,
            equalsOperator, sourceExpression, endOfLineToken);
    }

    private SyntaxFunctionComponent ParseFunctionComponent(SyntaxToken? exportToken)
    {
        var functionKeyword = MatchToken(SyntaxKind.FunctionKeyword);
        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);

        var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
        var parameterSets = ParseParameters();
        var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

        var colonToken = MatchPossibleToken(SyntaxKind.ColonToken);
        var typeSet = colonToken != null ? ParseType() : null;

        var bodyStatement = ParseStatement();

        return new SyntaxFunctionComponent(_text, exportToken, functionKeyword, identifierToken, openParenthesisToken,
            parameterSets, closeParenthesisToken, colonToken, typeSet, bodyStatement);
    }

    private SyntaxClassComponent ParseClassComponent(SyntaxToken? exportToken)
    {
        var classKeyword = MatchToken(SyntaxKind.ClassKeyword);
        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);

        var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
        var parameterSets = ParseParameters();
        var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

        var openBraceToken = MatchPossibleToken(SyntaxKind.OpenBraceToken);

        bool errorReported = false;
        if (openBraceToken == null)
        {
            Diagnostics.ReportInvalidClassBody(identifierToken.Location);
            openBraceToken = new SyntaxToken(_text, SyntaxKind.OpenBraceToken, Current.Position, "",
                value: null, isMissing: true);

            errorReported = true;
        }

        var components = Current.Kind != SyntaxKind.CloseBraceToken ? ParseClassRoot() : [];
        var root = new SyntaxRootComponent(_text, components);

        var closeBraceToken = MatchPossibleToken(SyntaxKind.CloseBraceToken);
        if (closeBraceToken == null)
        {
            if (!errorReported)
            {
                Diagnostics.ReportInvalidClassBody(identifierToken.Location);
            }

            closeBraceToken = new SyntaxToken(_text, SyntaxKind.CloseBraceToken, Current.Position, "",
                value: null, isMissing: true);
        }

        return new SyntaxClassComponent(_text, exportToken, classKeyword, identifierToken, openParenthesisToken,
            parameterSets, closeParenthesisToken, openBraceToken, root, closeBraceToken);

        ImmutableArray<SyntaxComponent> ParseClassRoot()
        {
            var components = ImmutableArray.CreateBuilder<SyntaxComponent>();

            do
            {
                var startToken = Current;

                var exportToken = MatchPossibleToken(SyntaxKind.ExportKeyword);

                SyntaxComponent component =
                    Current.Kind == SyntaxKind.FunctionKeyword
                    ? ParseFunctionComponent(exportToken)
                    : exportToken == null ? ParseStatementComponent() : ParsePropertyComponent(exportToken);

                components.Add(component);

                if (Current == startToken)
                {
                    NextToken();
                }
            } while (Current.Kind is not SyntaxKind.CloseBraceToken and not SyntaxKind.EndOfFileToken);

            return components.ToImmutableArray();
        }
    }

    private SyntaxStatementComponent ParseStatementComponent()
    {
        var statement = ParseStatement();
        return new SyntaxStatementComponent(_text, statement);
    }

    private SyntaxStatement ParseStatement()
    {
        return Current.Kind switch
        {
            SyntaxKind.OpenBraceToken => ParseBlockStatement(),
            SyntaxKind.LetKeyword or SyntaxKind.ConstKeyword => ParseVariableStatement(),
            SyntaxKind.IfKeyword => ParseIfStatement(),
            SyntaxKind.WhileKeyword => ParseWhileStatement(),
            SyntaxKind.ForKeyword => ParseForStatement(),
            SyntaxKind.ContinueKeyword => ParseContinueStatement(),
            SyntaxKind.BreakKeyword => ParseBreakStatement(),
            SyntaxKind.ReturnKeyword => ParseReturnKeyword(),
            _ => ParseExpressionStatement(),
        };
    }

    private SyntaxBlockStatement ParseBlockStatement()
    {
        var openBraceToken = MatchToken(SyntaxKind.OpenBraceToken);

        var statements = ImmutableArray.CreateBuilder<SyntaxStatement>();
        while (Current.Kind is not SyntaxKind.CloseBraceToken and not SyntaxKind.EndOfFileToken)
        {
            var startToken = Current;

            var statement = ParseStatement();
            statements.Add(statement);

            if (Current == startToken)
            {
                NextToken();
            }
        }

        var closeBraceToken = MatchToken(SyntaxKind.CloseBraceToken);

        return new SyntaxBlockStatement(_text, openBraceToken, statements.ToImmutableArray(), closeBraceToken);
    }

    private SyntaxVariableStatement ParseVariableStatement()
    {
        var expectedKeywordKind = Current.Kind == SyntaxKind.LetKeyword
            ? SyntaxKind.LetKeyword
            : SyntaxKind.ConstKeyword;
        var keyword = MatchToken(expectedKeywordKind);

        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);

        var colonToken = MatchPossibleToken(SyntaxKind.ColonToken);
        var typeSet = colonToken != null ? ParseType() : null;

        var equalsToken = MatchToken(SyntaxKind.EqualsToken);
        var sourceExpression = ParseExpression();
        var endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);

        return new SyntaxVariableStatement(_text, keyword, identifierToken, colonToken, typeSet, equalsToken,
            sourceExpression, endOfLineToken);
    }

    private SyntaxIfStatement ParseIfStatement()
    {
        var conditionStatements = ImmutableArray.CreateBuilder<SyntaxConditionSet>();
        var bodyStatements = ImmutableArray.CreateBuilder<SyntaxStatement>();

        var ifKeyword = MatchToken(SyntaxKind.IfKeyword);

        var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
        var conditionExpression = ParseExpression();
        var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

        var conditionSet = new SyntaxConditionSet(_text, ifKeyword, openParenthesisToken, conditionExpression,
            closeParenthesisToken);
        var bodyStatement = ParseStatement();

        conditionStatements.Add(conditionSet);
        bodyStatements.Add(bodyStatement);

        var elseIfText = SyntaxFacts.GetText(SyntaxKind.ElseIfCompound) ?? "";
        while (true)
        {
            if (Current.Kind == SyntaxKind.ElseKeyword)
            {
                var elseKeyword = MatchToken(SyntaxKind.ElseKeyword);

                if (Current.Kind == SyntaxKind.IfKeyword)
                {
                    _ = MatchToken(SyntaxKind.IfKeyword);
                    openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
                    conditionExpression = ParseExpression();
                    closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

                    var elseIfKeyword = new SyntaxToken(_text, SyntaxKind.ElseIfCompound, elseKeyword.Span.Start,
                        elseIfText, elseIfText);

                    conditionSet = new SyntaxConditionSet(_text, elseIfKeyword, openParenthesisToken,
                        conditionExpression, closeParenthesisToken);
                    bodyStatement = ParseStatement();

                    conditionStatements.Add(conditionSet);
                    bodyStatements.Add(bodyStatement);
                }
                else
                {
                    conditionSet = new SyntaxConditionSet(_text, elseKeyword, null, null, null);
                    bodyStatement = ParseStatement();

                    conditionStatements.Add(conditionSet);
                    bodyStatements.Add(bodyStatement);
                }
            }
            else
            {
                break;
            }
        }

        return new SyntaxIfStatement(_text, conditionStatements.ToImmutableArray(), bodyStatements.ToImmutableArray());
    }

    private SyntaxWhileStatement ParseWhileStatement()
    {
        var whileKeyword = MatchToken(SyntaxKind.WhileKeyword);

        var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
        var conditionExpression = ParseExpression();
        var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

        var bodyStatement = ParseStatement();

        return new SyntaxWhileStatement(_text, whileKeyword, openParenthesisToken, conditionExpression,
            closeParenthesisToken, bodyStatement);
    }

    private SyntaxForStatement ParseForStatement()
    {
        var forKeyword = MatchToken(SyntaxKind.ForKeyword);

        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
        var equalsToken = MatchToken(SyntaxKind.EqualsToken);
        var startExpression = ParseExpression();
        var toKeyword = MatchToken(SyntaxKind.ToKeyword);
        var endExpression = ParseExpression();

        var bodyStatement = ParseStatement();

        return new SyntaxForStatement(_text, forKeyword, identifierToken, equalsToken, startExpression, toKeyword,
            endExpression, bodyStatement);
    }

    private SyntaxContinueStatement ParseContinueStatement()
    {
        var continueKeyword = MatchToken(SyntaxKind.ContinueKeyword);
        var endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);
        return new SyntaxContinueStatement(_text, continueKeyword, endOfLineToken);
    }

    private SyntaxBreakStatement ParseBreakStatement()
    {
        var breakKeyword = MatchToken(SyntaxKind.BreakKeyword);
        var endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);
        return new SyntaxBreakStatement(_text, breakKeyword, endOfLineToken);
    }

    private SyntaxReturnStatement ParseReturnKeyword()
    {
        var returnKeyword = MatchToken(SyntaxKind.ReturnKeyword);
        var endOfLineToken = MatchPossibleToken(SyntaxKind.EndOfLineToken);

        SyntaxExpression? expression = null;
        if (endOfLineToken == null)
        {
            expression = ParseExpression();
            endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);
        }

        return new SyntaxReturnStatement(_text, returnKeyword, expression, endOfLineToken);
    }

    private SyntaxExpressionStatement ParseExpressionStatement()
    {
        var expression = ParseExpression();
        var endOfLineToken = MatchToken(SyntaxKind.EndOfLineToken);

        return new SyntaxExpressionStatement(_text, expression, endOfLineToken);
    }

    private SyntaxExpression ParseExpression()
    {
        return ParseAssignmentExpression();
    }

    private SyntaxExpression ParseAssignmentExpression()
    {
        var leftExpression = ParseComputationExpression();

        if (Current.Kind == SyntaxKind.EqualsToken)
        {
            var equalsToken = MatchToken(SyntaxKind.EqualsToken);
            var rightExpression = ParseAssignmentExpression();

            if (leftExpression is SyntaxAccessExpression syntaxAccessExpression)
            {
                var assignmentExpression = new SyntaxAssignmentExpression(_text, syntaxAccessExpression.MemberExpression, equalsToken, rightExpression);

                syntaxAccessExpression.MemberExpression = assignmentExpression;
                leftExpression = syntaxAccessExpression;
            }
            else
            {
                leftExpression = new SyntaxAssignmentExpression(_text, leftExpression, equalsToken, rightExpression);
            }
        }

        return leftExpression;
    }

    private SyntaxExpression ParseComputationExpression(int parentPrecedence = 0)
    {
        SyntaxExpression leftExpression;
        var unaryOperatorPrecedence = Current.Kind.GetUnaryOperatorPrecedence();

        if (unaryOperatorPrecedence != 0 && unaryOperatorPrecedence >= parentPrecedence)
        {
            var operatorToken = NextToken();
            var operand = ParseComputationExpression(unaryOperatorPrecedence);
            leftExpression = new SyntaxUnaryExpression(_text, operatorToken, operand);
        }
        else
        {
            leftExpression = ParseObjectExpression();
        }

        while (true)
        {
            var binaryOperatorPrecedence = Current.Kind.GetBinaryOperatorPrecedence();
            if (binaryOperatorPrecedence == 0 || binaryOperatorPrecedence <= parentPrecedence)
            {
                break;
            }

            var operatorToken = NextToken();
            var rightExpression = ParseComputationExpression(binaryOperatorPrecedence);
            leftExpression = new SyntaxBinaryExpression(_text, leftExpression, operatorToken, rightExpression);
        }

        return leftExpression;
    }

    private SyntaxExpression ParseObjectExpression()
    {
        return Current.Kind switch
        {
            SyntaxKind.OpenSquareBracketToken => ParseArrayExpression(),
            SyntaxKind.NewKeyword => ParseNewObject(),
            SyntaxKind.OpenParenthesisToken => ParseParenthesisExpression(),
            _ => ParseAccessExpression(),
        };
    }

    private SyntaxArrayExpression ParseArrayExpression()
    {
        var openSquareBracketToken = MatchToken(SyntaxKind.OpenSquareBracketToken);
        var arraySets = ParseArraySets();
        var closeSquareBracketToken = MatchToken(SyntaxKind.CloseSquareBracketToken);

        return new SyntaxArrayExpression(_text, openSquareBracketToken, arraySets, closeSquareBracketToken);
    }

    private SyntaxNewObjectExpression ParseNewObject()
    {
        var newKeyword = MatchToken(SyntaxKind.NewKeyword);
        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
        var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
        var argumentSets = ParseArguments();
        var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

        return new SyntaxNewObjectExpression(_text, newKeyword, identifierToken, openParenthesisToken, argumentSets,
            closeParenthesisToken);
    }

    private SyntaxParenthesisExpression ParseParenthesisExpression()
    {
        var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
        var enclosedExpression = ParseExpression();
        var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);

        return new SyntaxParenthesisExpression(
            _text, openParenthesisToken, enclosedExpression, closeParenthesisToken);
    }

    private SyntaxExpression ParseAccessExpression()
    {
        var dotSets = ImmutableArray.CreateBuilder<SyntaxDotSet>();

        SyntaxExpression expression;
        while (true)
        {
            expression = ParseCallExpression();
            if (Current.Kind == SyntaxKind.PeriodToken)
            {
                var periodToken = MatchToken(SyntaxKind.PeriodToken);
                dotSets.Add(new(_text, expression, periodToken));
            }
            else
            {
                break;
            }
        }

        var accessExpression = new SyntaxAccessExpression(_text, dotSets.ToImmutableArray(), expression);
        return dotSets.Any() ? accessExpression : expression;
    }

    private SyntaxExpression ParseCallExpression()
    {
        if (Peek(1).Kind == SyntaxKind.OpenParenthesisToken)
        {
            var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
            var openParenthesisToken = MatchToken(SyntaxKind.OpenParenthesisToken);
            var argumentSets = ParseArguments();
            var closeParenthesisToken = MatchToken(SyntaxKind.CloseParenthesisToken);
            var indexSets = ParseIndexSets();

            return new SyntaxCallExpression(_text, identifierToken, openParenthesisToken, argumentSets,
                closeParenthesisToken, indexSets);
        }
        else
        {
            return ParseLiteralExpression();
        }
    }

    private SyntaxExpression ParseLiteralExpression()
    {
        return Current.Kind switch
        {
            SyntaxKind.FalseKeyword or SyntaxKind.TrueKeyword => ParseBooleanLiteral(),
            SyntaxKind.IntegerToken or SyntaxKind.DoubleToken => ParseNumberLiteral(),
            SyntaxKind.StringToken => ParseStringLiteral(),
            _ => ParseVariableExpression()
        };
    }

    private SyntaxLiteralExpression ParseBooleanLiteral()
    {
        var value = Current.Kind == SyntaxKind.TrueKeyword;
        var keyword = value ? MatchToken(SyntaxKind.TrueKeyword) : MatchToken(SyntaxKind.FalseKeyword);

        return new SyntaxLiteralExpression(_text, keyword, value);
    }

    private SyntaxLiteralExpression ParseNumberLiteral()
    {
        SyntaxKind kind = Current.Kind == SyntaxKind.IntegerToken ? SyntaxKind.IntegerToken : SyntaxKind.DoubleToken;
        var numberToken = MatchToken(kind);
        return new SyntaxLiteralExpression(_text, numberToken, numberToken.Value ?? 0);
    }

    private SyntaxLiteralExpression ParseStringLiteral()
    {
        var stringToken = MatchToken(SyntaxKind.StringToken);
        return new SyntaxLiteralExpression(_text, stringToken, stringToken.Value ?? "");
    }

    private SyntaxVariableExpression ParseVariableExpression()
    {
        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
        var indexSets = ParseIndexSets();

        return new SyntaxVariableExpression(_text, identifierToken, indexSets);
    }

    private SyntaxTypeSet ParseType()
    {
        var identifierToken = MatchToken(SyntaxKind.IdentifierToken);

        var openSquareBracketTokens = ImmutableArray.CreateBuilder<SyntaxToken>();
        var closeSquareBracketTokens = ImmutableArray.CreateBuilder<SyntaxToken>();

        while (true)
        {
            var openSquareBracketToken = MatchPossibleToken(SyntaxKind.OpenSquareBracketToken);
            if (openSquareBracketToken == null)
            {
                break;
            }

            openSquareBracketTokens.Add(openSquareBracketToken);
            var closeSquareBracketToken = MatchToken(SyntaxKind.CloseSquareBracketToken);
            closeSquareBracketTokens.Add(closeSquareBracketToken);
        }

        return new SyntaxTypeSet(_text, identifierToken, openSquareBracketTokens.ToImmutableArray(),
            closeSquareBracketTokens.ToImmutableArray());
    }

    private ImmutableArray<SyntaxArraySet> ParseArraySets()
    {
        var arraySets = ImmutableArray.CreateBuilder<SyntaxArraySet>();
        while (Current.Kind is not SyntaxKind.CloseSquareBracketToken and not SyntaxKind.EndOfLineToken)
        {
            var startToken = Current;

            var elementExpression = ParseExpression();

            SyntaxToken? comma = null;
            if (Current.Kind != SyntaxKind.CloseSquareBracketToken)
            {
                comma = MatchToken(SyntaxKind.CommaToken);
            }

            arraySets.Add(new SyntaxArraySet(_text, elementExpression, comma));

            if (Current == startToken)
            {
                NextToken();
            }
        }

        return arraySets.ToImmutableArray();
    }

    private ImmutableArray<SyntaxIndexSet> ParseIndexSets()
    {
        var indexSets = ImmutableArray.CreateBuilder<SyntaxIndexSet>();
        if (Current.Kind == SyntaxKind.OpenSquareBracketToken)
        {
            while (true)
            {
                var openSquareBracketToken = MatchPossibleToken(SyntaxKind.OpenSquareBracketToken);
                if (openSquareBracketToken == null)
                {
                    break;
                }

                var indexExpression = ParseExpression();
                var closeSquareBracketToken = MatchToken(SyntaxKind.CloseSquareBracketToken);

                indexSets.Add(new(_text, openSquareBracketToken, indexExpression, closeSquareBracketToken));
            }
        }

        return indexSets.ToImmutableArray();
    }

    private ImmutableArray<SyntaxParameterSet> ParseParameters()
    {
        var parameterSets = ImmutableArray.CreateBuilder<SyntaxParameterSet>();
        while (Current.Kind is not SyntaxKind.CloseParenthesisToken and not SyntaxKind.EndOfLineToken)
        {
            var startToken = Current;

            var identifierToken = MatchToken(SyntaxKind.IdentifierToken);
            var colonToken = MatchPossibleToken(SyntaxKind.ColonToken);
            var typeSet = colonToken != null ? ParseType() : null;

            SyntaxToken? comma = null;
            if (Current.Kind != SyntaxKind.CloseParenthesisToken)
            {
                comma = MatchToken(SyntaxKind.CommaToken);
            }

            parameterSets.Add(new SyntaxParameterSet(_text, identifierToken, colonToken, typeSet, comma));

            if (Current == startToken)
            {
                NextToken();
            }
        }

        return parameterSets.ToImmutableArray();
    }

    private ImmutableArray<SyntaxArgumentSet> ParseArguments()
    {
        var argumentSets = ImmutableArray.CreateBuilder<SyntaxArgumentSet>();
        while (Current.Kind is not SyntaxKind.CloseParenthesisToken and not SyntaxKind.EndOfLineToken)
        {
            var startToken = Current;

            var argumentExpression = ParseComputationExpression();

            SyntaxToken? comma = null;
            if (Current.Kind != SyntaxKind.CloseParenthesisToken)
            {
                comma = MatchToken(SyntaxKind.CommaToken);
            }

            argumentSets.Add(new SyntaxArgumentSet(_text, argumentExpression, comma));

            if (Current == startToken)
            {
                NextToken();
            }
        }

        return argumentSets.ToImmutableArray();
    }
}