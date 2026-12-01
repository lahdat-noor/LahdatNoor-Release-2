param(
    [string]$Python = 'C:/Users/ADMIN/Server/lahdat-noor-quran-server/diagnostics/controlled_initial_lock/runtime/venv/Scripts/python.exe',
    [string]$UnityData = 'C:/Program Files/Unity/Hub/Editor/6000.0.68f1/Editor/Data'
)
$ErrorActionPreference = 'Stop'
$project = (Resolve-Path (Join-Path $PSScriptRoot '../..')).Path
Push-Location $project
try {
    & $Python -B (Join-Path $PSScriptRoot 'prepare_tests.py')
    if ($LASTEXITCODE -ne 0) { throw 'Source extraction failed' }
    $json = Get-ChildItem -LiteralPath (Join-Path $project 'Library/PackageCache') -Filter Newtonsoft.Json.dll -Recurse |
        Where-Object { $_.FullName -match 'nuget.newtonsoft-json.*Runtime' } | Select-Object -First 1
    if ($null -eq $json) { throw 'Restore Unity packages before running these checks' }
    Copy-Item -LiteralPath $json.FullName -Destination (Join-Path $PSScriptRoot 'Newtonsoft.Json.dll')
    $mono = Join-Path $UnityData 'MonoBleedingEdge/bin/mono.exe'
    $compiler = Join-Path $UnityData 'MonoBleedingEdge/lib/mono/4.5/csc.exe'
    & $mono $compiler /nologo /define:UNITY_ANDROID ('/r:' + $json.FullName) `
        ('/r:' + (Join-Path $UnityData 'MonoBleedingEdge/lib/mono/4.5/Facades/netstandard.dll')) `
        ('/out:' + (Join-Path $PSScriptRoot 'ShutdownTests.exe')) `
        (Join-Path $PSScriptRoot 'ShutdownTests.cs') (Join-Path $PSScriptRoot 'GeneratedMethods.cs') `
        'Assets/Authentication/Scripts/Broadcast/ImamBroadcastShutdown.cs' *> (Join-Path $PSScriptRoot 'TEST_COMPILE.log')
    if ($LASTEXITCODE -ne 0) { Get-Content (Join-Path $PSScriptRoot 'TEST_COMPILE.log'); throw 'Harness compilation failed' }
    & $mono (Join-Path $PSScriptRoot 'ShutdownTests.exe') *> (Join-Path $PSScriptRoot 'TEST_RESULTS.log')
    if ($LASTEXITCODE -ne 0) { Get-Content (Join-Path $PSScriptRoot 'TEST_RESULTS.log'); throw 'Shutdown regression failed' }
    Get-Content (Join-Path $PSScriptRoot 'TEST_RESULTS.log')
    & (Join-Path $UnityData 'NetCoreRuntime/dotnet.exe') (Join-Path $UnityData 'DotNetSdkRoslyn/csc.dll') `
        '@Tools/BroadcastShutdown/compile_current.rsp' *> (Join-Path $PSScriptRoot 'UNITY_COMPILE.log')
    if ($LASTEXITCODE -ne 0) { Get-Content (Join-Path $PSScriptRoot 'UNITY_COMPILE.log'); throw 'Application compilation failed' }
    Write-Output 'PASS current Unity application compilation (existing warnings recorded in UNITY_COMPILE.log).'
}
finally { Pop-Location }
