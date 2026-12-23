# CLAUDE.md

Ungdomsseriepoäng (`usp`) calculates and shows live club standings for Stockholm's youth orienteering series.
It is a .NET 10 command-line application that hosts a Blazor Server web page (default port 8880).

## Usage scenarios

1. **During a competition:** calculates the current standings and shows them to the speaker and the audience.
   - The competition is run with OLA or MeOS on a LAN that may or may not be connected to the internet.
   - Do not make this scenario depend on internet access, e.g., by loading scripts, styles or fonts from a CDN.
2. **After a competition:** calculates the final score and extracts data for aggregation with the other competitions
   in the series.
   - The results are first uploaded from OLA or MeOS to Eventor. The program then gets the final results from Eventor.
   - The data is extracted as CSV from `/teams` and `/participants`.

## Commands

```
dotnet build UspApp.sln
dotnet test UspApp.sln
dotnet test ResultCalcTests --filter "FullyQualifiedName~PointsCalcTest"
dotnet run --project Usp                      # simulated competition, no setup needed
dotnet run --project Usp -- --source meos --meossim   # replay recorded MeOS posts
./coverage.ps1                                # tests with coverage, opens an HTML report
```

After one build, the test projects can run in parallel with `dotnet test <project> --no-build`.

## Structure

- `ResultCalc`: result sources, points calculation and services. No web dependencies.
  - Each source (Simulator, Meos, Ola, Liveresultat, IofXml, Eventor) has its own folder and implements `IResultSource`.
  - `PointsCalcNormal` and `PointsCalcFinal` implement the two sets of scoring rules, on top of `PointsCalcBase`.
  - `ResultService` polls the source on a timer and raises `OnNewResults` when the standings change.
- `Common`: command-line options (`Options.cs`), mapped to `ResultCalc.Configuration`.
- `Usp`: web host, Blazor pages, HTTP endpoints (`/meos`, `/teams`, `/participants`) and the MeOS replay simulator.
- `TestData`: recorded MeOS data from the 2026 final, also used by `Usp` at runtime.
- `CommonTest`, `ResultCalcTests`, `TestDataTests`, `UspTests`: tests. `UspTests` has no tests yet.

A new result source needs an `IResultSource` class, a value in `Source.cs`, registration in
`ResultCalc/ServiceCollectionExtensions.cs`, and any options in `Options.cs` and `Configuration.cs`.

## Conventions

- Tests use MSTest, AwesomeAssertions (not FluentAssertions) and Moq.
- Use `async`/`await` all the way; do not block with `.Result` or `.Wait()`.
- Get the time from the injected `TimeProvider`, not `DateTime.Now`. The simulators depend on it.
- Use American English in code, comments, commit messages, pull requests and this file (e.g., "behavior", "color").
- The README and the web page are in Swedish.
- When command-line options, URL parameters or visible behavior change, update `README.md` in Swedish.
- Do not hand-edit generated files: `ResultCalc/IofXml/IOF.cs` (see `Generate.ps1`) and `*.Designer.cs`.

## Secrets

- Never commit the Eventor API key. Use user secrets or the environment variable `Eventor__ApiKey`.
- New secret settings in `Configuration` must be masked in `ToLogString()`, which is written to the log.

## Git

- Work on a branch and merge to `main` through a pull request. CI builds and tests on Windows.
- Pushing a tag `vX.Y.Z` publishes a GitHub release. Do not push tags unless asked.
