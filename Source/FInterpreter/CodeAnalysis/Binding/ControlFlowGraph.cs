using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

/// <summary>
/// Represents a control-flow graph for a block of bound statements.
/// Contains a start and end sentinel blocks, all discovered blocks and the branches between them.
/// </summary>
internal sealed class ControlFlowGraph
{
    private ControlFlowGraph(Block start, Block end, List<Block> blocks, List<BlockBranch> branches)
    {
        Start = start;
        End = end;
        Blocks = blocks ?? throw new ArgumentNullException(nameof(blocks));
        Branches = branches ?? throw new ArgumentNullException(nameof(branches));
    }

    /// <summary>
    /// Gets the start sentinel block of the graph.
    /// </summary>
    public Block Start { get; }

    /// <summary>
    /// Gets the end sentinel block of the graph.
    /// </summary>
    public Block End { get; }

    /// <summary>
    /// Gets the list of blocks that make up the graph (including start/end).
    /// </summary>
    public List<Block> Blocks { get; }

    /// <summary>
    /// Gets the list of branches between blocks.
    /// </summary>
    public List<BlockBranch> Branches { get; }

    /// <summary>
    /// A basic block in the control-flow graph.
    /// </summary>
    public sealed class Block
    {
        /// <summary>
        /// Initializes a new non-sentinel block.
        /// </summary>
        public Block() { }

        /// <summary>
        /// Initializes a sentinel block. When <paramref name="isStart"/> is true the block is the start
        /// sentinel; otherwise it is the end sentinel.
        /// </summary>
        /// <param name="isStart">True for start sentinel, false for end sentinel.</param>
        public Block(bool isStart)
        {
            IsStart = isStart;
            IsEnd = !IsStart;
        }

        /// <summary>
        /// Gets whether this block is the start sentinel.
        /// </summary>
        public bool IsStart { get; }

        /// <summary>
        /// Gets whether this block is the end sentinel.
        /// </summary>
        public bool IsEnd { get; }

        /// <summary>
        /// Gets the statements contained in this block.
        /// </summary>
        public List<BoundStatement> Statements { get; } = [];

        /// <summary>
        /// Gets the incoming branches to this block.
        /// </summary>
        public List<BlockBranch> Incoming { get; } = [];

        /// <summary>
        /// Gets the outgoing branches from this block.
        /// </summary>
        public List<BlockBranch> Outgoing { get; } = [];

        /// <summary>
        /// Returns a printable representation of the block (used for graph output).
        /// </summary>
        public override string ToString()
        {
            if (IsStart) return "<Start>";
            if (IsEnd) return "<End>";

            using var stringWriter = new StringWriter();
            foreach (var statement in Statements)
                statement.WriteTo(stringWriter);
            return stringWriter.ToString();
        }
    }

    /// <summary>
    /// Represents a directed branch between two blocks with an optional condition.
    /// </summary>
    /// <remarks>
    /// Initializes a new instance of the <see cref="BlockBranch"/> class.
    /// </remarks>
    /// <param name="fromBlock">Origin block for the branch.</param>
    /// <param name="toBlock">Destination block for the branch.</param>
    /// <param name="conditionExpression">Optional condition for the branch (null = unconditional).</param>
    public sealed class BlockBranch(Block fromBlock, Block toBlock, BoundExpression? conditionExpression)
    {

        /// <summary>
        /// Gets the origin block.
        /// </summary>
        public Block FromBlock { get; } = fromBlock ?? throw new ArgumentNullException(nameof(fromBlock));

        /// <summary>
        /// Gets the destination block.
        /// </summary>
        public Block ToBlock { get; } = toBlock ?? throw new ArgumentNullException(nameof(toBlock));

        /// <summary>
        /// Gets the optional condition expression for this branch.
        /// </summary>
        public BoundExpression? ConditionExpression { get; } = conditionExpression;

        /// <summary>
        /// Returns a string representation of the branch condition (used for graph output).
        /// </summary>
        public override string ToString() => ConditionExpression == null ? "" : ConditionExpression.ToString() ?? "";
    }

    /// <summary>
    /// Splits a sequence of statements into basic blocks. A new block boundary is created after label/goto/return statements.
    /// </summary>
    public sealed class BlockBuilder
    {
        private readonly List<BoundStatement> _statements = [];
        private readonly List<Block> _blocks = [];

        /// <summary>
        /// Builds basic blocks from the provided block statement.
        /// </summary>
        /// <param name="blockStatement">The block statement to partition into basic blocks.</param>
        /// <returns>A list of discovered blocks (no sentinel start/end).</returns>
        public List<Block> Build(BoundBlockStatement blockStatement)
        {
            ArgumentNullException.ThrowIfNull(blockStatement);

            foreach (var statement in blockStatement.Statements)
            {
                switch (statement.Kind)
                {
                    case BoundNodeKind.ExpressionStatement:
                    case BoundNodeKind.VariableStatement:
                        _statements.Add(statement);
                        break;
                    case BoundNodeKind.LabelStatement:
                        StartBlock();
                        _statements.Add(statement);
                        break;
                    case BoundNodeKind.GotoStatement:
                    case BoundNodeKind.ConditionalGotoStatement:
                    case BoundNodeKind.ReturnStatement:
                        _statements.Add(statement);
                        StartBlock();
                        break;
                    default:
                        throw new Exception($"Unexpected bound statement kind: {statement.Kind}");
                }
            }

            EndBlock();

            return _blocks;
        }

        private void StartBlock() => EndBlock();

        private void EndBlock()
        {
            if (_statements.Count > 0)
            {
                var block = new Block();
                block.Statements.AddRange(_statements);
                _blocks.Add(block);
                _statements.Clear();
            }
        }
    }

    /// <summary>
    /// Builds a control flow graph from basic blocks by resolving labels and creating branches.
    /// </summary>
    public sealed class GraphBuilder
    {
        private readonly Dictionary<BoundLabel, Block> _blockFromLabel = [];
        private readonly List<BlockBranch> _branches = [];

        /// <summary>
        /// Builds the control-flow graph from the supplied blocks.
        /// </summary>
        /// <param name="blocks">Basic blocks (without start/end sentinels).</param>
        /// <returns>The constructed <see cref="ControlFlowGraph"/>.</returns>
        public ControlFlowGraph Build(List<Block> blocks)
        {
            ArgumentNullException.ThrowIfNull(blocks);

            var start = new Block(isStart: true);
            var end = new Block(isStart: false);

            if (blocks.Count == 0)
                Connect(start, end);
            else
                Connect(start, blocks.First());

            foreach (var block in blocks)
            {
                foreach (var statement in block.Statements)
                {
                    if (statement is BoundLabelStatement labelStatement)
                        _blockFromLabel.Add(labelStatement.Label, block);
                }
            }

            for (int i = 0; i < blocks.Count; i++)
            {
                var fromBlock = blocks[i];
                var nextBlock = i < blocks.Count - 1 ? blocks[i + 1] : end;

                var lastStatement = fromBlock.Statements.Last();
                WalkStatement(lastStatement, fromBlock, nextBlock, end);
            }

            var removeBlocks = new List<Block>();
            foreach (var block in blocks)
            {
                if (block.Incoming.Count == 0)
                    removeBlocks.Add(block);
            }

            blocks.Insert(0, start);
            blocks.Add(end);

            blocks = RemoveBlock(blocks, removeBlocks);

            return new ControlFlowGraph(start, end, blocks, _branches);
        }

        private void WalkStatement(BoundStatement statement, Block fromBlock, Block nextBlock, Block end)
        {
            switch (statement)
            {
                case BoundExpressionStatement:
                case BoundVariableStatement:
                case BoundLabelStatement:
                    Connect(fromBlock, nextBlock);
                    break;
                case BoundGotoStatement gotoStatement:
                    if (!_blockFromLabel.TryGetValue(gotoStatement.Label, out var toBlock))
                        throw new KeyNotFoundException($"No label '{gotoStatement.Label.Name}' found for goto.");
                    Connect(fromBlock, toBlock);
                    break;
                case BoundConditionalGotoStatement conditionalGotoStatement:
                    if (!_blockFromLabel.TryGetValue(conditionalGotoStatement.Label, out var targetBlock))
                        throw new KeyNotFoundException($"No label '{conditionalGotoStatement.Label.Name}' found for conditional goto.");

                    var conditionExpression = conditionalGotoStatement.ConditionExpression;
                    Connect(fromBlock, targetBlock, conditionExpression);

                    var negatedConditionExpression = Negate(conditionExpression);
                    Connect(fromBlock, nextBlock, negatedConditionExpression);
                    break;
                case BoundReturnStatement:
                    Connect(fromBlock, end);
                    break;
                default:
                    throw new Exception($"Unexpected bound statement kind: {statement.Kind}");
            }
        }

        private static BoundExpression Negate(BoundExpression? conditionExpression)
        {
            if (conditionExpression == null)
                return new BoundLiteralExpression(true);

            if (conditionExpression is BoundLiteralExpression literalExpression)
            {
                var value = (bool)literalExpression.Value;
                return new BoundLiteralExpression(!value);
            }

            var unaryOperator = BoundUnaryOperator.Bind(SyntaxKind.BangToken, conditionExpression.Type);
            return new BoundUnaryExpression(unaryOperator, conditionExpression);
        }

        private void Connect(Block from, Block to, BoundExpression? conditionExpression = null)
        {
            ArgumentNullException.ThrowIfNull(from);
            ArgumentNullException.ThrowIfNull(to);

            if (conditionExpression is BoundLiteralExpression literalExpression)
            {
                if (literalExpression.Value is bool value)
                {
                    if (value)
                        conditionExpression = null;
                    else
                        return;
                }
            }

            var branch = new BlockBranch(from, to, conditionExpression);

            from.Outgoing.Add(branch);
            to.Incoming.Add(branch);
            _branches.Add(branch);
        }

        private List<Block> RemoveBlock(List<Block> allBlocks, List<Block> removeBlocks)
        {
            ArgumentNullException.ThrowIfNull(allBlocks);
            ArgumentNullException.ThrowIfNull(removeBlocks);

            var blocks = new List<Block>();

            foreach (var block in allBlocks)
            {
                if (removeBlocks.Contains(block))
                {
                    foreach (var branch in block.Outgoing)
                    {
                        _branches.Remove(branch);
                        branch.ToBlock.Incoming.Remove(branch);
                    }
                }
                else
                {
                    blocks.Add(block);
                }
            }

            return blocks;
        }
    }

    /// <summary>
    /// Writes a GraphViz dot representation of the graph to the provided text writer.
    /// </summary>
    /// <param name="textWriter">The writer to which the dot output will be emitted.</param>
    private void WriteTo(TextWriter textWriter)
    {
        ArgumentNullException.ThrowIfNull(textWriter);

        static string Quote(string text) =>
            ("\"" + text.Replace("\"", "\\\"") + "\"").Replace("\\l\\l", "\\l");

        textWriter.WriteLine("digraph G {");

        var blockIDs = new Dictionary<Block, string>();
        for (int i = 0; i < Blocks.Count; i++)
        {
            var block = Blocks[i];
            var id = $"N{i}";
            blockIDs.Add(block, id);
        }

        foreach (var block in Blocks)
        {
            var id = blockIDs[block];
            var label = Quote(block.ToString().Replace(Environment.NewLine, "\\l"));
            textWriter.WriteLine($"    {id} [label = {label} shape = box]");
        }

        foreach (var branch in Branches)
        {
            var fromId = blockIDs[branch.FromBlock];
            var toId = blockIDs[branch.ToBlock];
            var label = Quote(branch.ToString().Replace(Environment.NewLine, "\\l"));
            textWriter.WriteLine($"    {fromId} -> {toId} [label = {label}]");
        }

        textWriter.WriteLine("}");
    }

    /// <summary>
    /// Creates a control-flow graph from an optional block statement.
    /// If <paramref name="statement"/> is null an empty graph with only start->end is returned.
    /// </summary>
    /// <param name="statement">The block statement to analyze, or null.</param>
    /// <returns>The constructed <see cref="ControlFlowGraph"/>.</returns>
    public static ControlFlowGraph Create(BoundBlockStatement? statement)
    {
        var blocks = new List<Block>();
        if (statement != null)
        {
            var blockBuilder = new BlockBuilder();
            blocks.AddRange(blockBuilder.Build(statement));
        }

        var graphBuilder = new GraphBuilder();
        return graphBuilder.Build(blocks);
    }

    /// <summary>
    /// Returns true when all paths through the provided block statement end with a return statement.
    /// If not, a dot file is generated in the application directory for debugging.
    /// </summary>
    /// <param name="statement">The block statement to check.</param>
    /// <returns>True when all paths return; otherwise false.</returns>
    public static bool AllPathsReturn(BoundBlockStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var graph = Create(statement);

        foreach (var branch in graph.End.Incoming)
        {
            var lastStatement = branch.FromBlock.Statements.LastOrDefault();
            if (lastStatement == null || lastStatement.Kind != BoundNodeKind.ReturnStatement)
            {
                CreateDotFile(statement);
                return false;
            }
        }

        return true;
    }

    /// <summary>
    /// Creates a GraphViz .dot file with the control-flow graph for the provided statement.
    /// The file is written to the application directory as "cfg.dot".
    /// </summary>
    /// <param name="statement">The block statement to visualize.</param>
    public static void CreateDotFile(BoundBlockStatement statement)
    {
        ArgumentNullException.ThrowIfNull(statement);

        var appPath = Environment.GetCommandLineArgs()[0];
        var appDirectory = Path.GetDirectoryName(appPath)
            ?? throw new Exception($"Could not get the directory from the executable path '{appPath}'.");
        var cfgPath = Path.Combine(appDirectory, "cfg.dot");

        var cfg = Create(statement);
        using var streamWriter = new StreamWriter(cfgPath);
        cfg.WriteTo(streamWriter);
    }
}