namespace JeekNoteExplorer;

static class TreeNodeExtensions
{
    public static bool IsFolder(this TreeNode node) => node.Tag is Folder;

    public static Document GetDocument(this TreeNode node) =>
        node.Tag as Document ?? throw new InvalidOperationException("The node has no document.");
}
