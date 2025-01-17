using FInterpreter.CodeAnalysis;
using FInterpreter.CodeAnalysis.IO;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Syntax;

namespace FRunner;

internal sealed class FlintstoneREPL : REPL
{
    private static bool _loadingSubmissions;

    private bool _showTree = false;
    private bool _showProgram = false;

    public FlintstoneREPL()
    {
        LoadSubmissions();
    }

    protected override void Reset()
    {
        Interpreter.Reset();
        ClearSubmissions();
    }

    protected override void RenderLine(string line)
    {
        var tokens = SyntaxTree.ListTokens(line);
        foreach (var token in tokens)
        {
            Console.ForegroundColor = token.Item2 switch
            {
                TokenKind.Number => ConsoleColor.DarkCyan,
                TokenKind.Operator => ConsoleColor.DarkGray,
                TokenKind.Keyword => ConsoleColor.DarkYellow,
                TokenKind.String => ConsoleColor.Blue,
                TokenKind.Identifier => ConsoleColor.Red,
                TokenKind.Block => ConsoleColor.DarkGray,
                TokenKind.EndOfLine => ConsoleColor.White,
                _ => ConsoleColor.White,
            };
            Console.Write(token.Item1);
            Console.ResetColor();
        }
    }

    protected override void Evaluate(string text)
    {
        Parse(text);
    }

    [MetaCommand("showTree", "Shows the parse tree")]
    internal void EvaluateShowTree()
    {
        _showTree = !_showTree;
        Console.WriteLine(_showTree ? "Showing parse trees." : "Not showing parse tress.");
        Console.WriteLine();
    }

    [MetaCommand("showProgram", "Shows the bound tree")]
    internal void EvaluateShowProgram()
    {
        _showProgram = !_showProgram;
        Console.WriteLine(_showProgram ? "Showing program tree." : "Not showing program tree.");
        Console.WriteLine();
    }

    [MetaCommand("execute", "Executes the code file and displays the result")]
    internal static void EvaluateExecute(string path)
    {
        var fullPath = Path.GetFullPath(path);
        if (!File.Exists(path))
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"Could not access the file at {fullPath}. Please check the input.");
            Console.WriteLine();
            Console.ResetColor();
            return;
        }
        Execute(fullPath);
    }

    [MetaCommand("ls", "Lists all the symbols in scope")]
    internal static void EvaluateLS()
    {
        var symbols = Interpreter.ListSymbols().OrderBy(static s => s.Kind);

        if (!symbols.Any())
        {
            Console.WriteLine("No defined symbols.");
            Console.WriteLine();
            return;
        }

        var maxNameLength = symbols.Max(static s => s.Name.Length);
        foreach (Symbol symbol in symbols)
        {
            symbol.WriteTo(Console.Out);
            Console.WriteLine();
        }

        Console.WriteLine();
    }

    [MetaCommand("dump", "Dumps the program tree for the given function or class")]
    internal static void EvaluateDump(string name)
    {
        Interpreter.EmitProgramTree(Console.Out, name);
    }

    private void Parse(string text)
    {
        var tree = SyntaxTree.Parse(text);
        Interpret(tree, _showTree, _showProgram);
    }

    private void Load(string path)
    {
        var tree = SyntaxTree.Load(path);
        Interpret(tree, showTree: false, showProgram: false);
    }

    private static void Execute(string path)
    {
        var tree = SyntaxTree.Load(path);
        Interpret(tree, showTree: false, showProgram: false, loadSymbols: false);
    }

    private static void Interpret(SyntaxTree tree, bool showTree, bool showProgram, bool loadSymbols = true)
    {
        var result = Interpreter.Interpret(tree, loadSymbols);
        if (result?.Diagnostics.Any() ?? false)
        {
            Console.Out.WriteDiagnostics(result);
        }
        else
        {
            if (loadSymbols)
            {
                SaveSubmission(tree);

                if (showTree)
                {
                    Interpreter.EmitSyntaxTree(Console.Out);
                }

                if (showProgram)
                {
                    Interpreter.EmitProgramTree(Console.Out);
                }
            }
        }
    }

    private static string GetSubmissionDirectory()
    {
        var localAppData = Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData);
        var submissionsFolder = Path.Combine(localAppData, "Flintstone", "Submissions");
        return submissionsFolder;
    }

    private static void SaveSubmission(SyntaxTree tree)
    {
        if (_loadingSubmissions)
        {
            return;
        }

        string submissionsFolder = GetSubmissionDirectory();
        Directory.CreateDirectory(submissionsFolder);
        var count = Directory.GetFiles(submissionsFolder).Length;
        var name = $"submission{count:0000}";
        var fileName = Path.Combine(submissionsFolder, name);
        File.WriteAllText(fileName, tree.ToString());
    }

    private void LoadSubmissions()
    {
        _loadingSubmissions = true;

        string submissionsFolder = GetSubmissionDirectory();

        int count = 0;
        if (Directory.Exists(submissionsFolder))
        {
            var files = Directory.GetFiles(submissionsFolder);
            files.ForEach(Load);

            count = files.Length;
        }

        _loadingSubmissions = false;

        Console.Clear();
        Console.ForegroundColor = ConsoleColor.DarkGreen;
        Console.WriteLine($"Loaded {count} submission(s).");
        Console.ResetColor();
        Console.WriteLine();
    }

    private static void ClearSubmissions()
    {
        string submissionsFolder = GetSubmissionDirectory();
        if (Directory.Exists(submissionsFolder))
        {
            Directory.GetFiles(submissionsFolder).ForEach(File.Delete);
        }
    }
}