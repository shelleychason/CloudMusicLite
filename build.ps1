[CmdletBinding()]
param(
    [string]$PackagePath,
    [string]$OutputDirectory
)

$ErrorActionPreference = 'Stop'
if (-not $PSBoundParameters.ContainsKey('OutputDirectory')) {
    $OutputDirectory = Join-Path $PSScriptRoot 'dist'
}
$version = '1.0.3650.58'
$packageHash = '911A472128C82AC8BAA0C486C23342CC9DD6E7DC50D754E676726642CA065C60'
$compiler = Join-Path $env:WINDIR 'Microsoft.NET\Framework64\v4.0.30319\csc.exe'
if (-not (Test-Path -LiteralPath $compiler)) {
    throw 'The x64 .NET Framework C# compiler is required.'
}
$src = Join-Path $PSScriptRoot 'src'
$notices = Join-Path $PSScriptRoot 'third-party\WebView2'
$temp = [IO.Directory]::CreateDirectory((Join-Path ([IO.Path]::GetTempPath()) ([guid]::NewGuid().ToString('N')))).FullName
try {
    if (-not $PackagePath) {
        $PackagePath = Join-Path $temp 'webview2.nupkg'
        $uri = "https://api.nuget.org/v3-flatcontainer/microsoft.web.webview2/$version/microsoft.web.webview2.$version.nupkg"
        [Net.ServicePointManager]::SecurityProtocol = [Net.ServicePointManager]::SecurityProtocol -bor [Net.SecurityProtocolType]::Tls12
        Invoke-WebRequest -UseBasicParsing -Uri $uri -OutFile $PackagePath
    }
    $package = (Get-Item -LiteralPath $PackagePath).FullName
    if ((Get-FileHash -Algorithm SHA256 -LiteralPath $package).Hash -ne $packageHash) {
        throw "Unexpected package hash for Microsoft.Web.WebView2 $version."
    }
    Add-Type -AssemblyName System.IO.Compression.FileSystem
    $archive = [IO.Compression.ZipFile]::OpenRead($package)
    try {
        foreach ($entry in @('lib/net462/Microsoft.Web.WebView2.Core.dll',
                             'lib/net462/Microsoft.Web.WebView2.WinForms.dll',
                             'build/native/x64/WebView2Loader.dll')) {
            $item = $archive.GetEntry($entry)
            [IO.Compression.ZipFileExtensions]::ExtractToFile($item, (Join-Path $temp $item.Name))
        }
    } finally { $archive.Dispose() }

    $core = Join-Path $temp 'Microsoft.Web.WebView2.Core.dll'
    $forms = Join-Path $temp 'Microsoft.Web.WebView2.WinForms.dll'
    $loader = Join-Path $temp 'WebView2Loader.dll'
    $icon = Join-Path $src 'CloudMusicLite.ico'
    $output = Join-Path $temp 'CloudMusicLite.exe'
    $options = @(
        '/nologo', '/target:winexe', '/platform:x64', '/optimize+', '/codepage:65001',
        "/out:$output", "/win32icon:$icon", "/win32manifest:$src\app.manifest",
        '/r:System.Drawing.dll', '/r:System.Windows.Forms.dll', '/r:Microsoft.VisualBasic.dll',
        "/r:$core", "/r:$forms",
        "/resource:$icon,CloudMusicLite.ico",
        "/resource:$core,Microsoft.Web.WebView2.Core.dll",
        "/resource:$forms,Microsoft.Web.WebView2.WinForms.dll",
        "/resource:$loader,WebView2Loader.dll",
        "/resource:$notices\LICENSE.txt,WebView2-LICENSE.txt",
        "/resource:$notices\NOTICE.txt,WebView2-NOTICE.txt",
        "$src\CloudMusicLite.cs", "$src\BundledWebView.cs"
    )
    & $compiler @options
    if ($LASTEXITCODE -ne 0) { throw "Build failed with exit code $LASTEXITCODE." }
    $directory = New-Item -ItemType Directory -Force -Path $OutputDirectory
    Copy-Item -LiteralPath $output -Destination $directory.FullName
    Write-Output (Join-Path $directory.FullName 'CloudMusicLite.exe')
} finally {
    foreach ($file in [IO.Directory]::EnumerateFiles($temp)) { [IO.File]::Delete($file) }
    [IO.Directory]::Delete($temp)
}
