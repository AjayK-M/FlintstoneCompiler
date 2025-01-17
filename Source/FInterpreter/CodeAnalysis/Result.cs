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
    internal Result(FileManager fileManager, BoundProgram program, Evaluator? evaluator,
        ImmutableArray<Diagnostic> diagnostics)
    {
        FileManager = fileManager;
        Program = program;
        Evaluator = evaluator;
        Diagnostics = diagnostics;
    }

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

    public void EmitSyntaxTree(TextWriter? treeWriter)
    {
        if (treeWriter == null)
        {
            return;
        }

        Tree.Root.WriteTo(treeWriter);
    }

    public void EmitProgramTree(TextWriter? treeWriter)
    {
        if (treeWriter == null)
        {
            return;
        }

        Root.Statement.WriteTo(treeWriter);
        treeWriter.WriteLine();

        foreach (var classComponent in Root.ClassComponents.Select(x => x.Value))
        {
            WriteClass(classComponent.Class, classComponent.Root, treeWriter);
        }

        foreach (var functionComponent in Root.FunctionComponents.Select(x => x.Value))
        {
            WriteFunction(functionComponent.Function, functionComponent.Statement, treeWriter);
            treeWriter.WriteLine();
        }
    }

    public void EmitProgramTree(TextWriter? treeWriter, string symbolName)
    {
        if (treeWriter == null || string.IsNullOrEmpty(symbolName))
        {
            return;
        }

        bool dumped = false;

        var program = Program;
        while (program != null)
        {
            var classComponents = program.Root.ClassComponents;
            var functionComponents = program.Root.FunctionComponents;

            if (classComponents.TryGetValue(symbolName, out var classComponent))
            {
                WriteClass(classComponent.Class, classComponent.Root, treeWriter);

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

            program = program.Parent;
        }

        if (!dumped)
        {
            Console.WriteLine($"Could find function or class with the name: {symbolName}.");
            Console.WriteLine();
        }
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
        indentedTextWriter.WriteLine();
        indentedTextWriter.Indent++;
        root.Statement.WriteTo(indentedTextWriter);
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