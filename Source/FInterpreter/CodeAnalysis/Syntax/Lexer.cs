using System.Text;
using FInterpreter.CodeAnalysis.Diagnostics;
using FInterpreter.CodeAnalysis.Symbols;
using FInterpreter.CodeAnalysis.Text;

namespace FInterpreter.CodeAnalysis.Syntax;

/// <summary>
/// Lexical analyzer for Flintstone source text.
/// </summary>
internal sealed class Lexer(SourceText text)
{
    private readonly SourceText _text = text;
    private int _start;
    private int _position;
    private SyntaxKind _kind;
    private object? _value;

    private char Current => Peek(0);
    private char Lookahead => Peek(1);

    /// <summary>
    /// Gets the diagnostic bag containing lexer errors and warnings.
    /// </summary>
    public DiagnosticBag Diagnostics { get; } = new();

    /// <summary>
    /// Peeks a character at the specified offset from the current position.
    /// </summary>
    private char Peek(int offset)
    {
        int index = _position + offset;
        return index >= _text.Length ? '\0' : _text[index];
    }

    /// <summary>
    /// Advances the position by the specified offset and returns the previous position.
    /// </summary>
    private int Next(int offset = 1)
    {
        int current = _position;
        _position += offset;
        return current;
    }

    /// <summary>
    /// Lexes the next token from the source text.
    /// </summary>
    /// <returns>
    /// The next <see cref="SyntaxToken"/> found in the source text.
    /// </returns>
    public SyntaxToken Lex()
    {
        _start = _position;
        _kind = SyntaxKind.BadToken;
        _value = null;

        ReadToken();

        var text = SyntaxFacts.GetText(_kind);
        if (_kind is SyntaxKind.EndOfFileToken)
            text ??= "";
        else
            text ??= (_text.ToString(_start, _position - _start));

        return new SyntaxToken(_text, _kind, _start, text, _value);
    }

    /// <summary>
    /// Reads the next token from the source text and sets kind/value.
    /// </summary>
    private void ReadToken()
    {
        // Number, whitespace, identifier/keyword or string
        if (char.IsDigit(Current) || (Current == '.' && char.IsDigit(Lookahead)))
        {
            ReadNumber();
            return;
        }
        if (char.IsWhiteSpace(Current))
        {
            ReadWhitespace();
            return;
        }
        if (char.IsLetter(Current))
        {
            ReadIdentifierOrKeyword();
            return;
        }
        if (Current == '"')
        {
            ReadString();
            return;
        }

        // Multi-character tokens
        if (Lookahead != '\0')
        {
            foreach (var token in SyntaxFacts.MultiCharTokens)
            {
                if (token.Key[0] == Current && token.Key[1] == Lookahead)
                {
                    _kind = token.Value;
                    Next(2);
                    return;
                }
            }
        }

        // Single-character tokens
        if (SyntaxFacts.SingleCharTokens.TryGetValue(Current, out var singleCharKind))
        {
            _kind = singleCharKind;
            Next();
            return;
        }

        // Bad token
        var location = new TextLocation(_text, _position, 1);
        Diagnostics.ReportBadCharacter(location, Current);
        Next();
    }

    /// <summary>
    /// Reads a sequence of whitespace characters.
    /// </summary>
    private void ReadWhitespace()
    {
        while (char.IsWhiteSpace(Current))
            Next();

        _kind = SyntaxKind.WhitespaceToken;
    }

    /// <summary>
    /// Reads a number token (integer or double).
    /// </summary>
    private void ReadNumber()
    {
        var isDouble = false;

        LoopDigits();
        if (Current.Equals('.'))
        {
            Next();
            LoopDigits();

            isDouble = true;
        }

        var length = _position - _start;
        var text = _text.ToString(_start, length);

        TextLocation location = new(_text, _start, length);
        if (!isDouble)
        {
            if (!int.TryParse(text, out var value))
            {
                Diagnostics.ReportInvalidValue(location, text, BuiltInTypes.Int.Name);
            }
            else
            {
                _kind = SyntaxKind.IntegerToken;
                _value = value;
            }
        }
        else
        {
            if (text.EndsWith('.') || !double.TryParse(text, out var value))
            {
                Diagnostics.ReportInvalidValue(location, text, BuiltInTypes.Double.Name);
            }
            else
            {
                _kind = SyntaxKind.DoubleToken;
                _value = value;
            }
        }

        void LoopDigits()
        {
            while (char.IsDigit(Current))
                Next();
        }
    }

    /// <summary>
    /// Reads an identifier or keyword token.
    /// </summary>
    private void ReadIdentifierOrKeyword()
    {
        while (char.IsLetterOrDigit(Current) || Current == '_')
            Next();

        var length = _position - _start;
        var text = _text.ToString(_start, length);

        if (SyntaxFacts.Keywords.TryGetValue(text, out var kind))
            _kind = kind;
        else
            _kind = SyntaxKind.IdentifierToken;

        _value = text;
    }

    /// <summary>
    /// Reads a string token, handling escape sequences.
    /// </summary>
    private void ReadString()
    {
        Next();
        var stringBuilder = new StringBuilder();

        var done = false;
        while (!done)
        {
            switch (Current)
            {
                case '\0':
                case '\r':
                case '\n':
                    Diagnostics.ReportUnterminatedString(new TextLocation(_text, _start, 1));
                    done = true;
                    break;
                case '"':
                    Next();
                    done = true;
                    break;
                case '\\':
                    Next();
                    stringBuilder.Append(ParseEscapeSequence());
                    break;
                default:
                    stringBuilder.Append(Current);
                    Next();
                    break;
            }
        }

        _kind = SyntaxKind.StringToken;
        _value = stringBuilder.ToString();
    }

    /// <summary>
    /// Parses a string escape sequence.
    /// </summary>
    private char ParseEscapeSequence()
    {
        return Current switch
        {
            'n' => NextAndReturn('\n'),
            'r' => NextAndReturn('\r'),
            't' => NextAndReturn('\t'),
            '\\' => NextAndReturn('\\'),
            '"' => NextAndReturn('\"'),
            '0' => NextAndReturn('\0'),
            _ => UnknownEscape()
        };

        char NextAndReturn(char c)
        {
            Next();
            return c;
        }

        char UnknownEscape()
        {
            // Unknown escape, treat as literal
            var c = Current != '\0' ? Current : '\\';
            Next();
            return c;
        }
    }
}