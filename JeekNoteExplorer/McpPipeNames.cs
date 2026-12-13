using System.Security.Cryptography;
using System.Text;

namespace JeekNoteExplorer;

internal static class McpPipeNames
{
    public static string For(string surface)
    {
        var directory = Path.TrimEndingDirectorySeparator(AppContext.BaseDirectory).ToUpperInvariant();
        var id = Convert.ToHexStringLower(SHA256.HashData(Encoding.UTF8.GetBytes(directory)))[..12];
        return $"JeekNoteExplorer.Mcp.{surface}.{id}";
    }
}
