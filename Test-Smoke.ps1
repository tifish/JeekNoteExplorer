# Run against the current worktree's running Debug app.
$ErrorActionPreference = 'Stop'
$adapter = Join-Path $PSScriptRoot 'Bin\JeekNoteExplorerMcp.exe'

function Invoke-DebugTool($name, $arguments) {
    $request = @{ jsonrpc = '2.0'; id = 1; method = 'tools/call'; params = @{ name = $name; arguments = $arguments } }
    $json = ConvertTo-Json $request -Depth 8 -Compress
    $reply = ($json | & $adapter --surface debug) | ConvertFrom-Json
    if ($reply.error) { throw $reply.error.message }
    if (-not $reply.result -or $reply.result.isError) { throw "Debug MCP failed: $($reply.result.content.text)" }
    $reply.result.content[0].text
}

function Read-Value($path) {
    (Invoke-DebugTool 'get_value' @{path = $path; depth = 0}) | ConvertFrom-Json
}
function Set-Value($path, $value) {
    $null = Invoke-DebugTool 'set_value' @{path = $path; value = $value}
}
function Call-Method($path, $values) {
    (Invoke-DebugTool 'invoke' @{path = $path; args = @($values); depth = 0}) | ConvertFrom-Json
}
function Wait-Value($path, $expected) {
    $deadline = [datetime]::UtcNow.AddSeconds(5)
    do {
        try {
            $actual = Read-Value $path
            if ($actual -ceq $expected) { return }
        } catch {
            $actual = $_.Exception.Message
        }
        Start-Sleep -Milliseconds 75
    } while ([datetime]::UtcNow -lt $deadline)
    throw "Expected $path to be '$expected', got '$actual'."
}

$OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$originalFolder = Read-Value 'Settings.NoteFolder'
$originalFilter = Read-Value 'MainForm.#filterTextBox.Text'
$originalFilterAll = Read-Value 'MainForm.#filterAllCheckBox.Checked'
if (Read-Value 'MainForm.IsEditingNode') { throw 'Finish the current label edit before testing.' }
$originalSelection = if (Read-Value 'MainForm.#noteTreeView.SelectedNode') {
    Read-Value 'MainForm.#noteTreeView.SelectedNode.Tag.FullPath'
}
$fixture = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "JeekNoteExplorer-test-$([guid]::NewGuid())")).FullName
try {
    $root = [IO.Directory]::CreateDirectory((Join-Path $fixture 'notes')).FullName
    Set-Value 'MainForm.#filterTextBox.Text' ''
    Set-Value 'MainForm.#filterAllCheckBox.Checked' $true
    Set-Value 'Settings.NoteFolder' $root

    $source = [IO.Directory]::CreateDirectory((Join-Path $fixture 'incoming\sub')).FullName
    [IO.File]::WriteAllText((Join-Path $source 'needle.md'), 'text')
    $visible = Join-Path $root 'visible'
    [IO.Directory]::Move((Join-Path $fixture 'incoming'), $visible)
    $child = 'RootFolder.SubFolders[0].SubFolders[0].Files[0].FullPath'
    Wait-Value $child (Join-Path $visible 'sub\needle.md')
    $hidden = Join-Path $root 'incoming.ASSETS'
    [IO.Directory]::Move($visible, $hidden)
    Wait-Value 'RootFolder.SubFolders.Count' 0
    $renamed = Join-Path $root 'renamed'
    [IO.Directory]::Move($hidden, $renamed)
    Wait-Value $child (Join-Path $renamed 'sub\needle.md')
    Set-Value 'MainForm.#filterTextBox.Text' 'needle'
    Wait-Value 'MainForm.#noteTreeView.SelectedNode.Text' 'needle.md'
    Wait-Value 'MainForm.#noteTreeView.Nodes[0].IsExpanded' $true
    $nodeHandle = Read-Value 'MainForm.#noteTreeView.SelectedNode.Handle'
    Set-Value 'MainForm.#filterTextBox.Text' 'needle.md'
    Wait-Value 'MainForm.#noteTreeView.SelectedNode.Handle' $nodeHandle
    Set-Value 'MainForm.#filterTextBox.Text' ''

    $note = Join-Path $root 'alpha.md'
    [IO.File]::WriteAllText($note, 'alpha.assets/image.png')
    [IO.File]::WriteAllText((Join-Path $root 'taken.md'), 'existing')
    $null = [IO.Directory]::CreateDirectory((Join-Path $root 'alpha.assets'))
    Wait-Value 'RootFolder.Files.Count' 2
    $rename = 'RootFolder.Files[0].RenameInFileSystem'
    if (Call-Method $rename @('taken.md')) { throw 'Rename overwrote an existing note.' }
    if ([IO.File]::ReadAllText($note) -cne 'alpha.assets/image.png') { throw 'Collision changed the source.' }
    if (-not (Call-Method $rename @('beta.md'))) { throw 'Rename failed.' }
    $bytes = [IO.File]::ReadAllBytes((Join-Path $root 'beta.md'))
    if ([Text.Encoding]::UTF8.GetString($bytes) -cne 'beta.assets/image.png') { throw 'Content or encoding changed.' }
    if (-not [IO.Directory]::Exists((Join-Path $root 'beta.assets'))) { throw 'Assets were not renamed.' }
    $null = Invoke-DebugTool 'probe_file_drop' @{}
    Write-Host 'Watcher, filtering, note rename, assets and file-drop checks passed.'
} finally {
    try {
        Set-Value 'MainForm.#filterTextBox.Text' ''
        Set-Value 'MainForm._selectedPathAfterRefresh' ([string]$originalSelection)
        Set-Value 'Settings.NoteFolder' $originalFolder
        Set-Value 'MainForm.#filterAllCheckBox.Checked' $originalFilterAll
        Set-Value 'MainForm.#filterTextBox.Text' $originalFilter
    } finally {
        Remove-Item -LiteralPath $fixture -Recurse -Force
    }
}
