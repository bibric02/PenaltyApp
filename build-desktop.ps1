# Збірка настільного застосунку для Windows. Запускати з кореня рішення (PowerShell).
$ErrorActionPreference = "Stop"
$root = $PSScriptRoot

Write-Host "1/3 Публікація веб-частини..."
dotnet publish "$root\PenaltyApp.Web\PenaltyApp.Web.csproj" -c Release -o "$root\publish\web"

Write-Host "2/3 Копіювання у настільний проєкт..."
Remove-Item "$root\PenaltyApp.Desktop\web" -Recurse -Force -ErrorAction SilentlyContinue
Copy-Item "$root\publish\web\wwwroot" "$root\PenaltyApp.Desktop\web" -Recurse

Write-Host "3/3 Збірка застосунку Windows..."
Remove-Item "$root\publish\desktop" -Recurse -Force -ErrorAction SilentlyContinue
dotnet publish "$root\PenaltyApp.Desktop\PenaltyApp.Desktop.csproj" -c Release -r win-x64 --self-contained true -o "$root\publish\desktop"

$iscc = "${env:ProgramFiles(x86)}\Inno Setup 6\ISCC.exe"
if (Test-Path $iscc) {
    Write-Host "Створення інсталятора..."
    & $iscc "$root\installer.iss"
    Write-Host "Готово: $root\dist\PenaltyApp-Setup.exe"
} else {
    Write-Host "Готово: $root\publish\desktop\PenaltyApp.exe"
    Write-Host "Щоб отримати інсталятор, встановіть Inno Setup 6 (jrsoftware.org) і запустіть скрипт ще раз."
}
