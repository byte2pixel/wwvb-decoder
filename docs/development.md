# Development

How to set up the repository for work on it, what the checks are, and how to publish the app. To only run it, see the [README](../README.md).

## Setup

Once per clone:

```powershell
cd ui; npm install; cd ..        # also installs the git hooks (Lefthook)
dotnet tool restore              # CSharpier, pinned in dotnet-tools.json
git config blame.ignoreRevsFile .git-blame-ignore-revs
```

Then, for hot reload of the page, run the dev server and start the host in Debug, which loads the page from it:

```powershell
cd ui; npm run dev
dotnet run --project host/src/WwvbDecoder.Host      # from the repository root, in a second terminal
```

Each part has a README of its own: [host](../host/README.md), [ui](../ui/README.md), [firmware](../firmware/README.md), and [captures](../captures/README.md).

## Checks

`./verify.ps1` runs every CI step locally and stops at the first failure; `-Only host`, `-Only ui`, or `-Only firmware` runs one part. Warnings are errors in every configuration, locally and in CI.

Tests run with coverage. Host tests emit one Cobertura file per project into `host/TestResults/`, and ReportGenerator (pinned in `dotnet-tools.json`) merges them into `coverage/host/` and fails below the line and branch thresholds set in `verify.ps1` and `ci.yml`. UI tests emit `ui/coverage/` and fail below the thresholds in `ui/vite.config.ts`. Both thresholds are ratchets: set a few points under current coverage, raised as tests land, never lowered. CI writes the test results and the host coverage to the run's summary, marks a failed UI test with an annotation, and uploads the coverage reports as artifacts. Of the firmware, the two libraries (`wwvb-frame` and `wwvb-transmitter-core`) have tests, which run on the PC; there is no coverage for them.

Sonar rules run in every C# build through the `SonarAnalyzer.CSharp` package, so a finding fails locally and in CI. The `sonarcloud` CI job also uploads the analysis, both coverage reports, and the host test results to [SonarQube Cloud](https://sonarcloud.io/project/overview?id=byte2pixel_wwvb-decoder), which comments on pull requests; it is not a required check and skips pull requests from forks and from Dependabot, whose runs get no Actions secrets.

| Language | Formatter | On commit | In CI |
| --- | --- | --- | --- |
| C# | CSharpier, pinned in `dotnet-tools.json` | Formats staged files | `dotnet csharpier check .` |
| TypeScript, CSS, JSON | Prettier, pinned in `ui/package.json` | Formats staged files | `npm run format:check` |
| TypeScript | oxlint, pinned in `ui/package.json` | Lints staged files | `npm run lint` |
| Rust | rustfmt, from the pinned toolchain | Formats staged files | `cargo fmt --check` |

The pre-commit hook (`lefthook.yml`) formats only staged files and re-stages them; unstaged edits in the same file are left alone. `LEFTHOOK=0 git commit` skips it, and CI still checks. `.csharpierignore` and `ui/.prettierignore` skip files that tools rewrite (`*.csproj`, `Directory.Packages.props`, `*.slnx`, `package-lock.json`) and Markdown. C# analyzers run at `latest-recommended`; each host project commits a `packages.lock.json`, and CI restores in locked mode. `.git-blame-ignore-revs` lists bulk-format commits for `git blame` to skip.

## Publishing

`./publish.ps1` builds a folder that runs on any 64-bit Windows 11 PC with nothing installed, `publish/` by default: the app as one self-contained exe with the page in `wwwroot/` beside it, the tools under `tools/`, and the captures under `captures/`. See [Publishing](../host/README.md#publishing) in the host README.
