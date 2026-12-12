# Combine the two self-contained Release MSIX packages for Store product 9PGSWBCSXK32.
param(
    [Parameter(Mandatory)][string]$MakeAppx,
    [string]$Packages = "$PSScriptRoot/TokenViewerExtension/AppPackages",
    [string]$Destination = "$PSScriptRoot/TokenViewerExtension/AppPackages"
)
$ErrorActionPreference = 'Stop'
$version = ([xml](Get-Content "$PSScriptRoot/TokenViewerExtension/Package.appxmanifest" -Raw)).Package.Identity.Version
if ($version -notmatch '^\d+\.\d+\.\d+\.0$') { throw 'Expected a Store version ending in .0' }
$stage = Join-Path $Destination ("bundle-" + [guid]::NewGuid().ToString("N"))
New-Item -ItemType Directory -Path $stage -Force | Out-Null
foreach ($arch in 'x64','arm64') {
    $name = "TokenViewerExtension_${version}_$arch.msix"
    $files = @(Get-ChildItem -Path $Packages -Filter $name -File -Recurse | Where-Object { $_.DirectoryName -notmatch 'bundle-[a-f0-9]{32}' })
    if ($files.Count -ne 1) { throw "Expected exactly one $name" }
    $file = $files[0]
    $zip = [IO.Compression.ZipFile]::OpenRead($file.FullName)
    try {
        $reader = [IO.StreamReader]::new($zip.GetEntry('AppxManifest.xml').Open())
        try { $pkg = ([xml]$reader.ReadToEnd()).Package } finally { $reader.Dispose() }
        $id = $pkg.Identity
        if ($id.Name -ne 'uwu9039.TokenViewerExtension' -or $id.Publisher -ne 'CN=29993E04-B412-4F43-B8E5-2F7E56BD908C' -or
            $id.Version -ne $version -or $id.ProcessorArchitecture -ne $arch) { throw "Store identity mismatch in $name" }
        $server = $pkg.SelectSingleNode(".//*[local-name()='ExeServer']")
        $extension = $pkg.SelectSingleNode(".//*[local-name()='AppExtension']")
        $clsid = '24e5fecd-2dc1-4f0a-9b02-350545898591'
        if ($extension.Name -ne 'com.microsoft.commandpalette' -or $server.Arguments -ne '-RegisterProcessAsComServer' -or
            $server.Class.Id -ne $clsid -or $extension.Properties.CmdPalProvider.Activation.CreateInstance.ClassId -ne $clsid) { throw 'COM activation mismatch' }
        foreach ($entry in 'TokenViewerExtension.exe','coreclr.dll','Microsoft.CommandPalette.Extensions.dll','System.Security.Cryptography.ProtectedData.dll','resources.pri') {
            if (!$zip.GetEntry($entry)) { throw "Missing $entry" }
        }
    } finally { $zip.Dispose() }
    Copy-Item -LiteralPath $file.FullName -Destination $stage
}
$output = Join-Path $Destination "TokenViewerExtension_$version.msixbundle"
& $MakeAppx bundle /o /d $stage /p $output /bv $version
if ($LASTEXITCODE) { throw 'Bundle failed' }
Get-FileHash -LiteralPath $output -Algorithm SHA256
