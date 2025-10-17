using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Lowering;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Responsible for binding syntax nodes to their semantic representations, performing type checking,
/// and reporting diagnostics.
/// </summary>
internal sealed class Binder(BoundScope boundScope, BinderData data)
{
    /// <summary>
    /// Used for generating unique label indices.
    /// </summary>
    private static int _labelIndex = 0;

    /// <summary>
    /// Stack for managing loop labels (continue/break) during binding.
    /// </summary>
    private readonly static Stack<(BoundLabel Continue, BoundLabel Break)> _loopLabels = new();

    private readonly BoundScope _boundScope = boundScope;
    private readonly BinderData _data = data;

    /// <summary>
    /// Gets the diagnostics collected during binding.
    /// </summary>
    public DiagnosticBag Diagnostics { get; } = new();

    /// <summary>
    /// Returns a unique string for label generation.
    /// </summary>
    public static string GetLabelString() => _labelIndex++.ToString();

    /// <summary>
    /// Binds a syntax root component to a <see cref="BoundRootComponent"/>.
    /// </summary>
    /// <param name="syntaxRoot">The syntax root component.</param>
    /// <returns>The bound root component.</returns>
    public BoundRootComponent Bind(SyntaxRootComponent syntaxRoot)
    {
        var statementComponents = ImmutableArray.CreateBuilder<BoundStatementComponent>();
        var components = ImmutableArray.CreateBuilder<BoundComponent>();

        foreach (var syntaxComponent in syntaxRoot.Components)
        {
            BoundComponent? component = syntaxComponent switch
            {
                SyntaxImportComponent syntaxImportComponent => BindImportComponent(syntaxImportComponent),
                SyntaxPropertyComponent syntaxPropertyComponent => BindPropertyComponent(syntaxPropertyComponent),
                SyntaxFunctionComponent syntaxFunctionComponent => BindFunctionComponent(syntaxFunctionComponent),
                SyntaxClassComponent syntaxClassComponent => BindClassComponent(syntaxClassComponent),
                SyntaxStatementComponent syntaxStatementComponent => BindStatementComponent(syntaxStatementComponent),
                _ => throw new Exception($"Unexpected component kind: {syntaxComponent.Kind}.")
            };

            if (component is BoundStatementComponent statementComponent)
                statementComponents.Add(statementComponent);
            else if (component != null)
                components.Add(component);
        }

        var statements = statementComponents.Select(static x => x.Statement);
        var rootStatement = new BoundBlockStatement([.. statements]);
        var loweredStatement = Lowerer.Lower(rootStatement);
        components.Add(new BoundStatementComponent(loweredStatement));

        return new BoundRootComponent(components.ToImmutableArray());
    }

    /// <summary>
    /// Binds an import component.
    /// </summary>
    private BoundImportComponent? BindImportComponent(SyntaxImportComponent syntaxComponent)
    {
        var nameToken = syntaxComponent.NameToken ?? syntaxComponent.LinkedSymbolToken;
        if (nameToken.IsMissing)
            return null;

        var import = _boundScope.GetScopeSymbol<ImportSymbol>(nameToken.Text);

        return new BoundImportComponent(import);
    }

    /// <summary>
    /// Binds a property component.
    /// </summary>
    private BoundPropertyComponent? BindPropertyComponent(SyntaxPropertyComponent syntaxComponent)
    {
        if (syntaxComponent.IdentifierToken.IsMissing)
            return null;

        var name = syntaxComponent.IdentifierToken.Text;
        var property = _boundScope.GetScopeSymbol<PropertyVariableSymbol>(name);
        var sourceExpression = BindExpression(syntaxComponent.SourceExpression, isVoidValid: false);

        if (property.Type == BuiltInTypes.Any)
            property.Type = sourceExpression.Type;

        if (property.Type != sourceExpression.Type)
            sourceExpression = BindConversion(syntaxComponent.SourceExpression, sourceExpression, property.Type);

        return new BoundPropertyComponent(property, sourceExpression);
    }

    /// <summary>
    /// Binds a function component.
    /// </summary>
    private BoundFunctionComponent? BindFunctionComponent(SyntaxFunctionComponent syntaxComponent)
    {
        if (syntaxComponent.IdentifierToken.IsMissing)
            return null;

        var name = syntaxComponent.IdentifierToken.Text;
        var function = _boundScope.GetScopeSymbol<FunctionSymbol>(name);
        var boundScope = _boundScope.GetChildScope(name);

        var binder = new Binder(boundScope, new BinderData(_data.FileManager, _data.Path, function));
        for (int i = 0; i < function.Parameters.Length; i++)
        {
            ParameterVariableSymbol? parameter = function.Parameters[i];
            binder._boundScope.TryDeclareVariable(parameter);
        }
        var statement = binder.BindStatement(syntaxComponent.BodyStatement);
        Diagnostics.AddRange(binder.Diagnostics);

        if (statement is BoundBlockStatement blockStatement && function is not IBuiltInFunction)
        {
            blockStatement = Lowerer.Lower(blockStatement);
            if (function.Type != BuiltInTypes.Void && !ControlFlowGraph.AllPathsReturn(blockStatement))
            {
                var location = syntaxComponent.IdentifierToken.Location;
                Diagnostics.ReportAllPathsMustReturn(location);
                return null;
            }
        }
        else
        {
            Diagnostics.ReportInvalidFunctionBody(syntaxComponent.IdentifierToken.Location);
            return null;
        }

        return new BoundFunctionComponent(function, blockStatement);
    }

    /// <summary>
    /// Binds a class component.
    /// </summary>
    private BoundClassComponent? BindClassComponent(SyntaxClassComponent syntaxComponent)
    {
        if (syntaxComponent.IdentifierToken.IsMissing)
            return null;

        var name = syntaxComponent.IdentifierToken.Text;
        var @class = _boundScope.GetScopeSymbol<ClassSymbol>(name);
        var boundScope = _boundScope.GetChildScope(name);

        var binder = new Binder(boundScope, _data);
        for (int i = 0; i < @class.Parameters.Length; i++)
        {
            ParameterVariableSymbol? parameter = @class.Parameters[i];
            var globalVariable = binder._boundScope.GetScopeSymbol<GlobalVariableSymbol>(parameter.Name);
            binder._boundScope.TryDeclareVariable(globalVariable);
        }
        var root = binder.Bind(syntaxComponent.Root);
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundClassComponent(@class, root);
    }

    /// <summary>
    /// Binds a statement component.
    /// </summary>
    private BoundStatementComponent? BindStatementComponent(SyntaxStatementComponent syntaxComponent) =>
        new(BindStatement(syntaxComponent.Statement));

    /// <summary>
    /// Returns a bound error statement.
    /// </summary>
    private static BoundExpressionStatement BindErrorStatement() => new(new BoundErrorExpression());

    /// <summary>
    /// Binds a syntax statement to a bound statement.
    /// </summary>
    private BoundStatement BindStatement(SyntaxStatement syntaxStatement) => syntaxStatement.Kind switch
    {
        SyntaxKind.BlockStatement => BindBlockStatement((SyntaxBlockStatement)syntaxStatement),
        SyntaxKind.ExpressionStatement => BindExpressionStatement((SyntaxExpressionStatement)syntaxStatement),
        SyntaxKind.VariableStatement => BindVariableStatement((SyntaxVariableStatement)syntaxStatement),
        SyntaxKind.IfStatement => BindIfStatement((SyntaxIfStatement)syntaxStatement),
        SyntaxKind.WhileStatement => BindWhileStatement((SyntaxWhileStatement)syntaxStatement),
        SyntaxKind.ForStatement => BindForStatement((SyntaxForStatement)syntaxStatement),
        SyntaxKind.ContinueStatement => BindContinueStatement((SyntaxContinueStatement)syntaxStatement),
        SyntaxKind.BreakStatement => BindBreakStatement((SyntaxBreakStatement)syntaxStatement),
        SyntaxKind.ReturnStatement => BindReturnStatement((SyntaxReturnStatement)syntaxStatement),
        _ => throw new Exception($"Unexpected syntax statement kind: {syntaxStatement.Kind}."),
    };

    /// <summary>
    /// Binds a block statement.
    /// </summary>
    private BoundBlockStatement BindBlockStatement(SyntaxBlockStatement syntaxStatement)
    {
        var statements = ImmutableArray.CreateBuilder<BoundStatement>();

        var scopeKey = syntaxStatement.OpenBraceToken.Span.Start.ToString();
        var boundScope = _boundScope.GetChildScope(scopeKey);

        var binder = new Binder(boundScope, _data);
        foreach (var syntaxChildStatement in syntaxStatement.Statements)
        {
            var childStatement = binder.BindStatement(syntaxChildStatement);
            statements.Add(childStatement);
        }
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundBlockStatement(statements.ToImmutableArray());
    }

    /// <summary>
    /// Binds an expression statement.
    /// </summary>
    private BoundExpressionStatement BindExpressionStatement(SyntaxExpressionStatement syntaxStatement)
    {
        var expression = BindExpression(syntaxStatement.Expression);

        if (!(_data.FileManager.IsScript && _boundScope.Root == null))
        {
            var expressionToCheck = expression;
            if (expression is BoundAccessExpression accessExpression)
                expressionToCheck = accessExpression.MemberExpression;

            if (expressionToCheck is not BoundAssignmentExpression and not BoundCallExpression)
                Diagnostics.ReportInvalidExpression(syntaxStatement.Expression.Location);
        }

        return new BoundExpressionStatement(expression);
    }

    /// <summary>
    /// Binds a variable statement.
    /// </summary>
    private BoundVariableStatement BindVariableStatement(SyntaxVariableStatement syntaxStatement)
    {
        var name = syntaxStatement.IdentifierToken.Text;
        var variable = _boundScope.GetScopeSymbol<VariableSymbol>(name);
        var expression = BindExpression(syntaxStatement.SourceExpression, isVoidValid: false);

        if (variable.Type == BuiltInTypes.Any)
            variable.Type = expression.Type;

        if (expression.Type != variable.Type)
            expression = BindConversion(syntaxStatement.SourceExpression, expression, variable.Type);

        _boundScope.TryDeclareVariable(variable);

        return new BoundVariableStatement(variable, expression);
    }

    /// <summary>
    /// Binds an if statement.
    /// </summary>
    private BoundIfStatement BindIfStatement(SyntaxIfStatement syntaxStatement)
    {
        var conditionExpressions = ImmutableArray.CreateBuilder<BoundExpression>();
        var bodyStatements = ImmutableArray.CreateBuilder<BoundStatement>();

        for (int i = 0; i < syntaxStatement.ConditionSets.Length; i++)
        {
            var syntaxConditionSet = syntaxStatement.ConditionSets[i];
            BoundExpression? conditionExpression;
            if (syntaxConditionSet.ConditionExpression != null)
                conditionExpression = BindExpression(syntaxConditionSet.ConditionExpression, BuiltInTypes.Bool);
            else
                conditionExpression = new BoundLiteralExpression(true);

            var syntaxBodyStatement = syntaxStatement.BodyStatements[i];
            var bodyStatement = BindStatement(syntaxBodyStatement);
            if (bodyStatement is not BoundBlockStatement)
            {
                var keywordToken = syntaxConditionSet.KeywordToken;
                Diagnostics.ReportInvalidStatementStart(keywordToken.Location, keywordToken.Text);
                continue;
            }

            conditionExpressions.Add(conditionExpression);
            bodyStatements.Add(bodyStatement);
        }

        return new BoundIfStatement(conditionExpressions.ToImmutableArray(), bodyStatements.ToImmutableArray());
    }

    /// <summary>
    /// Binds a while statement.
    /// </summary>
    private BoundWhileStatement BindWhileStatement(SyntaxWhileStatement syntaxStatement)
    {
        var continueLabel = new BoundLabel(GetLabelString());
        var breakLabel = new BoundLabel(GetLabelString());
        _loopLabels.Push((continueLabel, breakLabel));

        var conditionExpression = BindExpression(syntaxStatement.ConditionExpression, BuiltInTypes.Bool);

        var bodyStatement = BindStatement(syntaxStatement.BodyStatement);
        if (bodyStatement is not BoundBlockStatement)
        {
            var location = syntaxStatement.WhileKeyword.Location;
            var keywordText = SyntaxFacts.GetText(SyntaxKind.WhileKeyword) ?? "";
            Diagnostics.ReportInvalidStatementStart(location, keywordText);
        }

        _loopLabels.Pop();

        return new BoundWhileStatement(continueLabel, breakLabel, conditionExpression, bodyStatement);
    }

    /// <summary>
    /// Binds a for statement.
    /// </summary>
    private BoundForStatement BindForStatement(SyntaxForStatement syntaxStatement)
    {
        var continueLabel = new BoundLabel(GetLabelString());
        var breakLabel = new BoundLabel(GetLabelString());
        _loopLabels.Push((continueLabel, breakLabel));

        var startExpression = BindExpression(syntaxStatement.StartExpression, BuiltInTypes.Int);
        var endExpression = BindExpression(syntaxStatement.EndExpression, BuiltInTypes.Int);

        var scopeKey = syntaxStatement.ForKeyword.Span.Start.ToString();
        var boundScope = _boundScope.GetChildScope(scopeKey);

        var name = syntaxStatement.IdentifierToken.Text;
        var variable = boundScope.GetScopeSymbol<VariableSymbol>(name);
        boundScope.TryDeclareVariable(variable);

        var binder = new Binder(boundScope, _data);
        var statement = binder.BindStatement(syntaxStatement.BodyStatement);
        if (statement is not BoundBlockStatement)
        {
            TextLocation location = syntaxStatement.ForKeyword.Location;
            string keywordText = SyntaxFacts.GetText(SyntaxKind.ForKeyword) ?? "";
            Diagnostics.ReportInvalidStatementStart(location, keywordText);
        }
        Diagnostics.AddRange(binder.Diagnostics);

        _loopLabels.Pop();

        return new BoundForStatement(continueLabel, breakLabel, variable, startExpression, endExpression, statement);
    }

    /// <summary>
    /// Binds a continue statement.
    /// </summary>
    private BoundStatement BindContinueStatement(SyntaxContinueStatement syntaxStatement)
    {
        if (_loopLabels.Count == 0)
        {
            var location = syntaxStatement.ContinueKeyword.Location;
            var text = syntaxStatement.ContinueKeyword.Text;
            Diagnostics.ReportInvalidLoopKeyword(location, text);
            return BindErrorStatement();
        }

        var loopLabel = _loopLabels.Peek();
        return new BoundGotoStatement(loopLabel.Continue);
    }

    /// <summary>
    /// Binds a break statement.
    /// </summary>
    private BoundStatement BindBreakStatement(SyntaxBreakStatement syntaxStatement)
    {
        if (_loopLabels.Count == 0)
        {
            var location = syntaxStatement.BreakKeyword.Location;
            var text = syntaxStatement.BreakKeyword.Text;
            Diagnostics.ReportInvalidLoopKeyword(location, text);
            return BindErrorStatement();
        }

        var loopLabel = _loopLabels.Peek();
        return new BoundGotoStatement(loopLabel.Break);
    }

    /// <summary>
    /// Binds a return statement.
    /// </summary>
    private BoundStatement BindReturnStatement(SyntaxReturnStatement syntaxStatement)
    {
        var function = _data.Function;
        if (function == null)
        {
            var location = syntaxStatement.ReturnKeyword.Location;
            Diagnostics.ReportInvalidReturn(location);
            return BindErrorStatement();
        }

        if (function.Type == BuiltInTypes.Void && syntaxStatement.Expression != null)
        {
            var location = syntaxStatement.Expression.Location;
            Diagnostics.ReportInvalidReturnExpression(location, function.Name);
            return BindErrorStatement();
        }

        if (syntaxStatement.Expression == null)
        {
            var location = syntaxStatement.ReturnKeyword.Location;
            Diagnostics.ReportMissingReturnExpression(location, function.Name);
            return BindErrorStatement();
        }

        var expression = BindExpression(syntaxStatement.Expression);
        if (expression.Type != BuiltInTypes.Error && expression.Type != function.Type)
            expression = BindConversion(syntaxStatement.Expression, expression, function.Type);

        return new BoundReturnStatement(expression);
    }

    /// <summary>
    /// Binds a syntax expression to a bound expression.
    /// </summary>
    private BoundExpression BindExpression(SyntaxExpression syntaxExpression) => syntaxExpression.Kind switch
    {
        SyntaxKind.ParenthesisExpression => BindParenthesisExpression((SyntaxParenthesisExpression)syntaxExpression),
        SyntaxKind.LiteralExpression => BindLiteralExpression((SyntaxLiteralExpression)syntaxExpression),
        SyntaxKind.VariableExpression => BindVariableExpression((SyntaxVariableExpression)syntaxExpression),
        SyntaxKind.AssignmentExpression => BindAssignmentExpression((SyntaxAssignmentExpression)syntaxExpression),
        SyntaxKind.UnaryExpression => BindUnaryExpression((SyntaxUnaryExpression)syntaxExpression),
        SyntaxKind.BinaryExpression => BindBinaryExpression((SyntaxBinaryExpression)syntaxExpression),
        SyntaxKind.ArrayExpression => BindArrayExpression((SyntaxArrayExpression)syntaxExpression),
        SyntaxKind.CallExpression => BindCallExpression((SyntaxCallExpression)syntaxExpression),
        SyntaxKind.NewObjectExpression => BindNewObjectExpression((SyntaxNewObjectExpression)syntaxExpression),
        SyntaxKind.AccessExpression => BindAccessExpression((SyntaxAccessExpression)syntaxExpression),
        _ => throw new Exception($"Unexpected syntax expression kind: {syntaxExpression.Kind}."),
    };

    /// <summary>
    /// Binds a syntax expression to a specific type.
    /// </summary>
    private BoundExpression BindExpression(SyntaxExpression syntaxExpression, TypeSymbol type) =>
        BindConversion(syntaxExpression, null, type);

    /// <summary>
    /// Binds a syntax expression, optionally allowing void type.
    /// </summary>
    private BoundExpression BindExpression(SyntaxExpression syntaxExpression, bool isVoidValid)
    {
        var expression = BindExpression(syntaxExpression);
        if (!isVoidValid && expression.Type != BuiltInTypes.Error && expression.Type == BuiltInTypes.Void)
        {
            Diagnostics.ReportVoidExpressionType(syntaxExpression.Location);
            return new BoundErrorExpression();
        }

        return expression;
    }

    /// <summary>
    /// Binds a parenthesis expression.
    /// </summary>
    private BoundExpression BindParenthesisExpression(SyntaxParenthesisExpression syntaxExpression) =>
        BindExpression(syntaxExpression.EnclosedExpression);

    /// <summary>
    /// Binds a literal expression.
    /// </summary>
    private static BoundLiteralExpression BindLiteralExpression(SyntaxLiteralExpression syntaxExpression) =>
        new(syntaxExpression.Value);

    /// <summary>
    /// Binds a variable expression.
    /// </summary>
    private BoundExpression BindVariableExpression(SyntaxVariableExpression syntaxExpression)
    {
        if (syntaxExpression.IdentifierToken.IsMissing)
            return new BoundErrorExpression();

        var name = syntaxExpression.IdentifierToken.Text;
        var variable = _boundScope.GetDeclaredVariable(name);
        variable ??= _boundScope.GetAvailableSymbol<PropertyVariableSymbol>(name, out _);
        if (variable == null)
        {
            var location = syntaxExpression.IdentifierToken.Location;

            if (!_data.Class.HasValue)
            {
                Diagnostics.ReportNotAVariable(location);
            }
            else
            {
                var className = _data.Class?.Name ?? "";
                Diagnostics.ReportNotAClassMember(location, name, Constants.property, className);
            }

            return new BoundErrorExpression();
        }

        if ((_data.Class?.CheckAccess ?? false)
            && !(variable is PropertyVariableSymbol property && property.Exported))
        {
            var location = syntaxExpression.IdentifierToken.Location;
            Diagnostics.ReportNotAnExportedMember(location, name, Constants.property);
            return new BoundErrorExpression();
        }

        var indexExpressions = BindIndexSets(syntaxExpression.IndexSets, variable.Type);
        return !indexExpressions.HasValue
            ? new BoundErrorExpression() : new BoundVariableExpression(variable, indexExpressions.Value);
    }

    /// <summary>
    /// Binds an assignment expression.
    /// </summary>
    private BoundExpression BindAssignmentExpression(SyntaxAssignmentExpression syntaxExpression)
    {
        var expression = BindExpression(syntaxExpression.VariableExpression);
        if (expression is not BoundVariableExpression variableExpression)
        {
            if (expression is not BoundErrorExpression)
                Diagnostics.ReportNotAValidAssignee(syntaxExpression.VariableExpression.Location);
            return new BoundErrorExpression();
        }

        if (variableExpression.Variable.ReadOnly)
        {
            var location = syntaxExpression.EqualsToken.Location;
            var variableName = variableExpression.Variable.Name;
            Diagnostics.ReportCannotAssign(location, variableName);
            return new BoundErrorExpression();
        }

        var sourceExpression = BindExpression(syntaxExpression.SourceExpression, variableExpression.Type);
        return new BoundAssignmentExpression(variableExpression, sourceExpression);
    }

    /// <summary>
    /// Binds a unary expression.
    /// </summary>
    private BoundExpression BindUnaryExpression(SyntaxUnaryExpression syntaxExpression)
    {
        var operand = BindExpression(syntaxExpression.Operand);
        if (operand.Type == BuiltInTypes.Error)
            return new BoundErrorExpression();

        var unaryOperator = BoundUnaryOperator.Bind(syntaxExpression.OperatorToken.Kind, operand.Type);
        if (unaryOperator.OperatorKind == BoundUnaryOperatorKind.Error)
        {
            var location = syntaxExpression.OperatorToken.Location;
            var operatorText = syntaxExpression.OperatorToken.Text;
            Diagnostics.ReportUndefinedUnaryOperator(location, operatorText, operand.Type.Name);
            return new BoundErrorExpression();
        }

        return new BoundUnaryExpression(unaryOperator, operand);
    }

    /// <summary>
    /// Binds a binary expression.
    /// </summary>
    private BoundExpression BindBinaryExpression(SyntaxBinaryExpression syntaxExpression)
    {
        var leftOperand = BindExpression(syntaxExpression.LeftOperand);
        var rightOperand = BindExpression(syntaxExpression.RightOperand);
        if (leftOperand.Type == BuiltInTypes.Error || rightOperand.Type == BuiltInTypes.Error)
            return new BoundErrorExpression();

        var kind = syntaxExpression.OperatorToken.Kind;
        var binaryOperator = BoundBinaryOperator.Bind(kind, leftOperand.Type, rightOperand.Type);
        if (binaryOperator.OperatorKind == BoundBinaryOperatorKind.Error)
        {
            var location = syntaxExpression.OperatorToken.Location;
            var operatorText = syntaxExpression.OperatorToken.Text;
            Diagnostics.ReportUndefinedBinaryOperator(location, operatorText, leftOperand.Type.Name,
              rightOperand.Type.Name);
            return new BoundErrorExpression();
        }

        return new BoundBinaryExpression(leftOperand, binaryOperator, rightOperand);
    }

    /// <summary>
    /// Binds an array expression.
    /// </summary>
    private BoundArrayExpression BindArrayExpression(SyntaxArrayExpression syntaxExpression)
    {
        var arrayElements = ImmutableArray.CreateBuilder<BoundExpression>();

        var typeSet = new HashSet<TypeSymbol>();
        foreach (var syntaxArraySet in syntaxExpression.ArraySets)
        {
            var arrayElement = BindExpression(syntaxArraySet.ElementExpression);
            arrayElements.Add(arrayElement);
            typeSet.Add(arrayElement.Type);
        }

        TypeSymbol type = BuiltInTypes.Any.GetArrayType(dimension: 1);
        if (typeSet.Count > 0 && typeSet.All(static x => x is ArrayTypeSymbol))
        {
            var arrayTypes = typeSet.Cast<ArrayTypeSymbol>();

            var dimensions = arrayTypes.Select(static x => x.Dimension).Distinct();
            var dimension = dimensions.Min();
            var distinctTypes = arrayTypes.Select(static x => x.Type).Distinct();

            type = dimensions.Count() == 1 && distinctTypes.Count() == 1 ? distinctTypes.First() : BuiltInTypes.Any;
            type = type.GetArrayType(dimension + 1);
        }
        else if (typeSet.Count > 0 && typeSet.All(static x => x is not ArrayTypeSymbol))
        {
            type = typeSet.Count == 1 ? typeSet.First() : BuiltInTypes.Any;
            type = type.GetArrayType(dimension: 1);
        }

        return new BoundArrayExpression(type, arrayElements.ToImmutableArray());
    }

    /// <summary>
    /// Binds a call expression.
    /// </summary>
    private BoundExpression BindCallExpression(SyntaxCallExpression syntaxExpression)
    {
        var location = syntaxExpression.IdentifierToken.Location;
        var name = syntaxExpression.IdentifierToken.Text;

        if (BoundScope.BuiltInTypes.TryGetValue(name, out var type) && type is IConverter)
        {
            var argumentExpression = syntaxExpression.ArgumentSets.First().ArgumentExpression;
            return BindConversion(argumentExpression, null, type, allowExplicit: true);
        }

        FunctionSymbol? function;
        ImportSymbol? import = null;
        if (BoundScope.BuiltInFunctions.TryGetValue(name, out var builtInFunction))
        {
            function = builtInFunction;
        }
        else
        {
            function = _boundScope.GetAvailableSymbol<FunctionSymbol>(name, out import);
            if (function == null)
            {
                if (!_data.Class.HasValue)
                {
                    Diagnostics.ReportNotAFunction(location);
                }
                else
                {
                    var className = _data.Class?.Name ?? "";
                    Diagnostics.ReportNotAClassMember(location, name, Constants.function, className);
                }

                return new BoundErrorExpression();
            }

            if ((_data.Class?.CheckAccess ?? false) && !function.Exported)
            {
                Diagnostics.ReportNotAnExportedMember(location, name, Constants.function);
                return new BoundErrorExpression();
            }
        }

        var arguments = BindArguments(syntaxExpression.ArgumentSets, syntaxExpression.CloseParenthesisToken, function);
        if (!arguments.HasValue)
            return new BoundErrorExpression();

        var indexExpressions = BindIndexSets(syntaxExpression.IndexSets, function.Type);
        return !indexExpressions.HasValue
            ? new BoundErrorExpression()
            : new BoundCallExpression(function, import, arguments.Value, indexExpressions.Value);
    }

    /// <summary>
    /// Binds a new object expression.
    /// </summary>
    private BoundExpression BindNewObjectExpression(SyntaxNewObjectExpression syntaxExpression)
    {
        var location = syntaxExpression.IdentifierToken.Location;
        var name = syntaxExpression.IdentifierToken.Text;

        var @class = _boundScope.GetAvailableSymbol<ClassSymbol>(name, out var import);
        if (@class == null)
        {
            Diagnostics.ReportNotAClass(location);
            return new BoundErrorExpression();
        }

        var arguments = BindArguments(syntaxExpression.ArgumentSets, syntaxExpression.CloseParenthesisToken, @class);
        return arguments == null
            ? new BoundErrorExpression() : new BoundNewObjectExpression(@class, import, arguments.Value);
    }

    /// <summary>
    /// Binds an access expression (e.g., member access).
    /// </summary>
    private BoundExpression BindAccessExpression(SyntaxAccessExpression syntaxExpression)
    {
        var expressions = ImmutableArray.CreateBuilder<BoundExpression>();

        var binder = this;
        var baseBinder = this;
        var checkAccess = false;
        foreach (var dotSet in syntaxExpression.DotSets)
        {
            var expression = binder.BindExpression(dotSet.Expression);

            if (binder != this)
                Diagnostics.AddRange(binder.Diagnostics);

            if (expression.Type == BuiltInTypes.Error)
                return new BoundErrorExpression();

            string className;
            switch (expression)
            {
                case BoundVariableExpression variableExpression:
                    className = variableExpression.Variable.Type.Name;
                    break;
                case BoundCallExpression callExpression:
                    className = callExpression.Function.Type.Name;
                    break;
                default:
                    Diagnostics.ReportInvalidMemberExpression(dotSet.Expression.Location);
                    return new BoundErrorExpression();
            }

            var classScope = binder._boundScope.GetClassScope(className, out var toggleAccess, out var import);

            var path = import?.Path ?? binder._data.Path;
            checkAccess = checkAccess || toggleAccess;
            var classData = (baseBinder, className, checkAccess);
            var data = new BinderData(_data.FileManager, path, _data.Function, classData);

            binder = new Binder(classScope, data);

            expressions.Add(expression);
        }

        var memberExpression = binder.BindExpression(syntaxExpression.MemberExpression);
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundAccessExpression(expressions.ToImmutableArray(), memberExpression);
    }

    /// <summary>
    /// Binds a conversion from one type to another.
    /// </summary>
    private BoundExpression BindConversion(SyntaxExpression syntaxExpression, BoundExpression? expression,
      TypeSymbol toType, bool allowExplicit = false)
    {
        var location = syntaxExpression.Location;
        expression ??= BindExpression(syntaxExpression);

        var fromType = expression.Type;
        if (toType is ArrayTypeSymbol arrayType && fromType != arrayType)
        {
            if (syntaxExpression is SyntaxArrayExpression && expression is BoundArrayExpression)
            {
                BindArray(arrayType, syntaxExpression, expression);
                return expression;
            }

            Diagnostics.ReportCannotConvert(location, fromType.Name, toType.Name);
            return new BoundErrorExpression();
        }

        var conversionType = Conversion.Classify(expression.Type, toType);
        if (conversionType == ConversionType.Identity)
        {
            return expression;
        }
        else if (toType != BuiltInTypes.Error && fromType != BuiltInTypes.Error)
        {
            if (conversionType == ConversionType.None)
            {
                Diagnostics.ReportCannotConvert(location, fromType.Name, toType.Name);
                return new BoundErrorExpression();
            }
            else if (conversionType == ConversionType.Explicit && !allowExplicit)
            {
                Diagnostics.ReportCannotConvertImplicitly(location, fromType.Name, toType.Name);
                return new BoundErrorExpression();
            }
        }

        return new BoundConversionExpression(toType, expression);
    }

    /// <summary>
    /// Binds an array to a specific array type.
    /// </summary>
    private void BindArray(ArrayTypeSymbol arrayType, SyntaxExpression syntaxExpression, BoundExpression expression)
    {
        if (syntaxExpression is not SyntaxArrayExpression syntaxArrayExpression
            || expression is not BoundArrayExpression arrayExpression
            || arrayExpression.Type is not ArrayTypeSymbol expressionType)
        {
            Diagnostics.ReportCannotConvert(syntaxExpression.Location, expression.Type.Name, arrayType.Name);
            return;
        }

        if (arrayType == expressionType)
            return;

        SyntaxExpression[][] currentSyntaxArrays =
            [[.. syntaxArrayExpression.ArraySets.Select(static x => x.ElementExpression)]];
        BoundExpression[][] currentBoundArrays = [[.. arrayExpression.ElementExpressions]];

        for (int i = arrayType.Dimension; i > 0; i--)
        {
            var type = i == 1 ? arrayType.Type : arrayType.Type.GetArrayType(i - 1);

            List<SyntaxExpression[]> nextSyntaxArrays = new(currentBoundArrays.Length);
            List<BoundExpression[]> nextBoundArrays = new(currentBoundArrays.Length);

            for (int j = 0; j < currentBoundArrays.Length; j++)
            {
                var syntaxArray = currentSyntaxArrays[j];
                var array = currentBoundArrays[j];

                for (int k = 0; k < array.Length; k++)
                {
                    var syntaxArrayElement = syntaxArray[k];
                    var arrayElement = array[k];

                    if (arrayElement.Type != BuiltInTypes.Error
                        && arrayElement.Type != type
                        && (arrayElement.Type is not ArrayTypeSymbol || i == 1))
                    {
                        var location = syntaxArrayElement.Location;
                        Diagnostics.ReportCannotConvert(location, arrayElement.Type.Name, type.Name);
                    }

                    if (syntaxArrayElement is SyntaxArrayExpression nextSyntaxArrayExpression
                        && arrayElement is BoundArrayExpression nextBoundArrayExpression)
                    {
                        var item = nextSyntaxArrayExpression.ArraySets.Select(GetElementExpression()).ToArray();
                        nextSyntaxArrays.Add(item);
                        nextBoundArrays.Add([.. nextBoundArrayExpression.ElementExpressions]);
                    }
                }
            }

            currentSyntaxArrays = [.. nextSyntaxArrays];
            currentBoundArrays = [.. nextBoundArrays];
        }

        static Func<SyntaxArraySet, SyntaxExpression> GetElementExpression() => static x => x.ElementExpression;
    }

    /// <summary>
    /// Binds index sets for array or similar types.
    /// </summary>
    private ImmutableArray<BoundExpression>? BindIndexSets(ImmutableArray<SyntaxIndexSet> IndexSets, TypeSymbol type)
    {
        var indexExpressions = ImmutableArray.CreateBuilder<BoundExpression>();
        if (IndexSets.Length > 0)
        {
            if (type is not ArrayTypeSymbol arrayType)
            {
                var location = IndexSets.First().Location;
                Diagnostics.ReportCannotApplyIndexing(location, type.Name);
                return null;
            }

            if (arrayType.Dimension < IndexSets.Length)
            {
                var location = IndexSets[^(arrayType.Dimension - 1)].Location;
                Diagnostics.ReportCannotApplyIndexing(location, arrayType.Type.Name);
                return null;
            }

            var foundError = false;
            foreach (var syntaxIndexSet in IndexSets)
            {
                var indexExpression = BindExpression(syntaxIndexSet.IndexExpression);
                if (indexExpression.Type != BuiltInTypes.Int && indexExpression.Type != BuiltInTypes.Error)
                {
                    foundError = true;
                    Diagnostics.ReportIndexNotANumber(syntaxIndexSet.IndexExpression.Location);
                }

                indexExpressions.Add(indexExpression);
            }

            if (foundError)
                return null;
        }

        return indexExpressions.ToImmutableArray();
    }

    /// <summary>
    /// Binds arguments for function or class calls.
    /// </summary>
    private ImmutableArray<BoundExpression>? BindArguments<T>(ImmutableArray<SyntaxArgumentSet> argumentSets,
      SyntaxToken endToken, T symbol) where T : Symbol, IParameterizableSymbol
    {
        var binder = _data.Class?.Base ?? this;
        var foundError = false;

        var symbolKind = symbol is FunctionSymbol ? Constants.Function : Constants.Class;
        var parameters = symbol.Parameters;
        if (argumentSets.Length != parameters.Length)
        {
            if (argumentSets.Length < parameters.Length)
            {
                binder.Diagnostics.ReportIncorrectArgumentCount(endToken.Location, symbolKind, symbol.Name,
                  parameters.Length, argumentSets.Length);
            }
            else
            {
                var start = argumentSets[parameters.Length].ArgumentExpression.Span.Start;
                var end = endToken.Span.End - start - 1;
                var argumentsSpan = new TextSpan(start, end);
                var text = _data.FileManager.GetTree(binder._data.Path).Text;
                var argumentsLocation = new TextLocation(text, argumentsSpan);

                binder.Diagnostics.ReportIncorrectArgumentCount(argumentsLocation, symbolKind, symbol.Name,
                  parameters.Length, argumentSets.Length);
            }

            foundError = true;
        }

        var count = Math.Min(argumentSets.Length, parameters.Length);
        var arguments = ImmutableArray.CreateBuilder<BoundExpression>();

        for (var i = 0; i < count; i++)
        {
            var parameter = parameters[i];
            var argument = binder.BindExpression(argumentSets[i].ArgumentExpression);
            var conversionType = Conversion.Classify(argument.Type, parameter.Type);

            var incorrectType = false;
            if (argument.Type != BuiltInTypes.Error
                && (conversionType == ConversionType.None || conversionType == ConversionType.Explicit))
            {
                TextLocation location = argumentSets[i].ArgumentExpression.Location;
                binder.Diagnostics.ReportIncorrectArgumentType(location, parameter.Name, parameter.Type.Name,
                  argument.Type.Name);

                incorrectType = true;
                foundError = true;
            }

            argument = incorrectType
                ? argument : binder.BindConversion(argumentSets[i].ArgumentExpression, argument, parameter.Type);
            arguments.Add(argument);
        }

        return !foundError ? arguments.ToImmutableArray() : null;
    }
}