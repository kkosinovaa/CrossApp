$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Read-Source($path) { [IO.File]::ReadAllText((Join-Path $PSScriptRoot $path)) }
function Write-Source($path, $value) { [IO.File]::WriteAllText((Join-Path $PSScriptRoot $path), $value, $utf8) }
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed ($LASTEXITCODE)" } }
$programPath = 'src/Cli/Program.cs'
$storePath = 'src/Core/Storage/FileOrderStore.cs'
$projectPath = 'src/Cli/Cli.csproj'
$lab8Path = 'src/Cli/Lab08Runner.cs'
foreach ($p in @($programPath,$storePath,$projectPath,$lab8Path,'src/Core/Services/OrderService.Lab08.cs')) {
    if (!(Test-Path $p)) { throw "Missing $p. Extract in the CrossApp root after lab 08." }
}
$program = Read-Source $programPath
$store = Read-Source $storePath
$lab8 = Read-Source $lab8Path
$project = Read-Source $projectPath
# Validate and prepare patches before writing to existing files.
if ($program -notmatch 'Cli\.Lab09Runner\.IsCommand') {
    $marker = [regex]::Match($program,'(?m)^\s*if\s*\(args\.Contains\("--lab08"\)\)')
    if (!$marker.Success) { throw 'Lab08 entry point not found in Program.cs.' }
    $snippet = "`r`nif (Cli.Lab09Runner.IsCommand(args))`r`n{`r`n    await Cli.Lab09Runner.RunAsync(args);`r`n    return;`r`n}`r`n"
    $program = $program.Insert($marker.Index,$snippet)
}
$pathPattern = 'Path\.Combine\(\s*AppContext\.BaseDirectory\s*,\s*"data"\s*,\s*"orders\.json"\s*\)'
if ($program -notmatch 'Cli\.Lab09Configuration\.Load\(args\)\.DataFile' -and $program -notmatch $pathPattern) { throw 'Cannot locate StoreFactory data path.' }
$program = $program -replace $pathPattern,'Cli.Lab09Configuration.Load(args).DataFile'
$lab8 = $lab8 -replace $pathPattern,'Cli.Lab09Configuration.Load(args).DataFile'
if ($store -notmatch 'public\s+void\s+Export\s*\(') {
    $optPattern = '(?s)(private\s+static\s+readonly\s+JsonSerializerOptions\s+Options\s*=\s*new\(\)\s*\{).*?(\};)'
    if ($store -notmatch $optPattern) { throw 'Cannot locate FileOrderStore JSON options.' }
    $store = $store -replace $optPattern, ('$1' + "`r`n        WriteIndented = true,`r`n        PropertyNamingPolicy = JsonNamingPolicy.CamelCase,`r`n        PropertyNameCaseInsensitive = true,`r`n        Encoder = System.Text.Encodings.Web.JavaScriptEncoder.UnsafeRelaxedJsonEscaping`r`n    " + '$2')
    $writePattern = 'File\.WriteAllText\(\s*_path\s*,\s*JsonSerializer\.Serialize\(dtos\s*,\s*Options\)\s*\);'
    if ($store -notmatch $writePattern) { throw 'Cannot locate direct FileOrderStore write.' }
    $store = $store -replace $writePattern, @'
var tmp = _path + ".tmp";
        try
        {
            File.WriteAllText(tmp, JsonSerializer.Serialize(dtos, Options));
            File.Move(tmp, _path, overwrite: true);
        }
        finally
        {
            if (File.Exists(tmp)) File.Delete(tmp);
        }
'@
    $store = $store -replace '(private\s+void\s+Flush\s*\(\))',("public void Export()`r`n    {`r`n        EnsureLoaded();`r`n        Flush();`r`n    }`r`n`r`n    " + '$1')
}
if ($project -notmatch 'appsettings\*\.json') {
    $project = $project -replace '</Project>', @'
  <ItemGroup>
    <None Update="appsettings*.json" CopyToOutputDirectory="PreserveNewest" CopyToPublishDirectory="PreserveNewest" />
  </ItemGroup>
</Project>
'@
}
$backup = Join-Path ([IO.Path]::GetTempPath()) ('CrossApp-Lab09-backup-' + [guid]::NewGuid().ToString('N'))
New-Item -ItemType Directory -Path $backup | Out-Null
foreach ($p in @($programPath,$storePath,$projectPath,$lab8Path,'README.md','.gitignore','src/Cli/appsettings.json','src/Cli/appsettings.Development.json')) {
    if (Test-Path $p) { $dest = Join-Path $backup $p; New-Item -ItemType Directory -Force (Split-Path $dest) | Out-Null; Copy-Item $p $dest }
}
Write-Host "Backup: $backup"
Write-Source $programPath $program
Write-Source $storePath $store
Write-Source $lab8Path $lab8
Write-Source $projectPath $project
# Merge required configuration keys into any existing CLI settings, retaining unrelated keys.
function Merge-Settings($target,$defaults) {
    foreach ($prop in $defaults.PSObject.Properties) {
        $existing = $target.PSObject.Properties[$prop.Name]
        if ($null -eq $existing) { $target | Add-Member -NotePropertyName $prop.Name -NotePropertyValue $prop.Value }
        elseif ($prop.Value -is [pscustomobject] -and $existing.Value -is [pscustomobject]) { Merge-Settings $existing.Value $prop.Value }
    }
}
foreach ($name in @('appsettings.json','appsettings.Development.json')) {
    $target = "src/Cli/$name"
    $defaultText = Read-Source "lab09-config/$name"
    if (Test-Path $target) {
        $obj = (Read-Source $target) | ConvertFrom-Json
        Merge-Settings $obj ($defaultText | ConvertFrom-Json)
        Write-Source $target ($obj | ConvertTo-Json -Depth 20)
    } else { Write-Source $target $defaultText }
}
$packages = @('Microsoft.Extensions.Configuration','Microsoft.Extensions.Configuration.Json','Microsoft.Extensions.Configuration.EnvironmentVariables','Microsoft.Extensions.Configuration.Binder','Microsoft.Extensions.Configuration.UserSecrets','Microsoft.Extensions.Configuration.CommandLine')
foreach ($package in $packages) {
    if ((Read-Source $projectPath) -notmatch ('Include="' + [regex]::Escape($package) + '"')) {
        Run-Dotnet add $projectPath package $package --version '10.*'
    }
}
if ((Read-Source $projectPath) -notmatch '<UserSecretsId>') { Run-Dotnet user-secrets init --project $projectPath }
$secrets = & dotnet user-secrets list --project $projectPath
if ($LASTEXITCODE -ne 0) { throw 'Cannot read user-secrets.' }
if (($secrets -join "`n") -notmatch '(?m)^Integration:ApiKey\s*=') {
    Run-Dotnet user-secrets set 'Integration:ApiKey' 'local-dev-key' --project $projectPath
}
$secrets = $null
if (!(Test-Path '.gitignore')) { Write-Source '.gitignore' '' }
$ignore = Read-Source '.gitignore'
if ($ignore -notmatch '(?m)^data/\s*$') { Write-Source '.gitignore' ($ignore + "`r`ndata/`r`n") }
if (Test-Path 'README.md') {
    $readme = Read-Source 'README.md'
    if ($readme -notmatch '## Lab 09') { Write-Source 'README.md' ($readme + "`r`n`r`n" + (Read-Source 'LAB09.md')) }
}
Run-Dotnet build
Run-Dotnet test
Write-Host 'Lab 09 installed. Run: dotnet run --project src/Cli --framework net10.0 -- export --seed' -ForegroundColor Green
