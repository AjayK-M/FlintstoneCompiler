using System.Collections.ObjectModel;
using System.Collections.Specialized;
using System.Reflection;
using System.Text;
using FInterpreter.CodeAnalysis.IO;

namespace FRunner;

internal abstract class REPL
{
    private readonly List<MetaCommand> _metaCommands = [];

    protected REPL()
    {
        InitializeMetaCommands();
    }

    private void InitializeMetaCommands()
    {
        var methods = GetType().GetMethods(BindingFlags.NonPublic
                                           | BindingFlags.Static
                                           | BindingFlags.Instance
                                           | BindingFlags.FlattenHierarchy);
        foreach (var method in methods)
        {
            var attribute = method.GetCustomAttribute<MetaCommandAttribute>();
            if (attribute != null)
            {
                var metaCommand = new MetaCommand(attribute.Name, attribute.Description, method);
                _metaCommands.Add(metaCommand);
            }
        }
    }

    public void Run()
    {
        var IO = new IO(RenderLine);

        while (true)
        {
            IO.Reset();

            var text = IO.ReadText();
            if (string.IsNullOrWhiteSpace(text))
            {
                return;
            }

            Console.WriteLine();

            if (text.StartsWith('#'))
            {
                EvaluateMetaCommand(text.Trim());
            }
            else
            {
                Evaluate(text);
            }
        }
    }

    private sealed class View
    {
        private readonly Action<string> _lineRenderer;
        private readonly ObservableCollection<string> _document;

        private readonly int _cursorTop;
        private int _lineCount;
        private int _currentLine;
        private int _currentCharacter;

        public View(Action<string> lineRenderer, ObservableCollection<string> document)
        {
            _lineRenderer = lineRenderer;
            _document = document;
            _document.Add("");
            _document.CollectionChanged += SubmissionDocumentChanged;

            _cursorTop = Console.CursorTop;

            Render();
        }

        private void SubmissionDocumentChanged(object? sender, NotifyCollectionChangedEventArgs e)
        {
            var startIndex = 0;
            if (e.Action == NotifyCollectionChangedAction.Add
                || e.Action == NotifyCollectionChangedAction.Replace)
            {
                startIndex = e.NewStartingIndex;
            }
            else if (e.Action == NotifyCollectionChangedAction.Remove)
            {
                startIndex = e.OldStartingIndex;
            }

            Render(startIndex);
        }

        private void Render(int startIndex = 0)
        {
            Console.CursorVisible = false;

            var lineCount = startIndex;
            for (var i = startIndex; i < _document.Count; i++)
            {
                var line = _document[i];
                Console.SetCursorPosition(0, _cursorTop + lineCount);
                Console.ForegroundColor = ConsoleColor.Magenta;

                if (lineCount == 0)
                {
                    Console.Write("» ");
                }
                else
                {
                    Console.Write("· ");
                }
                Console.ResetColor();

                _lineRenderer(line);

                Console.Write(new string(' ', Console.WindowWidth - line.Length - 1));

                lineCount++;
            }

            var numberOfBlankLines = _lineCount - lineCount;
            if (numberOfBlankLines > 0)
            {
                Console.CursorLeft = 0;
                var blankLine = new string(' ', Console.WindowWidth);

                while (numberOfBlankLines > 0)
                {
                    Console.Write(blankLine);
                    numberOfBlankLines--;
                }
            }

            _lineCount = lineCount;

            UpdateCursorPosition();
            Console.CursorVisible = true;
        }

        private void UpdateCursorPosition()
        {
            Console.CursorTop = _cursorTop + _currentLine;
            Console.CursorLeft = 2 + _currentCharacter;
        }

        public int CurrentLine
        {
            get => _currentLine;
            set
            {
                if (_currentLine != value)
                {
                    _currentLine = value;
                    UpdateCursorPosition();
                }
            }
        }

        public int CurrentCharacter
        {
            get => _currentCharacter;
            set
            {
                if (_currentCharacter != value)
                {
                    _currentCharacter = value;
                    UpdateCursorPosition();
                }
            }
        }
    }

    private sealed class IO
    {
        private readonly Action<string> _lineRenderer;

        private ObservableCollection<string> _document = [];
        private View _view;
        private bool _pushDocument = false;

        private readonly List<List<string>> _history = [];
        private int _historyIndex = 0;

        public IO(Action<string> lineRenderer)
        {
            _lineRenderer = lineRenderer;
            _document = [];

            _view = new View(_lineRenderer, _document);

            _history.Add([.. _document]);
        }

        private int CurrentLine
        {
            get => _view.CurrentLine;
            set => _view.CurrentLine = value;
        }

        private int CurrentCharacter
        {
            get => _view.CurrentCharacter;
            set => _view.CurrentCharacter = value;
        }

        public void Reset()
        {
            _document = [];
            _view = new View(_lineRenderer, _document);

            _historyIndex = 0;
        }

        public string ReadText()
        {
            _pushDocument = false;
            while (!_pushDocument)
            {
                var key = Console.ReadKey(true);
                HandleKey(key);
            }

            _history.Add([.. _document]);
            return string.Join(Environment.NewLine, _document);
        }

        private void HandleKey(ConsoleKeyInfo key)
        {
            if (key.Modifiers == default)
            {
                switch (key.Key)
                {
                    case ConsoleKey.Enter:
                        HandleEnter();
                        break;
                    case ConsoleKey.LeftArrow:
                        HandleLeftArrow();
                        break;
                    case ConsoleKey.UpArrow:
                        HandleUpArrow();
                        break;
                    case ConsoleKey.RightArrow:
                        HandleRightArrow();
                        break;
                    case ConsoleKey.DownArrow:
                        HandleDownArrow();
                        break;
                    case ConsoleKey.Home:
                        HandleHome();
                        break;
                    case ConsoleKey.End:
                        HandleEnd();
                        break;
                    case ConsoleKey.Backspace:
                        HandleBackspace();
                        break;
                    case ConsoleKey.Delete:
                        HandleDelete();
                        break;
                    case ConsoleKey.Escape:
                        HandleEscape();
                        break;
                    case ConsoleKey.Tab:
                        HandleTab();
                        break;
                    case ConsoleKey.PageUp:
                        HandlePageUp();
                        break;
                    case ConsoleKey.PageDown:
                        HandlePageDown();
                        break;
                }
            }
            else if (key.Modifiers == ConsoleModifiers.Shift)
            {
                switch (key.Key)
                {
                    case ConsoleKey.Enter:
                        HandleShiftEnter();
                        break;
                }
            }

            if (key.KeyChar >= ' ' && (key.KeyChar <= 126 || key.KeyChar >= 160))
            {
                HandleTyping(key.KeyChar.ToString());
            }
        }

        private void HandleEnter()
        {
            string prefix = _document[CurrentLine][..CurrentCharacter];
            string suffix = _document[CurrentLine][CurrentCharacter..];

            _document.Insert(CurrentLine, "");
            _document[CurrentLine] = prefix;
            _document[CurrentLine + 1] = suffix;

            CurrentCharacter = 0;
            CurrentLine++;
        }

        private void HandleShiftEnter()
        {
            CurrentCharacter = 0;
            CurrentLine = _document.Count;

            _pushDocument = true;
        }

        private void HandleLeftArrow()
        {
            if (CurrentCharacter > 0)
            {
                CurrentCharacter--;
            }
        }

        private void HandleUpArrow()
        {
            if (CurrentLine > 0)
            {
                if (_document[CurrentLine - 1].Length < CurrentCharacter)
                {
                    CurrentCharacter = _document[CurrentLine - 1].Length;
                }

                CurrentLine--;
            }
        }

        private void HandleRightArrow()
        {
            if (CurrentCharacter < _document[CurrentLine].Length)
            {
                CurrentCharacter++;
            }
        }

        private void HandleDownArrow()
        {
            if (CurrentLine < _document.Count - 1)
            {
                if (_document[CurrentLine + 1].Length < CurrentCharacter)
                {
                    CurrentCharacter = _document[CurrentLine + 1].Length;
                }

                CurrentLine++;
            }
        }

        private void HandleHome()
        {
            CurrentCharacter = 0;
        }

        private void HandleEnd()
        {
            CurrentCharacter = _document[CurrentLine].Length;
        }

        private void HandleBackspace()
        {
            if (CurrentCharacter > 0)
            {
                CurrentCharacter--;
                _document[CurrentLine] = _document[CurrentLine].Remove(CurrentCharacter, 1);
            }
            else if (CurrentLine > 0)
            {
                var suffix = _document[CurrentLine];
                _document[CurrentLine - 1] += suffix;

                _document.RemoveAt(CurrentLine);

                CurrentLine--;
                CurrentCharacter = _document[CurrentLine].Length - suffix.Length;
            }
        }

        private void HandleDelete()
        {
            if (CurrentCharacter < _document[CurrentLine].Length)
            {
                _document[CurrentLine] = _document[CurrentLine].Remove(CurrentCharacter, 1);
            }
            else if (CurrentLine < _document.Count - 1)
            {
                var suffix = _document[CurrentLine + 1];

                _document[CurrentLine] += suffix;
                _document.RemoveAt(CurrentLine + 1);
            }
        }

        private void HandleEscape()
        {
            CurrentCharacter = 0;
            CurrentLine = 0;

            _document.Clear();
            _document.Add("");
        }

        private void HandleTab()
        {
            const int TabWidth = 4;

            _document[CurrentLine] = _document[CurrentLine].Insert(CurrentCharacter, new string(' ', TabWidth));
            CurrentCharacter += TabWidth;
        }

        private void HandleTyping(string text)
        {
            _document[CurrentLine] = _document[CurrentLine].Insert(CurrentCharacter, text);
            CurrentCharacter += text.Length;
        }

        private void HandlePageUp()
        {
            if (_history.Count != 0)
            {
                if (_historyIndex > 0)
                {
                    _historyIndex--;
                    UpdateDocumentFromHistory();
                }
                else
                {
                    _historyIndex = _history.Count - 1;
                    UpdateDocumentFromHistory();
                }
            }
        }

        private void HandlePageDown()
        {
            if (_history.Count != 0)
            {
                if (_historyIndex < _history.Count - 1)
                {
                    _historyIndex++;
                    UpdateDocumentFromHistory();
                }
                else
                {
                    _historyIndex = 0;
                    UpdateDocumentFromHistory();
                }
            }
        }

        private void UpdateDocumentFromHistory()
        {
            CurrentLine = 0;
            CurrentCharacter = 0;
            _document.Clear();

            foreach (var text in _history[_historyIndex])
            {
                _document.Add(text);
            }

            CurrentLine = _document.Count - 1;
            CurrentCharacter = _document[CurrentLine].Length;
        }
    }

    [AttributeUsage(AttributeTargets.Method, AllowMultiple = false)]
    protected sealed class MetaCommandAttribute(string name, string description) : Attribute
    {
        public string Name { get; } = name;
        public string Description { get; } = description;
    }

    private sealed class MetaCommand(string name, string description, MethodInfo method)
    {
        public string Name { get; } = name;
        public string Description { get; } = description;
        public MethodInfo Method { get; } = method;
    }

    protected abstract void Reset();
    protected abstract void RenderLine(string line);
    protected abstract void Evaluate(string text);

    protected void EvaluateMetaCommand(string input)
    {
        input = input.Trim();
        var spaceIndex = input.IndexOf(' ');
        spaceIndex = spaceIndex < 0 ? input.Length : spaceIndex;

        var commandName = input[1..spaceIndex];
        var command = _metaCommands.SingleOrDefault(mc => mc.Name == commandName);

        if (command == null)
        {
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"error: Invalid command {input}, ");
            Console.WriteLine();
            Console.ResetColor();
            return;
        }

        var args = new List<string>();
        if (spaceIndex < input.Length)
        {
            var argumentText = input[spaceIndex..].Trim();
            ParseArguments(argumentText, args);
        }

        var parameters = command.Method.GetParameters();
        if (args.Count != parameters.Length)
        {
            var parameterNames = string.Join(", ", parameters.Select(p => $"<{p.Name}> ")).Trim();
            Console.ForegroundColor = ConsoleColor.Red;
            Console.WriteLine($"error: Invalid number of arguments for {input}");
            Console.WriteLine($"usage: #{command.Name} {parameterNames}");
            Console.WriteLine();
            Console.ResetColor();
            return;
        }

        command.Method.Invoke(this, [.. args]);

        static void ParseArguments(string input, List<string> args)
        {
            var inQuotes = false;
            var stringBuilder = new StringBuilder();

            var position = 0;
            while (position < input.Length)
            {
                var c = input[position];

                if (char.IsWhiteSpace(c) && !inQuotes)
                {
                    CommitPendingArgument();
                }
                else if (c == '\"')
                {
                    inQuotes = !inQuotes;
                }
                else
                {
                    stringBuilder.Append(c);
                }

                position++;
            }

            CommitPendingArgument();

            void CommitPendingArgument()
            {
                var arg = stringBuilder.ToString();
                if (!string.IsNullOrWhiteSpace(arg))
                {
                    args.Add(arg);
                }
                stringBuilder.Clear();
            }
        }
    }

    [MetaCommand("clear", "Clears the console")]
    protected static void EvaluateClear()
    {
        Console.Clear();
    }

    [MetaCommand("reset", "resets the interpreter, clearing the declared symbols")]
    protected void EvaluateReset()
    {
        Reset();
    }

    [MetaCommand("help", "Shows help")]
    protected void EvaluateHelp()
    {
        var maxNameLength = _metaCommands.Max(static mc => mc.Name.Length);

        foreach (var metaCommand in _metaCommands.OrderBy(static mc => mc.Name))
        {
            var paddedName = metaCommand.Name.PadRight(maxNameLength);

            Console.Out.WritePunctuation("#");
            Console.Out.WriteIdentifier(paddedName);
            Console.Out.WriteSpace();
            Console.Out.WriteSpace();
            Console.Out.WriteSpace();
            Console.Out.WritePunctuation(metaCommand.Description);
            Console.Out.WriteLine();
        }

        Console.WriteLine();
    }
}
