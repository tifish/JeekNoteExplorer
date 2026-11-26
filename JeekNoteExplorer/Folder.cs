using System.Globalization;

namespace JeekNoteExplorer;

class Folder : Document
{
    public bool IsDirectoryLink { get; init; }
    public override bool IsFile => false;
    public List<Folder> SubFolders { get; } = [];
    public List<Document> Files { get; } = [];

    public void SortFiles()
    {
        Files.Sort(DocumentComparer);
    }

    public void SortSubFolders()
    {
        SubFolders.Sort(DocumentComparer);
    }

    // English first, then the current culture language
    private static readonly Comparer<string> StringComparer = Comparer<string>.Create(
        (x, y) =>
        {
            var xEnglish = IsEnglish(x);
            var yEnglish = IsEnglish(y);
            if (xEnglish != yEnglish)
                return xEnglish ? -1 : 1;
            return string.Compare(x, y, CultureInfo.CurrentCulture, CompareOptions.StringSort);

            bool IsEnglish(string s)
            {
                return s.All(char.IsAscii);
            }
        }
    );

    private static readonly Comparer<Document> DocumentComparer = Comparer<Document>.Create(
        (x, y) => StringComparer.Compare(x.Name, y.Name)
    );
}
