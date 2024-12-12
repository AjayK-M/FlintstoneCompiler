using FInterpreter.CodeAnalysis.Syntax;

namespace FInterpreter.CodeAnalysis.Binding;

internal sealed class ControlFlowGraph
{
    private ControlFlowGraph(Block start, Block end, List<Block> blocks, List<BlockBranch> branches)
    {
        Start = start;
        End = end;
        Blocks = blocks;
        Branches = branches;
    }

    public Block Start { get; }
    public Block End { get; }
    public List<Block> Blocks { get; }
    public List<BlockBranch> Branches { get; }

    public sealed class Block
    {
        public Block()
        {
        }

        public Block(bool isStart)
        {
            IsStart = isStart;
            IsEnd = !IsStart;
        }

        public bool IsStart { get; }
        public bool IsEnd { get; }
        public List<BoundStatement> Statements { get; } = [];
        public List<BlockBranch> Incoming { get; } = [];
        public List<BlockBranch> Outgoing { get; } = [];

        public override string ToString()
        {
            if (IsStart)
            {
                return "<Start>";
            }
            else if (IsEnd)
            {
                return "<End>";
            }
            else
            {
                using var stringWriter = new StringWriter();
                foreach (var statement in Statements)
                {
                    statement.WriteTo(stringWriter);
                }
                return stringWriter.ToString();
            }
        }
    }

    public sealed class BlockBranch(Block fromBlock, Block toBlock, BoundExpression? conditionExpression)
    {
        public Block FromBlock { get; } = fromBlock;
        public Block ToBlock { get; } = toBlock;
        public BoundExpression? ConditionExpression { get; } = conditionExpression;

        public override string ToString()
        {
            return ConditionExpression == null ? string.Empty : ConditionExpression.ToString();
        }
    }

    public sealed class BlockBuilder
    {
        private readonly List<BoundStatement> _statements = [];
        private readonly List<Block> _blocks = [];

        public List<Block> Build(BoundBlockStatement blockStatement)
        {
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

        private void StartBlock()
        {
            EndBlock();
        }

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

    public sealed class GraphBuilder
    {
        private readonly Dictionary<BoundLabel, Block> _blockFromLabel = [];
        private readonly List<BlockBranch> _branches = [];

        public ControlFlowGraph Build(List<Block> blocks)
        {
            var start = new Block(isStart: true);
            var end = new Block(isStart: false);

            if (blocks.Count == 0)
            {
                Connect(start, end);
            }
            else
            {
                Connect(start, blocks.First());
            }

            foreach (var block in blocks)
            {
                foreach (var statement in block.Statements)
                {
                    if (statement is BoundLabelStatement labelStatement)
                    {
                        _blockFromLabel.Add(labelStatement.Label, block);
                    }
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
            for (int i = 0; i < blocks.Count; i++)
            {
                var block = blocks[i];
                if (block.Incoming.Count == 0)
                {
                    removeBlocks.Add(block);
                }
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
                    var toBlock = _blockFromLabel[gotoStatement.Label];
                    Connect(fromBlock, toBlock);
                    break;
                case BoundConditionalGotoStatement conditionalGotoStatement:
                    toBlock = _blockFromLabel[conditionalGotoStatement.Label];
                    var conditionExpression = conditionalGotoStatement.ConditionExpression;
                    Connect(fromBlock, toBlock, conditionExpression);

                    conditionExpression = Negate(conditionExpression);
                    Connect(fromBlock, nextBlock, conditionExpression);
                    break;
                case BoundReturnStatement:
                    Connect(fromBlock, end);
                    break;
                default:
                    throw new Exception($"Unexpected bound statement kind: {statement.Kind}");
            }
        }

        private static BoundExpression Negate(BoundExpression conditionExpression)
        {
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
            if (conditionExpression is BoundLiteralExpression literalExpression)
            {
                var value = (bool)literalExpression.Value;
                if (value)
                {
                    conditionExpression = null;
                }
                else
                {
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

    private void WriteTo(TextWriter textWriter)
    {
        static string Quote(string text)
        {
            return ("\"" + text.Replace("\"", "\\\"") + "\"").Replace("\\l\\l", "\\l");
        }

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

    public static bool AllPathsReturn(BoundBlockStatement statement)
    {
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

    public static void CreateDotFile(BoundBlockStatement statement)
    {
        var appPath = Environment.GetCommandLineArgs()[0];
        var appDirectory = Path.GetDirectoryName(appPath)
            ?? throw new Exception($"Could not get the directory from the executable path '{appPath}'.");
        var cfgPath = Path.Combine(appDirectory, "cfg.dot");

        var cfg = Create(statement);
        using var streamWriter = new StreamWriter(cfgPath);
        cfg.WriteTo(streamWriter);
    }
}
