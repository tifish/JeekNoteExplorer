namespace JeekNoteExplorer.Controls
{
    public class TreeViewFast : TreeView
    {
        private readonly Dictionary<int, TreeNode> _treeNodes = new Dictionary<int, TreeNode>();

        /// <summary>
        /// Load the TreeView with items.
        /// </summary>
        /// <typeparam name="T">Item type</typeparam>
        /// <param name="items">Collection of items</param>
        /// <param name="getId">Function to parse Id value from item object</param>
        /// <param name="getParentId">Function to parse parentId value from item object</param>
        /// <param name="getDisplayName">Function to parse display name value from item object. This is used as node text.</param>
        public void LoadItems<T>(
            IEnumerable<T> items,
            Func<T, int> getId,
            Func<T, int?> getParentId,
            Func<T, string> getDisplayName
        )
        {
            // Clear view and internal dictionary
            Nodes.Clear();
            _treeNodes.Clear();

            // Load internal dictionary with nodes
            foreach (var item in items)
            {
                var id = getId(item);
                var displayName = getDisplayName(item);
                var node = new TreeNode
                {
                    Name = id.ToString(),
                    Text = displayName,
                    Tag = item,
                };
                _treeNodes.Add(id, node);
            }

            // Assemble detached nodes so the native control receives complete subtrees.
            var roots = new List<TreeNode>();
            foreach (var id in _treeNodes.Keys)
            {
                var node = GetNode(id);
                var obj = (T)node.Tag!;
                var parentId = getParentId(obj);

                if (parentId.HasValue)
                {
                    var parentNode = GetNode(parentId.Value);
                    parentNode.Nodes.Add(node);
                }
                else
                {
                    roots.Add(node);
                }
            }
            Nodes.AddRange([.. roots]);
        }

        public TreeNode GetNode(int id) => _treeNodes[id];
    }
}
