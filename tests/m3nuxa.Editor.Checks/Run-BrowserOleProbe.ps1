param(
    [string]$Browser = 'C:\Program Files\Google\Chrome\Application\chrome.exe',
    [uri]$LinkUrl = 'https://example.com/m3nuxa-drag-test',
    [switch]$RequireFavicon
)
$ErrorActionPreference = 'Stop'
if (!(Test-Path -LiteralPath $Browser)) { throw "Browser not found: $Browser" }
Add-Type -AssemblyName System.Windows.Forms
Add-Type 'using System;using System.Runtime.InteropServices;public static class BrowserProbeWindows { [DllImport("user32.dll")] public static extern bool MoveWindow(IntPtr h,int x,int y,int w,int ht,bool repaint); [DllImport("user32.dll")] public static extern bool SetForegroundWindow(IntPtr h); [DllImport("user32.dll")] public static extern bool BringWindowToTop(IntPtr h); }'
$root = Join-Path $env:TEMP ('m3nuxa-browser-probe-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $root | Out-Null
$profile = Join-Path $root 'profile'
$result = Join-Path $root 'state.json'
$env:m3nuxa_DROP_CHECK = $result
$env:m3nuxa_OLE_PROBE = Join-Path $root 'ole.log'
$probe = $null; $browserProcess = $null
function Invoke-Winapp([string[]]$arguments) {
    $out = & winapp @arguments --on local
    if ($LASTEXITCODE -ne 0) { throw "winapp failed: $($arguments -join ' ')" }
    $converted = $out | ConvertFrom-Json
    if ($converted -is [array]) { foreach ($item in $converted) { Write-Output $item } }
    else { Write-Output $converted }
}
function Flatten($nodes) { foreach ($node in $nodes) { $node; if ($node.children) { Flatten $node.children } } }
function Elements([string]$hwnd) { $tree = Invoke-Winapp @('ui','inspect','-w',$hwnd,'--depth','25','--json'); @(Flatten $tree.windows.elements) }
function Find-Node($hwnd, $name) { @(Elements "$hwnd" | Where-Object { $_.name -eq $name -and !$_.isOffscreen } | Select-Object -First 1)[0] }
function Activate-Window($hwnd) {
    [System.Windows.Forms.SendKeys]::SendWait('%')
    [void][BrowserProbeWindows]::BringWindowToTop([IntPtr]$hwnd)
    [void][BrowserProbeWindows]::SetForegroundWindow([IntPtr]$hwnd)
    Start-Sleep -Milliseconds 300
}
function Drop-Item($source, $target, $browserHwnd) {
    if (!$source -or !$target) { throw 'Source or destination element missing' }
    $from = '{0},{1}' -f [int]($source.x + [Math]::Min(60, $source.width / 2)), [int]($source.y + $source.height / 2)
    $to = '{0},{1}' -f [int]($target.x + $target.width / 2), [int]($target.y + $target.height / 2)
    Activate-Window $browserHwnd
    $null = Invoke-Winapp @('ui','drag',$from,$to,'-w',"$browserHwnd",'--dwell-ms','400','--json')
    Start-Sleep -Seconds 2
    Get-Content -LiteralPath $result -Raw | ConvertFrom-Json
}
try {
    $probe = Start-Process (Join-Path $PSScriptRoot 'bin/ole-checks/m3nuxa.Editor.Checks.exe') -PassThru -WindowStyle Hidden
    $fixturePath = Join-Path $root 'BrowserDragFixture.html'
    $html = Get-Content -LiteralPath (Join-Path $PSScriptRoot 'BrowserDragFixture.html') -Raw
    $html.Replace('https://example.com/m3nuxa-drag-test', [Net.WebUtility]::HtmlEncode($LinkUrl.OriginalString)) |
        Set-Content -LiteralPath $fixturePath -Encoding utf8
    $fixture = [Uri]::new($fixturePath).AbsoluteUri
    $browserProcess = Start-Process -FilePath $Browser -ArgumentList @("--user-data-dir=`"$profile`"",'--no-first-run','--no-default-browser-check','--disable-sync','--disable-features=Translate','--force-renderer-accessibility',"--app=$fixture") -PassThru -WindowStyle Hidden
    for ($i=0; $i -lt 50; $i++) {
        $windows = @(Invoke-Winapp @('ui','list-windows','--json'))
        $targetWindow = $windows | Where-Object { $_.processId -eq $probe.Id -and $_.title } | Select-Object -First 1
        $browserWindow = $windows | Where-Object { $_.title -like '*m3nuxa browser drag fixture*' } | Select-Object -First 1
        if ($targetWindow -and $browserWindow) { break }
        Start-Sleep -Milliseconds 250
    }
    if (!$targetWindow -or !$browserWindow) { throw 'Browser or OLE probe did not open' }
    $screen = [System.Windows.Forms.Screen]::FromHandle([IntPtr]$targetWindow.hwnd)
    if ($screen.Primary) { Write-Host 'Only one screen available to the probe; using its working area.' }
    $work = $screen.WorkingArea; $half = [int]($work.Width / 2)
    [void][BrowserProbeWindows]::MoveWindow([IntPtr]$targetWindow.hwnd,$work.Left,$work.Top,$half,$work.Height,$true)
    [void][BrowserProbeWindows]::MoveWindow([IntPtr]$browserWindow.hwnd,($work.Left+$half),$work.Top,($work.Width-$half),$work.Height,$true)
    Start-Sleep -Seconds 1
    $target = @(Elements "$($targetWindow.hwnd)" | Where-Object { $_.type -eq 'TreeItem' -and $_.name -like '*Drop group*' } | Select-Object -First 1)[0]
    $link = Find-Node $browserWindow.hwnd 'Drag test link'
    $received = Drop-Item $link $target $browserWindow.hwnd
    $imported = @($received.Items[0].Children | Where-Object {
        $_.Name -eq $LinkUrl.Host -and $_.Action.Kind -eq 'OpenItem' -and $_.Action.Path -eq $LinkUrl.OriginalString
    })
    if ($imported.Count -ne 1) {
        if (Test-Path -LiteralPath $env:m3nuxa_OLE_PROBE) { Get-Content -LiteralPath $env:m3nuxa_OLE_PROBE }
        Write-Host ($received | ConvertTo-Json -Depth 10 -Compress)
        throw 'Dropped link was not added to group with its host name and full URL.'
    }
    Write-Host 'PASS: link added with its host name and full URL'
    if ($RequireFavicon) {
        for ($i=0; $i -lt 28; $i++) {
            try { $received = Get-Content -LiteralPath $result -Raw | ConvertFrom-Json }
            catch { Start-Sleep -Milliseconds 400; continue }
            $icon = $received.Items[0].Children | Where-Object { $_.Id -eq $imported[0].Id } | Select-Object -ExpandProperty IconPath
            if ($icon -and (Test-Path -LiteralPath (Join-Path "$PSScriptRoot/bin/ole-checks" $icon) -PathType Leaf)) { break }
            Start-Sleep -Milliseconds 400
        }
        if (!$icon -or !(Test-Path -LiteralPath (Join-Path "$PSScriptRoot/bin/ole-checks" $icon) -PathType Leaf)) { throw 'Dropped link did not get a local favicon.' }
        Write-Host 'PASS: local favicon assigned'
    }
    Activate-Window $browserWindow.hwnd
    $null = Invoke-Winapp @('ui','click','Select sample text','-w',"$($browserWindow.hwnd)",'--json')
    $sample = Find-Node $browserWindow.hwnd 'm3nuxa selected text fixture'
    $received = Drop-Item $sample $target $browserWindow.hwnd
    if (@($received.Items[0].Children | Where-Object { $_.Action.Kind -eq 'InsertText' -and $_.Action.Text -eq 'm3nuxa selected text fixture' }).Count -ne 1) { throw 'Dropped text was not added to group as InsertText' }
    Write-Host 'PASS: text added to group'
} finally {
    Remove-Item Env:m3nuxa_DROP_CHECK,Env:m3nuxa_OLE_PROBE -ErrorAction SilentlyContinue
    if ($probe -and !$probe.HasExited) { Stop-Process -Id $probe.Id -ErrorAction SilentlyContinue }
    if ($browserProcess -and !$browserProcess.HasExited) { Stop-Process -Id $browserProcess.Id -ErrorAction SilentlyContinue }
    $resolvedRoot = (Resolve-Path -LiteralPath $root).Path
    if ([IO.Path]::GetDirectoryName($resolvedRoot) -eq (Resolve-Path -LiteralPath $env:TEMP).Path.TrimEnd('\')) {
        Remove-Item -LiteralPath $resolvedRoot -Recurse -Force -ErrorAction SilentlyContinue
    }
}
