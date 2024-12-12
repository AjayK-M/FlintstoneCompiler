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
            return new BoundProgram(parent, tree, boundScope.Scope, [], new([], path));
        }

        var binder = new Binder(boundScope, new BinderData(fileManager, tree));
        var boundRootComponent = binder.BindRootComponent(tree.Root);
        return new BoundProgram(parent, tree, boundScope.Scope, binder.Diagnostics, boundRootComponent);
    }

    private BoundRootComponent BindRootComponent(SyntaxRootComponent syntaxRoot)
    {
        var boundComponents = ImmutableArray.CreateBuilder<BoundComponent>();
        var boundStatementComponents = ImmutableArray.CreateBuilder<BoundStatementComponent>();

        var syntaxComponents = syntaxRoot.Components;
        foreach (SyntaxComponent syntaxComponent in syntaxComponents)
        {
            BoundComponent? boundComponent = syntaxComponent switch
            {
                SyntaxImportComponent => BindImportComponent((SyntaxImportComponent)syntaxComponent),
                SyntaxClassComponent => BindClassComponent((SyntaxClassComponent)syntaxComponent),
                SyntaxFunctionComponent => BindFunctionComponent((SyntaxFunctionComponent)syntaxComponent),
                SyntaxStatementComponent => BindStatementComponent((SyntaxStatementComponent)syntaxComponent),
                _ => throw new Exception($"Unexpected component kind: {syntaxComponent.Kind}.")
            };

            if (boundComponent is BoundStatementComponent boundStatementComponent)
            {
                boundStatementComponents.Add(boundStatementComponent);
            }
            else if (boundComponent != null)
            {
                boundComponents.Add(boundComponent);
            }
        }

        var boundStatements = boundStatementComponents.Select(GetStatement());
        var boundRootStatement = new BoundBlockStatement(boundStatements.ToImmutableArray());
        var boundLoweredStatement = Lowerer.Lower(boundRootStatement);

        boundComponents.Add(new BoundStatementComponent(boundLoweredStatement));

        return new BoundRootComponent(boundComponents.ToImmutableArray(), syntaxRoot.Path);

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

        return new BoundImportComponent(importVariable);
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
            ParameterSymbol? parameter = @class.Parameters[i];
            var globalVariable = binder._boundScope.GetScopeSymbol<GlobalVariableSymbol>(parameter.Name);
            binder._boundScope.TryDeclareVariable(globalVariable);
        }

        var boundRootComponent = binder.BindRootComponent(syntaxComponent.RootComponent);
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundClassComponent(@class, boundRootComponent);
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
            ParameterSymbol? parameter = function.Parameters[i];
            binder._boundScope.TryDeclareVariable(parameter);
        }

        var boundStatement = binder.BindStatement(syntaxComponent.BodyStatement);
        Diagnostics.AddRange(binder.Diagnostics);

        if (boundStatement is BoundBlockStatement boundBlockStatement && function is not IBuiltInFunction)
        {
            boundBlockStatement = Lowerer.Lower(boundBlockStatement);
            if (function.Type != BuiltInTypes.Void && !ControlFlowGraph.AllPathsReturn(boundBlockStatement))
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

        return new BoundFunctionComponent(function, boundBlockStatement);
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

    private BoundBlockStatement BindBlockStatement(SyntaxBlockStatement syntaxBlockStatement)
    {
        var boundStatements = ImmutableArray.CreateBuilder<BoundStatement>();

        var scopeKey = syntaxBlockStatement.OpenBraceToken.Span.Start.ToString();
        var boundScope = _boundScope.GetChildScope(scopeKey);

        var binder = new Binder(boundScope, _data);
        foreach (var syntaxStatement in syntaxBlockStatement.Statements)
        {
            var boundStatement = binder.BindStatement(syntaxStatement);
            boundStatements.Add(boundStatement);
        }
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundBlockStatement(boundStatements.ToImmutableArray());
    }

    private BoundExpressionStatement BindExpressionStatement(SyntaxExpressionStatement syntaxStatement)
    {
        var boundExpression = BindExpression(syntaxStatement.Expression);
        return new BoundExpressionStatement(boundExpression);
    }

    private BoundVariableStatement BindVariableStatement(SyntaxVariableStatement syntaxStatement)
    {
        var name = syntaxStatement.IdentifierToken.Text;
        var variable = _boundScope.GetScopeSymbol<VariableSymbol>(name);

        var boundExpression = BindExpression(syntaxStatement.SourceExpression, isVoidValid: false);
        if (variable.Type == BuiltInTypes.Object)
        {
            variable.Type = boundExpression.Type;
        }
        else if (boundExpression.Type != variable.Type)
        {
            boundExpression = BindConversion(syntaxStatement.SourceExpression, boundExpression, variable.Type);
        }

        _boundScope.TryDeclareVariable(variable);

        return new BoundVariableStatement(variable, boundExpression);
    }

    private BoundIfStatement BindIfStatement(SyntaxIfStatement syntaxStatement)
    {
        var boundConditionExpressions = ImmutableArray.CreateBuilder<BoundExpression?>();
        var boundBodyStatements = ImmutableArray.CreateBuilder<BoundStatement>();

        for (int i = 0; i < syntaxStatement.ConditionSets.Length; i++)
        {
            var syntaxConditionSet = syntaxStatement.ConditionSets[i];
            var syntaxBodyStatement = syntaxStatement.BodyStatements[i];

            BoundExpression? boundConditionExpression = null;
            if (syntaxConditionSet.ConditionExpression != null)
            {
                boundConditionExpression = BindExpression(syntaxConditionSet.ConditionExpression, BuiltInTypes.Bool);
            }

            var boundBodyStatement = BindStatement(syntaxBodyStatement);
            if (boundBodyStatement is not BoundBlockStatement)
            {
                var keywordToken = syntaxConditionSet.KeywordToken;
                Diagnostics.ReportInvalidStatementStart(keywordToken.Location, keywordToken.Text);
                continue;
            }

            boundConditionExpressions.Add(boundConditionExpression);
            boundBodyStatements.Add(boundBodyStatement);
        }

        return new BoundIfStatement(boundConditionExpressions.ToImmutableArray(), boundBodyStatements.ToImmutableArray());
    }

    private BoundWhileStatement BindWhileStatement(SyntaxWhileStatement syntaxStatement)
    {
        var continueLabel = new BoundLabel(GetLabelSting());
        var breakLabel = new BoundLabel(GetLabelSting());
        _loopLabels.Push(new Tuple<BoundLabel, BoundLabel>(continueLabel, breakLabel));

        var boundConditionExpression = BindExpression(syntaxStatement.ConditionExpression, BuiltInTypes.Bool);

        var boundBodyStatement = BindStatement(syntaxStatement.BodyStatement);
        if (boundBodyStatement is not BoundBlockStatement)
        {
            var location = syntaxStatement.WhileKeyword.Location;
            var keywordText = SyntaxFacts.GetText(SyntaxKind.WhileKeyword) ?? string.Empty;
            Diagnostics.ReportInvalidStatementStart(location, keywordText);
        }

        _loopLabels.Pop();

        return new BoundWhileStatement(continueLabel, breakLabel, boundConditionExpression, boundBodyStatement);
    }

    private BoundForStatement BindForStatement(SyntaxForStatement syntaxStatement)
    {
        var continueLabel = new BoundLabel(GetLabelSting());
        var breakLabel = new BoundLabel(GetLabelSting());
        _loopLabels.Push(new Tuple<BoundLabel, BoundLabel>(continueLabel, breakLabel));

        var boundStartExpression = BindExpression(syntaxStatement.StartExpression, BuiltInTypes.Int);
        var boundEndExpression = BindExpression(syntaxStatement.EndExpression, BuiltInTypes.Int);

        var scopeKey = syntaxStatement.ForKeyword.Span.Start.ToString();
        var boundScope = _boundScope.GetChildScope(scopeKey);

        var name = syntaxStatement.IdentifierToken.Text;
        var variable = boundScope.GetScopeSymbol<VariableSymbol>(name);
        boundScope.TryDeclareVariable(variable);

        var binder = new Binder(boundScope, _data);
        var boundStatement = binder.BindStatement(syntaxStatement.BodyStatement);
        if (boundStatement is not BoundBlockStatement)
        {
            TextLocation location = syntaxStatement.ForKeyword.Location;
            string keywordText = SyntaxFacts.GetText(SyntaxKind.ForKeyword) ?? string.Empty;
            Diagnostics.ReportInvalidStatementStart(location, keywordText);
        }
        Diagnostics.AddRange(binder.Diagnostics);

        _loopLabels.Pop();

        return new BoundForStatement(continueLabel, breakLabel, variable, boundStartExpression, boundEndExpression,
            boundStatement);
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

        var boundExpression = BindExpression(syntaxStatement.Expression);
        if (boundExpression.Type != BuiltInTypes.Error && boundExpression.Type != function.Type)
        {
            var location = syntaxStatement.Expression.Location;
            Diagnostics.ReportInvalidReturnType(location, function.Name, function.Type, boundExpression.Type);
            return BindErrorStatement();
        }

        return new BoundReturnStatement(boundExpression);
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
        var boundExpression = BindExpression(syntaxExpression);
        if (!isVoidValid && boundExpression.Type != BuiltInTypes.Error && boundExpression.Type == BuiltInTypes.Void)
        {
            Diagnostics.ReportVoidExpressionType(syntaxExpression.Location);
            return new BoundErrorExpression();
        }

        return boundExpression;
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
        if (variable == null)
        {
            var location = syntaxExpression.IdentifierToken.Location;

            if (_data.BaseBinder == null)
            {
                Diagnostics.ReportNotAVariable(location);
            }
            else
            {
                Diagnostics.ReportNotAClassMember(location, name, "variable", _data.ClassName ?? string.Empty);
            }

            return new BoundErrorExpression();
        }

        var boundIndexExpressions = ImmutableArray.CreateBuilder<BoundExpression>();
        if (syntaxExpression.IndexSets.Length > 0)
        {
            if (variable.Type is not ArrayTypeSymbol arrayType)
            {
                var location = syntaxExpression.IndexSets.First().Location;
                Diagnostics.ReportCannotApplyIndexing(location, variable.Type);
                return new BoundErrorExpression();
            }

            if (arrayType.Dimension < syntaxExpression.IndexSets.Length)
            {
                var location = syntaxExpression.IndexSets[^(arrayType.Dimension - 1)].Location;
                Diagnostics.ReportCannotApplyIndexing(location, arrayType.Type);
                return new BoundErrorExpression();
            }

            var foundError = false;
            foreach (var syntaxIndexSet in syntaxExpression.IndexSets)
            {
                var boundIndexExpression = BindExpression(syntaxIndexSet.IndexExpression);
                if (boundIndexExpression.Type != BuiltInTypes.Int && boundIndexExpression.Type != BuiltInTypes.Error)
                {
                    foundError = true;
                    Diagnostics.ReportIndexNotANumber(syntaxIndexSet.IndexExpression.Location);

                    continue;
                }

                boundIndexExpressions.Add(boundIndexExpression);
            }

            if (foundError)
            {
                return new BoundErrorExpression();
            }
        }

        return new BoundVariableExpression(variable, boundIndexExpressions.ToImmutableArray());
    }

    private BoundExpression BindAssignmentExpression(SyntaxAssignmentExpression syntaxExpression)
    {
        var boundExpression = BindExpression(syntaxExpression.VariableExpression);
        if (boundExpression is not BoundVariableExpression boundVariableExpression)
        {
            if (boundExpression is not BoundErrorExpression)
            {
                Diagnostics.ReportNotAValidAssignee(syntaxExpression.VariableExpression.Location);
            }
            return new BoundErrorExpression();
        }

        if (boundVariableExpression.Variable.IsReadOnly)
        {
            var location = syntaxExpression.EqualsToken.Location;
            var variableName = boundVariableExpression.Variable.Name;
            Diagnostics.ReportCannotAssign(location, variableName);
            return new BoundErrorExpression();
        }

        var boundSourceExpression = BindExpression(syntaxExpression.SourceExpression, boundVariableExpression.Type);
        return new BoundAssignmentExpression(boundVariableExpression, boundSourceExpression);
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
            Diagnostics.ReportUndefinedUnaryOperator(location, operatorText, operand.Type);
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
            Diagnostics.ReportUndefinedBinaryOperator(location, operatorText, leftOperand.Type, rightOperand.Type);
            return new BoundErrorExpression();
        }

        return new BoundBinaryExpression(leftOperand, binaryOperator, rightOperand);
    }

    private BoundArrayExpression BindArrayExpression(SyntaxArrayExpression syntaxExpression)
    {
        var boundArrayElements = ImmutableArray.CreateBuilder<BoundExpression>();

        var typeSet = new HashSet<TypeSymbol>();
        foreach (var syntaxArraySet in syntaxExpression.ArraySets)
        {
            var boundArrayElement = BindExpression(syntaxArraySet.ElementExpression);
            boundArrayElements.Add(boundArrayElement);

            typeSet.Add(boundArrayElement.Type);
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

        return new BoundArrayExpression(type, boundArrayElements.ToImmutableArray());
    }

    private BoundExpression BindCallExpression(SyntaxCallExpression syntaxExpression)
    {
        if (syntaxExpression.FunctionExpression is not SyntaxVariableExpression syntaxVariableExpression)
        {
            Diagnostics.ReportNotAFunction(syntaxExpression.FunctionExpression.Location);
            return new BoundErrorExpression();
        }

        var functionName = syntaxVariableExpression.IdentifierToken.Text;
        var type = BuiltInTypes.GetAll().Where(type => type is IConverter).FirstOrDefault(t => t.Name == functionName);
        if (type != null)
        {
            var argumentExpression = syntaxExpression.ArgumentSets.First().ArgumentExpression;
            return BindConversion(argumentExpression, null, type, allowExplicit: true);
        }

        var function = _boundScope.GetAvailableSymbol<FunctionSymbol>(functionName, out var importVariable);
        if (function == null)
        {
            var location = syntaxExpression.FunctionExpression.Location;
            if (_data.BaseBinder == null)
            {
                Diagnostics.ReportNotAFunction(location);
            }
            else
            {
                Diagnostics.ReportNotAClassMember(location, functionName, "function", _data.ClassName ?? string.Empty);
            }

            return new BoundErrorExpression();
        }

        var boundArguments = BindArguments(syntaxExpression.ArgumentSets, syntaxExpression.CloseParenthesisToken,
            function);
        return boundArguments == null
            ? new BoundErrorExpression()
            : new BoundCallExpression(function, importVariable, boundArguments.Value);
    }

    private BoundExpression BindNewObjectExpression(SyntaxNewObjectExpression syntaxExpression)
    {
        if (syntaxExpression.ClassExpression is not SyntaxVariableExpression syntaxVariableExpression)
        {
            Diagnostics.ReportNotAClass(syntaxExpression.ClassExpression.Location);
            return new BoundErrorExpression();
        }

        var className = syntaxVariableExpression.IdentifierToken.Text;

        ClassSymbol? @class = _boundScope.GetAvailableSymbol<ClassSymbol>(className, out var importVariable);
        if (@class == null)
        {
            var location = syntaxExpression.ClassExpression.Location;

            if (_data.BaseBinder == null)
            {
                Diagnostics.ReportNotAClass(location);
            }
            else
            {
                Diagnostics.ReportNotAClassMember(location, className, "nested class", _data.ClassName ?? string.Empty);
            }

            return new BoundErrorExpression();
        }

        var boundArguments = BindArguments(syntaxExpression.ArgumentSets, syntaxExpression.CloseParenthesisToken, @class);
        return boundArguments == null
            ? new BoundErrorExpression()
            : new BoundNewObjectExpression(@class, importVariable, boundArguments.Value);
    }

    private BoundExpression BindAccessExpression(SyntaxAccessExpression syntaxExpression)
    {
        var variableExpressions = ImmutableArray.CreateBuilder<BoundVariableExpression>();

        var binder = this;
        var baseBinder = this;
        foreach (var dotSet in syntaxExpression.DotSets)
        {
            var boundExpression = binder.BindVariableExpression(dotSet.VariableExpression);
            if (boundExpression is not BoundVariableExpression boundVariableExpression
                || boundVariableExpression.Type == BuiltInTypes.Error)
            {
                return new BoundErrorExpression();
            }

            var variableName = boundVariableExpression.Variable.Name;
            var variableLocation = dotSet.VariableExpression.Location;

            var variable = binder._boundScope.GetDeclaredVariable<VariableSymbol>(variableName);
            if (variable == null)
            {
                Diagnostics.ReportNotAVariable(variableLocation);
                return new BoundErrorExpression();
            }

            var className = boundVariableExpression.Type.Name;
            var classScope = binder._boundScope.FindClassScope(className, out var importVariable);

            variableExpressions.Add(boundVariableExpression);

            SyntaxTree tree = importVariable != null
                ? _data.FileManager.GetTree(importVariable.Path)
                : baseBinder._data.Tree;

            binder = new Binder(classScope, new BinderData(baseBinder._data, tree, baseBinder, className));
        }

        var boundMemberExpression = binder.BindExpression(syntaxExpression.MemberExpression);
        Diagnostics.AddRange(binder.Diagnostics);

        return new BoundAccessExpression(variableExpressions.ToImmutableArray(), boundMemberExpression);
    }

    private BoundExpression BindConversion(SyntaxExpression syntaxExpression, BoundExpression? boundExpression,
        TypeSymbol type, bool allowExplicit = false)
    {
        var location = syntaxExpression.Location;
        boundExpression ??= BindExpression(syntaxExpression);

        if (type is ArrayTypeSymbol arrayType && boundExpression.Type != arrayType)
        {
            if (syntaxExpression is SyntaxArrayExpression && boundExpression is BoundArrayExpression)
            {
                BindArray(arrayType, syntaxExpression, boundExpression);
                return boundExpression;
            }

            Diagnostics.ReportCannotConvert(location, boundExpression.Type, type);
            return new BoundErrorExpression();
        }

        var conversionType = Conversion.Classify(boundExpression.Type, type);
        if (conversionType == ConversionType.Identity)
        {
            return boundExpression;
        }
        else if (type != BuiltInTypes.Error && boundExpression.Type != BuiltInTypes.Error)
        {
            if (conversionType == ConversionType.None)
            {
                Diagnostics.ReportCannotConvert(location, boundExpression.Type, type);
                return new BoundErrorExpression();
            }
            else if (conversionType == ConversionType.Explicit && !allowExplicit)
            {
                Diagnostics.ReportCannotConvertImplicitly(location, boundExpression.Type, type);
                return new BoundErrorExpression();
            }
        }

        return new BoundConversionExpression(type, boundExpression);
    }

    private void BindArray(ArrayTypeSymbol variableType, SyntaxExpression syntaxExpression,
        BoundExpression boundExpression)
    {
        if (syntaxExpression is not SyntaxArrayExpression syntaxArrayExpression
            || boundExpression is not BoundArrayExpression boundArrayExpression
            || boundArrayExpression.Type is not ArrayTypeSymbol expressionType)
        {
            Diagnostics.ReportCannotConvert(syntaxExpression.Location, boundExpression.Type, variableType);
            return;
        }

        if (variableType == expressionType)
        {
            return;
        }

        SyntaxExpression[][] currentSyntaxArrays = [[.. syntaxArrayExpression.ArraySets.Select(static x => x.ElementExpression)]];
        BoundExpression[][] currentBoundArrays = [[.. boundArrayExpression.ElementExpressions]];

        for (int i = variableType.Dimension; i > 0; i--)
        {
            var type = i == 1 ? variableType.Type : variableType.Type.GetArrayType(i - 1);

            List<SyntaxExpression[]> nextSyntaxArrays = new(currentBoundArrays.Length);
            List<BoundExpression[]> nextBoundArrays = new(currentBoundArrays.Length);

            for (int j = 0; j < currentBoundArrays.Length; j++)
            {
                var syntaxArray = currentSyntaxArrays[j];
                var boundArray = currentBoundArrays[j];

                for (int k = 0; k < boundArray.Length; k++)
                {
                    var syntaxArrayElement = syntaxArray[k];
                    var boundArrayElement = boundArray[k];

                    if (boundArrayElement.Type != BuiltInTypes.Error
                        && boundArrayElement.Type != type
                        && (boundArrayElement.Type is not ArrayTypeSymbol || i == 1))
                    {
                        var location = syntaxArrayElement.Location;
                        Diagnostics.ReportCannotConvert(location, boundArrayElement.Type, type);
                    }

                    if (syntaxArrayElement is SyntaxArrayExpression nextSyntaxArrayExpression
                        && boundArrayElement is BoundArrayExpression nextBoundArrayExpression)
                    {
                        nextSyntaxArrays.Add(nextSyntaxArrayExpression.ArraySets.Select(static x => x.ElementExpression).ToArray());
                        nextBoundArrays.Add([.. nextBoundArrayExpression.ElementExpressions]);
                    }
                }
            }

            currentSyntaxArrays = [.. nextSyntaxArrays];
            currentBoundArrays = [.. nextBoundArrays];
        }

    }

    private ImmutableArray<BoundExpression>? BindArguments(ImmutableArray<SyntaxArgumentSet> argumentSets,
        SyntaxToken endToken, Symbol symbol)
    {
        var binder = _data.BaseBinder ?? this;
        var foundError = false;

        var symbolKind = symbol is FunctionSymbol ? "Function" : "Class";
        var parameters = (symbol as IParameterizedSymbol)?.Parameters
            ?? throw new Exception($"Could not get the parameters from the symbol '{symbol}'.");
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
                var additionArgumentLocation = new TextLocation(_data.Tree, additionArgumentSpan);

                binder.Diagnostics.ReportIncorrectArgumentCount(additionArgumentLocation, symbolKind, symbol.Name,
                    parameters.Length, argumentSets.Length);
            }

            foundError = true;
        }

        var count = Math.Min(argumentSets.Length, parameters.Length);
        var boundArguments = ImmutableArray.CreateBuilder<BoundExpression>();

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
                binder.Diagnostics.ReportIncorrectArgumentType(location, parameter.Name, parameter.Type, argument.Type);

                incorrectType = true;
                foundError = true;
            }

            argument = incorrectType
                ? argument
                : binder.BindConversion(argumentSets[i].ArgumentExpression, argument, parameter.Type);
            boundArguments.Add(argument);
        }

        return !foundError ? boundArguments.ToImmutableArray() : null;
    }
}
