# Розрахунок пені та штрафу

- PenaltyApp.Web      — Blazor WebAssembly (сайт/PWA для ПК і телефона)
- PenaltyApp.Desktop  — Windows-застосунок (WPF + WebView2), показує ту саму веб-частину локально
- build-desktop.ps1   — збирає все; installer.iss — скрипт інсталятора (Inno Setup 6)

Рішення: `dotnet new sln -n PenaltyApp`, потім
`dotnet sln add PenaltyApp.Web/PenaltyApp.Web.csproj PenaltyApp.Desktop/PenaltyApp.Desktop.csproj`

## Сайт на GitHub Pages (для телефона)

Workflow `.github/workflows/pages.yml` при кожному push у `main` збирає `PenaltyApp.Web`
і публікує його на `https://<користувач>.github.io/<репозиторій>/`.
Шлях `<base href>` підставляється автоматично з назви репозиторію.

Один раз після створення репозиторію: **Settings → Pages → Build and deployment → Source: GitHub Actions**.

На телефоні сайт можна додати на головний екран («Додати на початковий екран») — він працює як застосунок.
Документ за замовчуванням: A4, книжкова орієнтація; зберігається у PDF або Word (.docx).
