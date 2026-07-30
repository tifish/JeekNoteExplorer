using System.Security.Cryptography;
using System.Text;

namespace JeekNoteExplorer;

/// <summary>
/// Named-pipe naming convention shared by the app and the <c>JeekNoteExplorerMcp</c> stdio
/// adapter. Compiled into both (the adapter links this file), so the two sides can never drift.
///
/// Release builds use the bare name; Debug builds append an instance id derived from the
/// executable directory so parallel worktree instances never answer for each other.
/// </summary>
public static class McpPipeNames
{
    /// <summary>Debug surface: object graph, control tree, probes. Debug builds only.</summary>
    public const string DebugBase = "JeekNoteExplorer.Mcp.Debug";

    /// <summary>
    /// Stable 12-hex identity of an installation, hashed from its executable directory.
    /// The adapter lives in the same folder as the app, so it derives the same value
    /// without being told which instance to talk to.
    /// </summary>
    public static string InstanceId(string executableDirectory) =>
        Convert.ToHexString(SHA256.HashData(Encoding.UTF8.GetBytes(
            Normalize(executableDirectory))))[..12].ToLowerInvariant();

    public static string Debug(string? instanceId) =>
        string.IsNullOrWhiteSpace(instanceId) || instanceId == "release"
            ? DebugBase
            : $"{DebugBase}.{instanceId.Trim()}";

    private static string Normalize(string path) =>
        Path.GetFullPath(path).TrimEnd(Path.DirectorySeparatorChar, Path.AltDirectorySeparatorChar)
            .ToUpperInvariant();
}
