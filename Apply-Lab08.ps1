$ErrorActionPreference = 'Stop'
Set-Location $PSScriptRoot
$utf8 = New-Object System.Text.UTF8Encoding($false)
function Read-Source($path) { [IO.File]::ReadAllText((Join-Path $PSScriptRoot $path)) }
function Write-Source($path, $value) { [IO.File]::WriteAllText((Join-Path $PSScriptRoot $path), $value, $utf8) }
function Run-Dotnet { & dotnet @args; if ($LASTEXITCODE -ne 0) { throw "dotnet failed ($LASTEXITCODE)" } }
$servicePath = 'src/Core/Services/OrderService.cs'
$programPath = 'src/Cli/Program.cs'
if (!(Test-Path $servicePath) -or !(Test-Path $programPath)) { throw 'Extract ZIP into the CrossApp root (next to src and solution).' }
$service = Read-Source $servicePath
$program = Read-Source $programPath
if ($service -notmatch 'public\s+sealed\s+(?:partial\s+)?class\s+OrderService\b') { throw 'Unexpected OrderService declaration.' }
if ($service -match '\bImportAsync\s*\(') { throw 'OrderService already contains ImportAsync. Do not install twice over an independent implementation.' }
$service = $service -replace 'public\s+sealed\s+class\s+OrderService\b', 'public sealed partial class OrderService'
$service = $service -replace 'new InvalidOperationException\s*\(', 'new DomainException('
if ($program -notmatch 'Cli\.Lab08Runner\.RunAsync') {
    $m = [regex]::Matches($program, '(?m)^\s*(?:global\s+)?using\s+(?:static\s+)?[\w.]+\s*;[^\S\r\n]*')
    if ($m.Count -eq 0) { throw 'Cannot locate using directives in Program.cs.' }
    # Only use the first group of top-level imports, before the first executable statement.
    $leading = [regex]::Match($program, '\A(?:\s*(?:(?:global\s+)?using\s+[^;\r\n]+;|//[^\r\n]*))*')
    if (!$leading.Success -or $leading.Length -eq 0) { throw 'Cannot locate top-level imports.' }
    $snippet = "`r`n`r`nif (args.Contains(`"--lab08`"))`r`n{`r`n    await Cli.Lab08Runner.RunAsync(args);`r`n    return;`r`n}`r`n`r`n"
    $program = $program.Insert($leading.Length, $snippet)
}
if (!(Test-Path 'src/Core/DomainException.cs')) {
    Write-Source 'src/Core/DomainException.cs' @'
namespace Core;

public sealed class DomainException : InvalidOperationException
{
    public DomainException(string message) : base(message) { }
    public DomainException(string message, Exception inner) : base(message, inner) { }
}
'@
}
Write-Source $servicePath $service
Write-Source $programPath $program
foreach ($path in @('src/Core/Domain/Order.cs','src/Core/Domain/OrderPolicy.cs','src/Core/Storage/InMemoryOrderStore.cs','src/Core/Storage/FileOrderStore.cs','src/Core/Storage/CachingOrderStore.cs')) {
    if (Test-Path $path) {
        $code = Read-Source $path
        $code = $code -replace 'new InvalidOperationException\s*\(', 'new DomainException('
        Write-Source $path $code
    }
}
$testProject = 'tests/Core.Tests/Core.Tests.csproj'
if (!(Test-Path $testProject)) {
    Run-Dotnet new xunit -n Core.Tests -o tests/Core.Tests -f net10.0
    Run-Dotnet add $testProject reference src/Core/Core.csproj
}
$solution = Get-ChildItem -File | Where-Object { $_.Extension -in '.slnx','.sln' } | Select-Object -First 1
if (!$solution) { throw 'Solution file not found.' }
if ((Read-Source $solution.Name) -notmatch 'Core\.Tests\.csproj') { Run-Dotnet sln $solution.Name add $testProject }
if (Test-Path 'README.md') {
    $readme = Read-Source 'README.md'
    if ($readme -notmatch '## Lab 08') {
        Write-Source 'README.md' ($readme + "`r`n`r`n" + (Read-Source 'LAB08.md'))
    }
}
Run-Dotnet build
Run-Dotnet test
Write-Host 'Lab 08 installed. Run: dotnet run --project src/Cli --framework net10.0 -- --lab08' -ForegroundColor Green
