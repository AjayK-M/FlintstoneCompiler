using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.Lowering;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class Binder
{
    private static int _labelIndex = 0;
    private readonly static Stack<Tuple<BoundLabel, BoundLabel>> _loopLabels = new();

    private readonly BoundScope _boundScope;
    private readonly BinderData _data;

    private Binder(BoundScope boundScope, BinderData data)
    {
        _boundScope = boundScope;
        _data = data;
    }

    public DiagnosticBag Diagnostics { get; } = new();

    public static string GetLabelSting()
    {
        return _labelIndex++.ToString();
    }

    internal static BoundProgram BindProgram(FileManager fileManager, SyntaxTree tree, BoundScope boundScope)
    {
        var path = tree.Root.Path;
        var parent = fileManager.RootPath == path ? fileManager.GetParentProgram() : null;

        if (fileManager.GetDiagnostics().Any())
        {
            return new BoundProgram(parent, tree, boundScope.Scope, new([], path), []);
        }

        var binder = new Binder(boundScope, new BinderData(fileManager, tree));
        var root = binder.BindRootComponent(tree.Root);
        return new BoundProgram(parent, tree, boundScope.Scope, root, binder.Diagnostics);
    }

    private BoundRootComponent BindRootComponent(SyntaxRootComponent syntaxRoot)
    {
        var components = ImmutableArray.CreateBuilder<BoundComponent>();
        var statementComponents = ImmutableArray.CreateBuilder<BoundStatementComponent>();

        var syntaxComponents = syntaxRoot.Components;
        foreach (var syntaxComponent in syntaxComponents)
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
            {
                statementComponents.Add(statementComponent);
            }
            else if (component != null)
            {
                components.Add(component);
            }
        }

        var statements = statementComponents.Select(GetStatement());
        var rootStatement = new BoundBlockStatement(statements.ToImmutableArray());
        var loweredStatement = Lowerer.Lower(rootStatement);

        components.Add(new BoundStatementComponent(loweredStatement));

        return new BoundRootComponent(components.ToImmutableArray(), syntaxRoot.Path);

        static Func<BoundStatementComponent, BoundStatement> GetStatement()
        {
            return static x => x.Statement;
        }
    }

    private BoundImportComponent? BindImportComponent(SyntaxImportComponent syntaxComponent)
    {
        var nameToken = syntaxComponent.NameToken ?? syntaxComponent.LinkedSymbolToken;
        if (nameToken.IsMissing)
        {
            return null;
        }

        var importVariable = _boundScope.GetScopeSymbol<ImportVariableSymbol>(nameToken.Text);
        _boundScope.TryDeclareVariable(importVariable);

        return new BoundImportComponent(importVariable);
    }

    private BoundPropertyComponent? BindPropertyComponent(SyntaxPropertyComponent syntaxComponent)
    {
        if (syntaxComponent.IdentifierToken.IsMissing)
        {
            return null;
        }

        var name = syntaxComponent.IdentifierToken.Text;
        var property = _boundScope.GetScopeSymbol<PropertyVariableSymbol>(name);
        var syntaxSourceExpression = syntaxComponent.SourceExpression;
        var sourceExpression = BindExpression(syntaxSourceExpression, isVoidValid: false);

        if (property.Type == BuiltInTypes.Object)
        {
            property.Type = sourceExpression.Type;
        }
        else if (property.Type != sourceExpression.Type)
        {
            sourceExpression = BindConversion(syntaxSourceExpression, sourceExpression, property.Type);
        }

        return new BoundPropertyComponent(property, sourceExpression);
    }

    private BoundFunctionComponent? BindFunctionComponent(SyntaxFunctionComponent syntaxComponent)
    {
        if (syntaxComponent.IdentifierToken.IsMissing)
        {
            return null;
        }

        var name = syntaxComponent.IdentifierToken.Text;
        var function = _boundScope.GetScopeSymbol<FunctionSymbol>(name);

        var boundScope = _boundScope.GetChildScope(name);
        var binder = new Binder(boundScope, new BinderData(_data, function));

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

    private BoundClassComponent? BindClassComponent(SyntaxClassComponent syntaxComponent)
    {
        if (syntaxComponent.IdentifierToken.IsMissing)
        {
            return null;
        }

        var name = syntaxComponent.IdentifierToken.Text;
        var @class = _boundScope.GetScopeSymbol<ClassSymbol>(name);

        var boundScope = _boundScope.GetChildScope(name);
        var binder = new Binder(boundScope, new BinderData(_data));
        for (int i = 0; i < @class.Parameters.Length; i++)
        {
            ParameterVariableSymbol? parameter = @class.Parameters[i];
            var globalVariable = binder._boundScope.GetScopeSymbol<GlobalVariableSymbol>(parameter.Name);
            binder._boundScope.TryDeclareVariable(globalVariable);
        }

        var root = binder.BindRootComponent(syntaxComponent.Root);
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundClassComponent(@class, root);
    }

    private BoundStatementComponent? BindStatementComponent(SyntaxStatementComponent syntaxComponent)
    {
        return new BoundStatementComponent(BindStatement(syntaxComponent.Statement));
    }

    private static BoundExpressionStatement BindErrorStatement()
    {
        return new BoundExpressionStatement(new BoundErrorExpression());
    }

    private BoundStatement BindStatement(SyntaxStatement syntaxStatement)
    {
        return syntaxStatement.Kind switch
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
    }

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

    private BoundExpressionStatement BindExpressionStatement(SyntaxExpressionStatement syntaxStatement)
    {
        var expression = BindExpression(syntaxStatement.Expression);
        return new BoundExpressionStatement(expression);
    }

    private BoundVariableStatement BindVariableStatement(SyntaxVariableStatement syntaxStatement)
    {
        var name = syntaxStatement.IdentifierToken.Text;
        var variable = _boundScope.GetScopeSymbol<VariableSymbol>(name);

        var expression = BindExpression(syntaxStatement.SourceExpression, isVoidValid: false);
        if (variable.Type == BuiltInTypes.Object)
        {
            variable.Type = expression.Type;
        }
        else if (expression.Type != variable.Type)
        {
            expression = BindConversion(syntaxStatement.SourceExpression, expression, variable.Type);
        }

        _boundScope.TryDeclareVariable(variable);

        return new BoundVariableStatement(variable, expression);
    }

    private BoundIfStatement BindIfStatement(SyntaxIfStatement syntaxStatement)
    {
        var conditionExpressions = ImmutableArray.CreateBuilder<BoundExpression>();
        var bodyStatements = ImmutableArray.CreateBuilder<BoundStatement>();

        for (int i = 0; i < syntaxStatement.ConditionSets.Length; i++)
        {
            var syntaxConditionSet = syntaxStatement.ConditionSets[i];
            var syntaxBodyStatement = syntaxStatement.BodyStatements[i];

            BoundExpression? conditionExpression;
            if (syntaxConditionSet.ConditionExpression != null)
            {
                conditionExpression = BindExpression(syntaxConditionSet.ConditionExpression, BuiltInTypes.Bool);
            }
            else
            {
                conditionExpression = new BoundLiteralExpression(true);
            }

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

    private BoundWhileStatement BindWhileStatement(SyntaxWhileStatement syntaxStatement)
    {
        var continueLabel = new BoundLabel(GetLabelSting());
        var breakLabel = new BoundLabel(GetLabelSting());
        _loopLabels.Push(new Tuple<BoundLabel, BoundLabel>(continueLabel, breakLabel));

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

    private BoundForStatement BindForStatement(SyntaxForStatement syntaxStatement)
    {
        var continueLabel = new BoundLabel(GetLabelSting());
        var breakLabel = new BoundLabel(GetLabelSting());
        _loopLabels.Push(new Tuple<BoundLabel, BoundLabel>(continueLabel, breakLabel));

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
        return new BoundGotoStatement(loopLabel.Item1);
    }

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
        return new BoundGotoStatement(loopLabel.Item2);
    }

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
        {
            var location = syntaxStatement.Expression.Location;
            Diagnostics.ReportInvalidReturnType(location, function.Name, function.Type.Name, expression.Type.Name);
            return BindErrorStatement();
        }

        return new BoundReturnStatement(expression);
    }

    private BoundExpression BindExpression(SyntaxExpression syntaxExpression)
    {
        return syntaxExpression.Kind switch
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
    }

    private BoundExpression BindExpression(SyntaxExpression syntaxExpression, TypeSymbol type)
    {
        return BindConversion(syntaxExpression, null, type);
    }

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

    private BoundExpression BindParenthesisExpression(SyntaxParenthesisExpression syntaxExpression)
    {
        return BindExpression(syntaxExpression.EnclosedExpression);
    }

    private static BoundLiteralExpression BindLiteralExpression(SyntaxLiteralExpression syntaxExpression)
    {
        return new BoundLiteralExpression(syntaxExpression.Value);
    }

    private BoundExpression BindVariableExpression(SyntaxVariableExpression syntaxExpression)
    {
        if (syntaxExpression.IdentifierToken.IsMissing)
        {
            return new BoundErrorExpression();
        }

        var name = syntaxExpression.IdentifierToken.Text;
        var variable = _boundScope.GetDeclaredVariable<VariableSymbol>(name);
        variable ??= _boundScope.TryGetScopeSymbol<PropertyVariableSymbol>(name);
        if (variable == null)
        {
            var location = syntaxExpression.IdentifierToken.Location;

            if (_data.BaseBinder == null)
            {
                Diagnostics.ReportNotAVariable(location);
            }
            else
            {
                Diagnostics.ReportNotAClassMember(location, name, Constants.property, _data.ClassName ?? "");
            }

            return new BoundErrorExpression();
        }

        if (_data.CheckAccess && !(variable is PropertyVariableSymbol property && property.Exported))
        {
            var location = syntaxExpression.IdentifierToken.Location;
            Diagnostics.ReportNotAnExportedMember(location, name, Constants.property);
            return new BoundErrorExpression();
        }

        var indexExpressions = BindIndexSets(syntaxExpression.IndexSets, variable.Type);
        if (!indexExpressions.HasValue)
        {
            return new BoundErrorExpression();
        }

        return new BoundVariableExpression(variable, indexExpressions.Value);
    }

    private BoundExpression BindAssignmentExpression(SyntaxAssignmentExpression syntaxExpression)
    {
        var expression = BindExpression(syntaxExpression.VariableExpression);
        if (expression is not BoundVariableExpression variableExpression)
        {
            if (expression is not BoundErrorExpression)
            {
                Diagnostics.ReportNotAValidAssignee(syntaxExpression.VariableExpression.Location);
            }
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

    private BoundExpression BindUnaryExpression(SyntaxUnaryExpression syntaxExpression)
    {
        var operand = BindExpression(syntaxExpression.Operand);
        if (operand.Type == BuiltInTypes.Error)
        {
            return new BoundErrorExpression();
        }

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

    private BoundExpression BindBinaryExpression(SyntaxBinaryExpression syntaxExpression)
    {
        var leftOperand = BindExpression(syntaxExpression.LeftOperand);
        var rightOperand = BindExpression(syntaxExpression.RightOperand);
        if (leftOperand.Type == BuiltInTypes.Error || rightOperand.Type == BuiltInTypes.Error)
        {
            return new BoundErrorExpression();
        }

        SyntaxKind kind = syntaxExpression.OperatorToken.Kind;
        var binaryOperator = BoundBinaryOperator.Bind(kind, leftOperand.Type, rightOperand.Type);
        if (binaryOperator.OperatorKind == BoundBinaryOperatorKind.Error)
        {
            TextLocation location = syntaxExpression.OperatorToken.Location;
            var operatorText = syntaxExpression.OperatorToken.Text;
            Diagnostics.ReportUndefinedBinaryOperator(location, operatorText, leftOperand.Type.Name,
                rightOperand.Type.Name);
            return new BoundErrorExpression();
        }

        return new BoundBinaryExpression(leftOperand, binaryOperator, rightOperand);
    }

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

        TypeSymbol type = BuiltInTypes.Object.GetArrayType(dimension: 1);
        if (typeSet.Count > 0 && typeSet.All(static x => x is ArrayTypeSymbol))
        {
            var arrayTypes = typeSet.Cast<ArrayTypeSymbol>();

            var dimensions = arrayTypes.Select(static x => x.Dimension).Distinct();
            var dimension = dimensions.Min();

            var distinctTypes = arrayTypes.Select(static x => x.Type).Distinct();
            type = dimensions.Count() == 1 && distinctTypes.Count() == 1
                ? distinctTypes.First()
                : BuiltInTypes.Object;

            type = type.GetArrayType(dimension + 1);
        }
        else if (typeSet.Count > 0 && typeSet.All(static x => x is not ArrayTypeSymbol))
        {
            type = typeSet.Count == 1 ? typeSet.First() : BuiltInTypes.Object;
            type = type.GetArrayType(dimension: 1);
        }

        return new BoundArrayExpression(type, arrayElements.ToImmutableArray());
    }

    private BoundExpression BindCallExpression(SyntaxCallExpression syntaxExpression)
    {
        if (syntaxExpression.FunctionExpression is not SyntaxVariableExpression syntaxVariableExpression)
        {
            Diagnostics.ReportNotAFunction(syntaxExpression.FunctionExpression.Location);
            return new BoundErrorExpression();
        }

        var name = syntaxVariableExpression.IdentifierToken.Text;
        if (BoundScope.BuiltInTypes.TryGetValue(name, out var type) && type is IConverter)
        {
            var argumentExpression = syntaxExpression.ArgumentSets.First().ArgumentExpression;
            return BindConversion(argumentExpression, null, type, allowExplicit: true);
        }

        FunctionSymbol? function;
        ImportVariableSymbol? importVariable = null;
        if (BoundScope.BuiltInFunctions.TryGetValue(name, out var builtInFunction))
        {
            function = builtInFunction;
        }
        else
        {
            function = _boundScope.GetAvailableSymbol<FunctionSymbol>(name, out importVariable);
            if (function == null)
            {
                var location = syntaxExpression.FunctionExpression.Location;
                if (_data.BaseBinder == null)
                {
                    Diagnostics.ReportNotAFunction(location);
                }
                else
                {
                    var className = _data.ClassName ?? "";
                    Diagnostics.ReportNotAClassMember(location, name, Constants.function, className);
                }

                return new BoundErrorExpression();
            }

            if (_data.CheckAccess && !function.Exported)
            {
                var location = syntaxExpression.FunctionExpression.Location;
                Diagnostics.ReportNotAnExportedMember(location, name, Constants.function);
                return new BoundErrorExpression();
            }
        }

        var arguments = BindArguments(syntaxExpression.ArgumentSets, syntaxExpression.CloseParenthesisToken, function);
        if (!arguments.HasValue)
        {
            return new BoundErrorExpression();
        }

        var indexExpressions = BindIndexSets(syntaxExpression.IndexSets, function.Type);
        if (!indexExpressions.HasValue)
        {
            return new BoundErrorExpression();
        }

        return new BoundCallExpression(function, importVariable, arguments.Value, indexExpressions.Value);
    }

    private BoundExpression BindNewObjectExpression(SyntaxNewObjectExpression syntaxExpression)
    {
        if (syntaxExpression.ClassExpression is not SyntaxVariableExpression syntaxVariableExpression)
        {
            Diagnostics.ReportNotAClass(syntaxExpression.ClassExpression.Location);
            return new BoundErrorExpression();
        }

        var name = syntaxVariableExpression.IdentifierToken.Text;

        ClassSymbol? @class = _boundScope.GetAvailableSymbol<ClassSymbol>(name, out var importVariable);
        if (@class == null)
        {
            var location = syntaxExpression.ClassExpression.Location;

            if (_data.BaseBinder == null)
            {
                Diagnostics.ReportNotAClass(location);
            }
            else
            {
                var parentClassName = _data.ClassName ?? "";
                Diagnostics.ReportNotAClassMember(location, name, Constants.nestedClass, parentClassName);
            }

            return new BoundErrorExpression();
        }

        if (_data.CheckAccess && !@class.Exported)
        {
            var location = syntaxExpression.ClassExpression.Location;
            Diagnostics.ReportNotAnExportedMember(location, name, Constants.nestedClass);
            return new BoundErrorExpression();
        }

        var arguments = BindArguments(syntaxExpression.ArgumentSets, syntaxExpression.CloseParenthesisToken, @class);
        return arguments == null
            ? new BoundErrorExpression()
            : new BoundNewObjectExpression(@class, importVariable, arguments.Value);
    }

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
            {
                Diagnostics.AddRange(binder.Diagnostics);
            }

            if (expression.Type == BuiltInTypes.Error)
            {
                return new BoundErrorExpression();
            }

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

            var classScope = binder._boundScope.FindClassScope(className, out var checkMemberAccess,
                out var importVariable);
            checkAccess = checkAccess || checkMemberAccess;

            expressions.Add(expression);

            SyntaxTree tree = importVariable != null
                ? _data.FileManager.GetTree(importVariable.Path)
                : baseBinder._data.Tree;

            var data = new BinderData(baseBinder._data, tree, baseBinder, className, checkAccess);
            binder = new Binder(classScope, data);
        }

        var memberExpression = binder.BindExpression(syntaxExpression.MemberExpression);
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundAccessExpression(expressions.ToImmutableArray(), memberExpression);
    }

    private BoundExpression BindConversion(SyntaxExpression syntaxExpression, BoundExpression? expression,
        TypeSymbol toType, bool allowExplicit = false)
    {
        var location = syntaxExpression.Location;
        expression ??= BindExpression(syntaxExpression);

        TypeSymbol fromType = expression.Type;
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
        {
            return;
        }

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

        static Func<SyntaxArraySet, SyntaxExpression> GetElementExpression()
        {
            return static x => x.ElementExpression;
        }
    }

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
            {
                return null;
            }
        }

        return indexExpressions.ToImmutableArray();
    }

    private ImmutableArray<BoundExpression>? BindArguments<T>(ImmutableArray<SyntaxArgumentSet> argumentSets,
        SyntaxToken endToken, T symbol) where T : Symbol, IParameterizableSymbol
    {
        var binder = _data.BaseBinder ?? this;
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
                var additionArgumentSpan = new TextSpan(start, end);
                var additionArgumentLocation = new TextLocation(_data.Tree.Text, additionArgumentSpan);

                binder.Diagnostics.ReportIncorrectArgumentCount(additionArgumentLocation, symbolKind, symbol.Name,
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
                ? argument
                : binder.BindConversion(argumentSets[i].ArgumentExpression, argument, parameter.Type);
            arguments.Add(argument);
        }

        return !foundError ? arguments.ToImmutableArray() : null;
    }
}