using System.Diagnostics.CodeAnalysis;

namespace FInterpreter.CodeAnalysis.Files;

internal partial class FileManager
{
    private record struct NodePath(string Path, string RelativePath)
    {
        public static implicit operator (string, string)(NodePath value)
        {
            return (value.Path, value.RelativePath);
        }

        public static implicit operator NodePath((string, string) value)
        {
            return new NodePath(value.Item1, value.Item2);
        }
    }

    private record struct ChildNode(Node Node, string RelativePath)
    {
        public static implicit operator (Node, string)(ChildNode value)
        {
            return (value.Node, value.RelativePath);
        }

        public static implicit operator ChildNode((Node, string) value)
        {
            return new ChildNode(value.Item1, value.Item2);
        }
    }

    private class Node(string key)
    {
        public string Key { get; } = key;
        public List<Node> Parents { get; } = [];
        public List<ChildNode> Children { get; } = [];
    }

    private class Graph(Node root)
    {
        public Dictionary<string, Node> Nodes = new() { { root.Key, root } };
        public List<string> Order = [];

        public bool HasLoops([NotNullWhen(true)] out List<List<NodePath>>? loops)
        {
            loops = null;

            var visited = new Dictionary<string, bool>();
            Nodes.ForEach(x => visited[x.Key] = false);

            var postOrder = new List<string>();
            Nodes.ForEach(x => { if (!visited[x.Key]) { ReverseDFS(x.Value); } });

            postOrder.Reverse();
            Order.AddRange([.. postOrder]);

            Nodes.ForEach(x => visited[x.Key] = false);
            var loop = new List<NodePath>();
            for (int i = 0; i < Nodes.Count; i++)
            {
                var node = Nodes[Order[i]];
                DFS(node);

                if (loop.Count > 1)
                {
                    loops ??= [];
                    loops.Add([.. loop]);
                }

                loop.Clear();
            }

            return loops?.Count > 0;

            void ReverseDFS(Node node)
            {
                visited[node.Key] = true;

                foreach (var parentNode in node.Parents)
                {
                    if (visited[parentNode.Key] == false)
                    {
                        ReverseDFS(parentNode);
                    }
                }

                postOrder.Add(node.Key);
            }

            void DFS(Node node, string relativePath = Constants.root)
            {
                visited[node.Key] = true;
                loop.Add((node.Key, relativePath));

                foreach (var childNode in node.Children)
                {
                    if (visited[childNode.Node.Key] == false)
                    {
                        DFS(childNode.Node, childNode.RelativePath);
                    }
                }
            }
        }
    }
}