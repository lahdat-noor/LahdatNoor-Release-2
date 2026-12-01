param(
    [string] $UnityEditor = 'C:/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor',
    [string] $OutputDirectory,
    [ValidateSet('Regression', 'Preview', 'Days', 'StartQiyam', 'StartTaraweeh', 'StartFard', 'StartMixed', 'Robustness', 'HeavyDb')]
    [string] $Batch = 'Regression'
)

$ErrorActionPreference = 'Stop'
$root = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
if (!$OutputDirectory) {
    $OutputDirectory = Join-Path $root 'Temp/KhatmahCompletionMatrix'
    if ($Batch -ne 'Regression') { $OutputDirectory = Join-Path $OutputDirectory $Batch }
}
$directory = (New-Item -ItemType Directory -Force $OutputDirectory).FullName
$data = Join-Path $UnityEditor 'Data'
$framework = Join-Path $data 'MonoBleedingEdge/lib/mono/4.5'
$json = Get-ChildItem (Join-Path $root 'Library/PackageCache/com.unity.nuget.newtonsoft-json*/Runtime/Newtonsoft.Json.dll') | Select-Object -First 1
if (!$json) { throw 'Unity Newtonsoft package is missing from Library/PackageCache.' }
Copy-Item $json.FullName, (Join-Path $framework 'Mono.Data.Sqlite.dll') -Destination $directory
$sqlite = Join-Path $env:WINDIR 'System32/winsqlite3.dll'
('<configuration><dllmap dll="sqlite3" target="{0}" /></configuration>' -f $sqlite) |
    Set-Content (Join-Path $directory 'Mono.Data.Sqlite.dll.config')

function Get-SourceSection([string] $Source, [string] $First, [string] $Last) {
    $start = $Source.IndexOf($First)
    if ($start -lt 0) { throw "Production section not found: $First" }
    $end = $Source.IndexOf($Last, $start)
    if ($end -le $start) { throw "End of production section not found: $Last" }
    $Source.Substring($start, $end - $start)
}

# Run the production decision and confirmation methods with substitute UI and network state.
$monthly = Get-Content (Join-Path $root 'Assets/Prefabs/MonthlySchedule/MonthlyScheduleUI.cs') -Raw
$flowSections = @(
    Get-SourceSection $monthly '    public bool IsPrayerUsedByAnotherKhatmah(' '    private bool CanAddAnotherKhatmah('
    Get-SourceSection $monthly '    private sealed class PreparedKhatmahDownload' '    private string BuildKhatmahSummary('
    Get-SourceSection $monthly '    internal bool IsFirstTaraweehAvailable(' '    private void FocusInvalidKhatmah('
    Get-SourceSection $monthly '    private string KhatmahFingerprint(' '    private bool HasHeavyReading('
    Get-SourceSection $monthly '    private (long mosqueId' '    public void ApplyRamadanEvaluation('
) -join [Environment]::NewLine
$conflictSource = @"
using System;
using System.Collections.Generic;
using System.Globalization;
public partial class ConflictFixture
{
    public int MonthDays;
    public KhatmahCardUI[] Cards;
    private int GetRamadanDayCount() => MonthDays;
    private KhatmahCardUI[] GetActiveKhatmahCards() => Cards;
$flowSections
}
"@
$conflictPath = Join-Path $directory 'ConflictFixture.cs'
$conflictSource | Set-Content $conflictPath -Encoding utf8BOM

$card = Get-Content (Join-Path $root 'Assets/Prefabs/Khatmah/KhatmahCardUI.cs') -Raw
$cardSections = @(
    Get-SourceSection $card '    public void SetDistributionValidation(' '    [SerializeField] private Color invalidBorderColor'
    Get-SourceSection $card '    private KhatmahFeasibilityValidator.Result CheckCurrentFeasibility(' '    private int selectedLightFardPages'
    Get-SourceSection $card '    public bool IsBasicSetupValid(' '    private static void SetFeedback('
    Get-SourceSection $card '    private void NormalizeDraftDays(' '    private void IncreaseStartDay('
    Get-SourceSection $card '    public void ResetDistributionValidation(' '    private void TraceDayButton('
) -join [Environment]::NewLine
$cardSource = @"
public partial class KhatmahCardUI
{
$cardSections
}
"@
$cardPath = Join-Path $directory 'CardValidationFixture.cs'
$cardSource | Set-Content $cardPath -Encoding utf8BOM

$names = 'KhatmahDistributionConfig','KhatmahReadingSlot','KhatmahDistributionEngine',
    'KhatmahQuranDistributionEngine','KhatmahRakahDistributionEngine','KhatmahFeasibilityValidator',
    'KhatmahScheduleSaveManager'
$production = $names | ForEach-Object { Join-Path $root "Assets/Prefabs/Khatmah/$_.cs" }
$options = @()
if ($Batch -eq 'HeavyDb') {
    $options += '/define:ACTUAL_DB'
    $production += Join-Path $root 'Assets/Authentication/Scripts/Broadcast/DatabaseManager.cs'
}
$exe = Join-Path $directory 'CompletionMatrix.exe'
& "$data/NetCoreRuntime/dotnet.exe" "$data/DotNetSdkRoslyn/csc.dll" /nologo /noconfig /nostdlib /codepage:1256 `
    "/r:$framework/mscorlib.dll" "/r:$framework/System.dll" "/r:$framework/System.Core.dll" `
    "/r:$framework/System.Data.dll" "/r:$framework/Mono.Data.Sqlite.dll" "/r:$($json.FullName)" `
    "/r:$framework/Facades/netstandard.dll" `
    "/out:$exe" "$PSScriptRoot/RuntimeAdapters.cs" "$PSScriptRoot/CompletionMatrix.cs" `
    "$PSScriptRoot/DownloadFlowFixture.cs" "$PSScriptRoot/RobustnessMatrix.cs" $conflictPath $cardPath @options @production
if ($LASTEXITCODE -ne 0) { exit $LASTEXITCODE }
& "$data/MonoBleedingEdge/bin/mono.exe" $exe (Join-Path $root 'Assets/StreamingAssets/quran.db') $directory $Batch
exit $LASTEXITCODE
