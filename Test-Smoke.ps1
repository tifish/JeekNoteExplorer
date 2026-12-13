# Run against the current worktree's running Debug app.
$ErrorActionPreference = 'Stop'
$adapter = Join-Path $PSScriptRoot 'Bin\JeekNoteExplorerMcp.exe'

$OutputEncoding = New-Object System.Text.UTF8Encoding($false)
$psi = [Diagnostics.ProcessStartInfo]::new($adapter, '--surface debug')
$psi.UseShellExecute = $false
$psi.RedirectStandardInput = $true
$psi.RedirectStandardOutput = $true
$psi.StandardOutputEncoding = $OutputEncoding
$mcpProc = [Diagnostics.Process]::Start($psi)
$mcpIn = [IO.StreamWriter]::new($mcpProc.StandardInput.BaseStream, $OutputEncoding)
$mcpIn.AutoFlush = $true
$script:reqId = 0

function Invoke-DebugTool($name, $arguments) {
    $script:reqId++
    $request = @{ jsonrpc = '2.0'; id = $script:reqId; method = 'tools/call'; params = @{ name = $name; arguments = $arguments } }
    $json = ConvertTo-Json $request -Depth 8 -Compress
    $mcpIn.WriteLine($json)
    $line = $mcpProc.StandardOutput.ReadLine()
    if (-not $line) { throw "Debug MCP adapter exited unexpectedly." }
    $reply = $line | ConvertFrom-Json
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

$originalFolder = Read-Value 'Settings.NoteFolder'
$originalFilter = Read-Value 'MainForm.#filterTextBox.Text'
$originalFilterAll = Read-Value 'MainForm.#filterAllCheckBox.IsChecked'
if (Read-Value 'MainForm.IsEditingNode') { throw 'Finish the current label edit before testing.' }
$originalSelection = if (Read-Value 'MainForm.Selected') {
    Read-Value 'MainForm.Selected.Doc.FullPath'
}
$fixture = (New-Item -ItemType Directory -Path (Join-Path $env:TEMP "JeekNoteExplorer-test-$([guid]::NewGuid())")).FullName
try {
    $root = [IO.Directory]::CreateDirectory((Join-Path $fixture 'notes')).FullName
    Set-Value 'MainForm.#filterTextBox.Text' ''
    Set-Value 'MainForm.#filterAllCheckBox.IsChecked' $true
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
    Wait-Value 'MainForm.Selected.Doc.Name' 'needle.md'
    Wait-Value 'MainForm._rows[0].Expanded' $true
    $selectedId = Read-Value 'MainForm.Selected.Doc.Id'
    Set-Value 'MainForm.#filterTextBox.Text' 'needle.md'
    Wait-Value 'MainForm.Selected.Doc.Id' $selectedId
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
    $probeResult = Invoke-DebugTool 'probe_file_drop' @{}
    Write-Host $probeResult
    Write-Host 'Watcher, filtering, note rename, assets and file-drop checks passed.'
} finally {
    try {
        Set-Value 'MainForm.#filterTextBox.Text' ''
        if ($originalSelection) {
            Set-Value 'MainForm._pendingSelection' ([string]$originalSelection)
        }
        Set-Value 'Settings.NoteFolder' $originalFolder
        Set-Value 'MainForm.#filterAllCheckBox.IsChecked' $originalFilterAll
        Set-Value 'MainForm.#filterTextBox.Text' ([string]$originalFilter)
    } finally {
        Remove-Item -LiteralPath $fixture -Recurse -Force
        try { $mcpIn.Dispose() } catch {}
        try { if (-not $mcpProc.WaitForExit(2000)) { $mcpProc.Kill() } } catch {}
        $mcpProc.Dispose()
    }
}
