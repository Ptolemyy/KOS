[CmdletBinding()]
param(
    [Parameter(Mandatory=$true)][string]$KspDir,
    [string]$OutDir = (Join-Path $PSScriptRoot "src\kOS\bin\LocalFix"),
    [string]$Compiler,
    [switch]$Test
)

$ErrorActionPreference = 'Stop'
if (-not $Compiler) {
    $locator = Join-Path ${env:ProgramFiles(x86)} 'Microsoft Visual Studio\Installer\vswhere.exe'
    if (Test-Path -LiteralPath $locator) {
        $Compiler = & $locator -latest -products '*' -requires Microsoft.Component.MSBuild -find 'MSBuild\Current\Bin\Roslyn\csc.exe' | Select-Object -First 1
    }
}
if (-not $Compiler) { throw "Supply -Compiler with the full path to Roslyn csc.exe." }

$KspDir = (Resolve-Path -LiteralPath $KspDir).Path
$managed = Join-Path $KspDir 'KSP_x64_Data\Managed'
$plugins = Join-Path $KspDir 'GameData\kOS\Plugins'
$source = Join-Path $PSScriptRoot 'src\kOS'
$OutDir = [IO.Path]::GetFullPath($OutDir)
if ($OutDir.StartsWith("$KspDir\", [StringComparison]::OrdinalIgnoreCase) -or $OutDir -eq $KspDir) {
    throw 'Choose an output directory outside the game installation.'
}
[void][IO.Directory]::CreateDirectory($OutDir)
[xml]$project = Get-Content -LiteralPath (Join-Path $source 'kOS.csproj') -Raw
$references = @((Join-Path $plugins 'kOS.Safe.dll'), (Join-Path $managed 'mscorlib.dll'))
foreach ($item in $project.Project.ItemGroup.Reference) {
    if (!$item.Include) { continue }
    $name = $item.Include.Split(',')[0] + '.dll'
    if ($item.Include -in @('System.Data', 'System.Data.DataSetExtensions', 'System.Xml.Linq')) { continue }
    if ($name -eq 'ICSharpCode.SharpZipLib.dll') {
        $references += Join-Path $plugins $name
    } else {
        $references += Join-Path $managed $name
    }
}
$files = foreach ($item in $project.Project.ItemGroup.Compile) {
    if ($item.Include) { Join-Path $source $item.Include }
}
foreach ($path in $references + $files) {
    if (!(Test-Path -LiteralPath $path -PathType Leaf)) { throw "Missing input $path" }
}
$target = Join-Path $OutDir 'kOS.dll'
$flags = @('/nologo', '/deterministic+', '/optimize+', '/warn:4', '/codepage:65001')
$refs = $references | ForEach-Object { "/reference:$_" }
& $Compiler @flags /target:library /nostdlib+ /noconfig /define:TRACE "/out:$target" @refs @files
if ($LASTEXITCODE -ne 0) { throw "kOS build failed." }
Get-FileHash -LiteralPath $target -Algorithm SHA256

if ($Test) {
    $tests = Join-Path $OutDir 'VoiceAndSettingsTests.exe'
    $inputs = @(
        (Join-Path $PSScriptRoot 'tests\VoiceAndSettingsTests.cs'),
        (Join-Path $source 'Sound\Voice.cs'),
        (Join-Path $source 'PluginSettings.cs'),
        (Join-Path $PSScriptRoot 'src\kOS.Safe\Sound\IVoice.cs'),
        (Join-Path $PSScriptRoot 'src\kOS.Safe\Sound\IProceduralSoundWave.cs')
    )
    & $Compiler @flags /target:exe "/out:$tests" @inputs
    if ($LASTEXITCODE -ne 0) { throw 'Test build failed.' }
    & $tests
    if ($LASTEXITCODE -ne 0) { throw 'Regression tests failed.' }
}

