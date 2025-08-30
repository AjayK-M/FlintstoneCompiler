using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

/// <summary>
/// Represents a parsed syntax tree for Flintstone source code.
/// Provides methods for parsing, tokenizing, and analyzing source text.
/// </summary>
public sealed partial class SyntaxTree
{
    /// <summary>
    /// Delegate for handling parsing of source text into syntax tree data.
    /// </summary>
    /// <param name="text">The source text to parse.</param>
    /// <param name="treeData">The resulting syntax tree data.</param>
    private delegate void ParseHandler(SourceText text, out SyntaxTreeData treeData);

    /// <summary>
    /// Initializes a new instance of the <see cref="SyntaxTree"/> class.
    /// </summary>
    /// <param name="text">The source text to parse.</param>
    /// <param name="isScript">Indicates whether the source is a script.</param>
    /// <param name="handler">The parse handler delegate.</param>
    private SyntaxTree(SourceText text, bool isScript, ParseHandler handler)
    {
        Text = text;
        IsScript = isScript;

        handler(Text, out var treeData);

        Root = treeData.Root;
        Diagnostics = treeData.Diagnostics;
    }

    /// <summary>
    /// Gets the source text associated with this syntax tree.
    /// </summary>
    internal SourceText Text { get; }

    /// <summary>
    /// Gets the root component of the syntax tree.
    /// </summary>
    internal SyntaxRootComponent Root { get; }

    /// <summary>
    /// Gets the diagnostics collected during parsing.
    /// </summary>
    internal DiagnosticBag Diagnostics { get; }

    /// <summary>
    /// Gets a value indicating whether this syntax tree represents a script.
    /// </summary>
    public bool IsScript { get; }

    /// <summary>
    /// Parses the specified text and returns an enumerable of syntax tokens.
    /// </summary>
    /// <param name="text">The source text to tokenize.</param>
    /// <returns>An enumerable of <see cref="SyntaxToken"/>.</returns>
    internal static IEnumerable<SyntaxToken> ParseTokens(string text)
    {
        var tokens = new List<SyntaxToken>();

        var sourceText = SourceText.From(text, path: Constants.root);
        _ = new SyntaxTree(sourceText, isScript: true, ParseToken);

        return tokens;

        /// <summary>
        /// Tokenizes the source text and populates the tokens list.
        /// </summary>
        void ParseToken(SourceText text, out SyntaxTreeData treeData)
        {
            var root = new SyntaxRootComponent(text, []);

            var lexer = new Lexer(text);
            while (true)
            {
                var token = lexer.Lex();
                if (token.Kind == SyntaxKind.EndOfFileToken)
                    break;

                tokens.Add(token);
            }

            var diagnostics = new DiagnosticBag();
            diagnostics.AddRange(lexer.Diagnostics);

            treeData = (root, diagnostics);
        }
    }

    /// <summary>
    /// Lists tokens from the specified text, mapping each to its <see cref="TokenKind"/>.
    /// </summary>
    /// <param name="text">The source text to analyze.</param>
    /// <returns>An enumerable of tuples containing token text and kind.</returns>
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
                        tokens.Add((tokenText, TokenKind.Operator));
                    else if (SyntaxFacts.IsBracket(kind))
                        tokens.Add((tokenText, TokenKind.Block));
                    else if (SyntaxFacts.IsKeyword(kind))
                        tokens.Add((tokenText, TokenKind.Keyword));
                    else
                        tokens.Add((tokenText, TokenKind.Unknown));
                    break;
            }
        }

        return tokens;
    }

    /// <summary>
    /// Parses the specified <see cref="SourceText"/> and returns a <see cref="SyntaxTree"/>.
    /// </summary>
    /// <param name="sourceText">The source text to parse.</param>
    /// <param name="isScript">Indicates whether the source is a script.</param>
    /// <returns>The parsed <see cref="SyntaxTree"/>.</returns>
    private static SyntaxTree Parse(SourceText sourceText, bool isScript)
    {
        return new SyntaxTree(sourceText, isScript, Parse);

        /// <summary>
        /// Parses the source text into a syntax tree and diagnostics.
        /// </summary>
        static void Parse(SourceText text, out SyntaxTreeData treeData)
        {
            var parser = new Parser(text);
            var root = parser.Parse();

            var diagnostics = new DiagnosticBag();
            diagnostics.AddRange(parser.Diagnostics);

            treeData = (root, diagnostics);
        }
    }

    /// <summary>
    /// Parses the specified text and returns a <see cref="SyntaxTree"/>.
    /// </summary>
    /// <param name="text">The source text to parse.</param>
    /// <returns>The parsed <see cref="SyntaxTree"/>.</returns>
    public static SyntaxTree Parse(string text)
    {
        var sourceText = SourceText.From(text, path: Constants.root);
        return Parse(sourceText, isScript: true);
    }

    /// <summary>
    /// Executes parsing for the file at the specified path and returns a <see cref="SyntaxTree"/>.
    /// </summary>
    /// <param name="path">The path to the source file.</param>
    /// <returns>The parsed <see cref="SyntaxTree"/>.</returns>
    public static SyntaxTree Execute(string path)
    {
        var text = File.ReadAllText(path);
        var sourceText = SourceText.From(text, path);

        return Parse(sourceText, isScript: false);
    }

    /// <summary>
    /// Returns the string representation of the source text.
    /// </summary>
    /// <returns>The source text as a string.</returns>
    public override string ToString()
    {
        return Text.ToString();
    }
}