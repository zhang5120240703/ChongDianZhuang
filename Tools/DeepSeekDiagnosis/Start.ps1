param([switch]$LocalOnly)

$previousMode = $env:DEEPSEEK_LOCAL_ONLY
try {
    if ($LocalOnly) {
        $env:DEEPSEEK_LOCAL_ONLY = "1"
    }

    dotnet run --project (Join-Path $PSScriptRoot 'DeepSeekDiagnosis.csproj') --no-launch-profile
} finally {
    $env:DEEPSEEK_LOCAL_ONLY = $previousMode
}
