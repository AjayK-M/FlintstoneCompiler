using System.CodeDom.Compiler;
using System.Collections.Immutable;
using FInterpreter.CodeAnalysis.Binding;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Evaluating;
using FInterpreter.CodeAnalysis.Files;
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Scoping;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis;

public sealed class Result
{
    internal Result(Result? parent, FileManager fileManager, BoundProgram program, Evaluator? evaluator,
        ImmutableArray<Diagnostic> diagnostics)
    {
        Parent = parent;
        FileManager = fileManager;
        Program = program;
        Evaluator = evaluator;
        Diagnostics = diagnostics;
    }

    internal Result? Parent { get; }
    internal FileManager FileManager { get; }
    internal BoundProgram Program { get; }
    internal Evaluator? Evaluator { get; }
    public ImmutableArray<Diagnostic> Diagnostics { get; }

    public SyntaxTree Tree => Program.Tree;
    internal SourceText Text => Tree.Text;
    internal Scope Scope => Program.Scope;
    internal BoundRootComponent Root => Program.Root;

    public IEnumerable<Symbol> ListSymbols()
    {
        var symbols = new List<Symbol>(Scope.Symbols.Values);
        symbols?.RemoveAll(BuiltInFunctions.GetAll().Contains);

        return symbols ?? ([]);
    }

    internal void EmitSyntaxTree(TextWriter? treeWriter)
    {
        if (treeWriter == null)
        {
            return;
        }

        Tree.Root.WriteTo(treeWriter);
    }

    internal void EmitProgramTree(TextWriter? treeWriter)
    {
        if (treeWriter == null)
        {
            return;
        }

        foreach (var importComponent in Root.ImportComponents.Select(x => x.Value))
        {
            importComponent.ImportVariable.WriteTo(treeWriter);
            treeWriter.WriteLine();
        }
        if (!Root.ImportComponents.IsEmpty)
        {
            treeWriter.WriteLine();
        }

        foreach (var propertyComponent in Root.PropertyComponents.Select(x => x.Value))
        {
            WriteProperty(treeWriter, propertyComponent);
            treeWriter.WriteLine();
        }
        if (!Root.PropertyComponents.IsEmpty)
        {
            treeWriter.WriteLine();
        }

        Root.Statement.WriteTo(treeWriter);
        treeWriter.WriteLine();

        foreach (var functionComponent in Root.FunctionComponents.Select(x => x.Value))
        {
            WriteFunction(functionComponent.Function, functionComponent.Statement, treeWriter);
            treeWriter.WriteLine();
        }

        foreach (var classComponent in Root.ClassComponents.Select(x => x.Value))
        {
            WriteClass(classComponent.Class, classComponent.Root, treeWriter);
        }
    }

    internal void EmitProgramTree(TextWriter? treeWriter, string symbolName)
    {
        if (treeWriter == null || string.IsNullOrEmpty(symbolName))
        {
            return;
        }

        bool dumped = false;

        var program = Program;
        while (program != null)
        {
            var importComponents = program.Root.ImportComponents;
            var propertyComponents = program.Root.PropertyComponents;
            var functionComponents = program.Root.FunctionComponents;
            var classComponents = program.Root.ClassComponents;

            if (importComponents.TryGetValue(symbolName, out var importComponent))
            {
                importComponent.ImportVariable.WriteTo(treeWriter);
                treeWriter.WriteLine();
                treeWriter.WriteLine();

                dumped = true;
                break;
            }
            else if (propertyComponents.TryGetValue(symbolName, out var propertyComponent))
            {
                WriteProperty(treeWriter, propertyComponent);
                treeWriter.WriteLine();
                treeWriter.WriteLine();

                dumped = true;
                break;
            }
            else if (functionComponents.TryGetValue(symbolName, out var functionComponent))
            {
                WriteFunction(functionComponent.Function, functionComponent.Statement, treeWriter);
                treeWriter.WriteLine();

                dumped = true;
                break;
            }
            else if (classComponents.TryGetValue(symbolName, out var classComponent))
            {
                WriteClass(classComponent.Class, classComponent.Root, treeWriter);

                dumped = true;
                break;
            }

            program = program.Parent;
        }

        if (!dumped)
        {
            Console.WriteLine($"Could not find property, function or class with the name: {symbolName}.");
            Console.WriteLine();
        }
    }

    private static void WriteProperty(TextWriter treeWriter, BoundPropertyComponent propertyComponent)
    {
        propertyComponent.Property.WriteTo(treeWriter);
        treeWriter.WriteSpace();
        treeWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.EqualsToken));
        treeWriter.WriteSpace();
        propertyComponent.SourceExpression.WriteTo(treeWriter);
    }

    private static void WriteFunction(FunctionSymbol function, BoundBlockStatement statement, TextWriter textWriter)
    {
        function.WriteTo(textWriter);
        textWriter.WriteLine();
        statement.WriteTo(textWriter);
    }

    private static void WriteClass(ClassSymbol @class, BoundRootComponent root, TextWriter textWriter)
    {
        var indentedTextWriter = new IndentedTextWriter(textWriter);

        @class.WriteTo(indentedTextWriter);
        indentedTextWriter.WriteLine();
        indentedTextWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.OpenParenthesisToken));
        indentedTextWriter.Indent++;

        root.ImportComponents.ForEach(ImportComponentPair =>
        {
            indentedTextWriter.WriteLine();
            var importVariableName = ImportComponentPair.Key;
            var importComponent = ImportComponentPair.Value;

            importComponent.ImportVariable.WriteTo(textWriter);
        });

        root.PropertyComponents.ForEach(propertyComponentPair =>
        {
            indentedTextWriter.WriteLine();
            var propertyName = propertyComponentPair.Key;
            var propertyComponent = propertyComponentPair.Value;

            WriteProperty(indentedTextWriter, propertyComponent);
        });

        indentedTextWriter.WriteLine();
        indentedTextWriter.WriteLine();
        root.Statement.WriteTo(indentedTextWriter);
        
        root.ClassComponents.ForEach(classComponentPair =>
        {
            indentedTextWriter.WriteLine();
            var className = classComponentPair.Key;
            var classComponent = classComponentPair.Value;

            WriteClass(classComponent.Class, classComponent.Root, indentedTextWriter);
        });

        root.FunctionComponents.ForEach(functionComponentPair =>
        {
            indentedTextWriter.WriteLine();
            var functionName = functionComponentPair.Key;
            var functionComponent = functionComponentPair.Value;

            WriteFunction(functionComponent.Function, functionComponent.Statement, indentedTextWriter);
        });
        indentedTextWriter.Indent--;
        indentedTextWriter.WritePunctuation(SyntaxFacts.GetText(SyntaxKind.CloseParenthesisToken));
        indentedTextWriter.WriteLine();
        indentedTextWriter.WriteLine();
    }

    internal object? TriggerFunction(string functionName, BoundExpression[] arguments, Evaluator? classEvaluator = null)
    {
        if (classEvaluator == null)
        {
            FunctionSymbol? function = null;

            var program = Program;
            while (program != null)
            {
                var functionComponents = program.Root.FunctionComponents;
                if (functionComponents.TryGetValue(functionName, out var functionComponent))
                {
                    function = functionComponent.Function;
                    break;
                }

                program = program.Parent;
            }

            if (function != null)
            {
                Evaluator? evaluator = classEvaluator ?? Evaluator;
                if (evaluator != null)
                {
                    var callExpression = new BoundCallExpression(function, null, [.. arguments], []);
                    return evaluator.EvaluateCallExpression(callExpression);
                }
            }
        }

        return null;
    }
}