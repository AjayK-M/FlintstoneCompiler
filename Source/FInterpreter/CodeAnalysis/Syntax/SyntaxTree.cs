using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

public sealed partial class SyntaxTree
{
    private delegate void ParseHandler(SourceText text, bool isScript, out SyntaxTreeData treeData);

    private SyntaxTree(SourceText text, bool isScript, ParseHandler handler)
    {
        Text = text;
        IsScript = isScript;

        handler(Text, IsScript, out var treeData);

        Root = treeData.Root;
        Diagnostics = treeData.Diagnostics;
    }

    internal SourceText Text { get; }
    internal SyntaxRootComponent Root { get; }
    internal DiagnosticBag Diagnostics { get; }

    public bool IsScript { get; }

    internal static IEnumerable<SyntaxToken> ParseTokens(string text)
    {
        var tokens = new List<SyntaxToken>();

        var sourceText = SourceText.From(text, path: Constants.root);
        _ = new SyntaxTree(sourceText, isScript: true, ParseToken);

        return tokens;

        void ParseToken(SourceText text, bool IsScript, out SyntaxTreeData treeData)
        {
            var root = new SyntaxRootComponent(text, []);

            var lexer = new Lexer(text);
            while (true)
            {
                var token = lexer.Lex();
                if (token.Kind == SyntaxKind.EndOfFileToken)
                {
                    break;
                }

                tokens.Add(token);
            }

            var diagnostics = new DiagnosticBag();
            diagnostics.AddRange(lexer.Diagnostics);

            treeData = (root, diagnostics);
        }
    }

    public static IEnumerable<(string, TokenKind)> ListTokens(string text)
    {
        List<(string, TokenKind)> tokens = [];

        var syntaxTokens = ParseTokens(text);
        foreach (var syntaxToken in syntaxTokens)
        {
            string tokenText = syntaxToken.Text ?? "";
            var kind = syntaxToken.Kind;

            switch (kind)
            {
                case SyntaxKind.IntegerToken:
                case SyntaxKind.DoubleToken:
                    tokens.Add((tokenText, TokenKind.Number));
                    break;
                case SyntaxKind.StringToken:
                    tokens.Add((tokenText, TokenKind.String));
                    break;
                case SyntaxKind.IdentifierToken:
                    tokens.Add((tokenText, TokenKind.Identifier));
                    break;
                case SyntaxKind.EndOfLineToken:
                    tokens.Add((Constants.SemiColon, TokenKind.EndOfLine));
                    break;
                default:
                    if (SyntaxFacts.IsOperator(kind))
                    {
                        tokens.Add((tokenText, TokenKind.Operator));
                    }
                    else if (SyntaxFacts.IsBracket(kind))
                    {
                        tokens.Add((tokenText, TokenKind.Block));
                    }
                    else if (SyntaxFacts.IsKeyword(kind))
                    {
                        tokens.Add((tokenText, TokenKind.Keyword));
                    }
                    else
                    {
                        tokens.Add((tokenText, TokenKind.Unknown));
                    }

                    break;
            }
        }

        return tokens;
    }

    private static SyntaxTree Parse(SourceText sourceText, bool isScript)
    {
        return new SyntaxTree(sourceText, isScript, Parse);

        static void Parse(SourceText text, bool isScript, out SyntaxTreeData treeData)
        {
            var parser = new Parser(text, isScript);
            var root = parser.Parse();

            var diagnostics = new DiagnosticBag();
            diagnostics.AddRange(parser.Diagnostics);

            treeData = (root, diagnostics);
        }
    }

    public static SyntaxTree Load(string path, bool isScript)
    {
        var text = File.ReadAllText(path);
        var sourceText = SourceText.From(text, path);

        return Parse(sourceText, isScript);
    }

    public static SyntaxTree Parse(string text)
    {
        var sourceText = SourceText.From(text, path: Constants.root);
        return Parse(sourceText, isScript: true);
    }

    public override string ToString()
    {
        return Text.ToString();
    }
}