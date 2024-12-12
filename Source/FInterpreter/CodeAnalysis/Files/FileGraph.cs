using System.Diagnostics.CodeAnalysis;

namespace FInterpreter.CodeAnalysis.Files;

internal partial class FileManager
{
    private class Node(string key)
    {
        public string Key { get; } = key;
        public List<Node> Parents { get; } = [];
        public List<Node> Children { get; } = [];
    }

    private class Graph(Node root)
    {
        public Dictionary<string, Node> Nodes = new() { { root.Key, root } };
        public List<string> Order = [];

        public bool HasLoops([NotNullWhen(true)] out List<List<string>>? loops)
        {
            loops = null;

            var visited = new Dictionary<string, bool>();
            Nodes.ForEach(x => visited[x.Key] = false);

            var postOrder = new List<string>();
            Nodes.ForEach(x => { if (!visited[x.Key]) { ReverseDFS(x.Value); } });

            postOrder.Reverse();
            Order.AddRange([.. postOrder]);

            Nodes.ForEach(x => visited[x.Key] = false);
            var loop = new List<string>();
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

            void DFS(Node node)
            {
                visited[node.Key] = true;
                loop.Add(node.Key);

                foreach (var childNode in node.Children)
                {
                    if (visited[childNode.Key] == false)
                    {
                        DFS(childNode);
                    }
                }
            }
        }
    }
}