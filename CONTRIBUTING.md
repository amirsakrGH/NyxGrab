# Contributing

Thanks for helping! Bug reports and pull requests are welcome.

1. Fork, then create a branch from `main`.
2. `powershell -ExecutionPolicy Bypass -File scripts\fetch-tools.ps1`, then `dotnet build`.
3. Run `dotnet test tests\NyxGrab.Tests --filter "Category!=Network"` before opening a PR (CI runs the same).
4. Keep changes focused: one fix or feature per PR, with a test when you add logic.

UI strings live in `src/NyxGrab/Resources/Strings.ar.xaml` and `Strings.en.xaml`; add every new string to both.
