# DocRefract

[![CI](https://github.com/jinyounghub/docrefract/actions/workflows/ci.yml/badge.svg)](https://github.com/jinyounghub/docrefract/actions/workflows/ci.yml)
[![Action contract](https://github.com/jinyounghub/docrefract/actions/workflows/action-test.yml/badge.svg)](https://github.com/jinyounghub/docrefract/actions/workflows/action-test.yml)
[![NuGet](https://img.shields.io/nuget/v/DocRefract.Tool.svg)](https://www.nuget.org/packages/DocRefract.Tool/)
[![GitHub Marketplace](https://img.shields.io/badge/Marketplace-DocRefract-2ea44f?logo=github)](https://github.com/marketplace/actions/docrefract)
[![License](https://img.shields.io/badge/license-Apache--2.0-blue.svg)](LICENSE)
[![.NET 10](https://img.shields.io/badge/.NET-10.0-512BD4)](https://dotnet.microsoft.com/)

**Same text. Shifted total. Would your CI catch it?**

DocRefract is an open-source PDF diff and DOCX diff tool: a document regression testing CLI for local-first, deterministic CI. It classifies emitted changes as `content`, `format`, `layout`, `media`, or `structure` (`visual` is schema-reserved), then produces machine-readable JSON and a self-contained HTML report without uploading documents to a service.

[30-second quickstart](#30-second-quickstart) · [Live report](https://jinyounghub.github.io/docrefract/report/) · [GitHub Action](#github-action) · [Runnable example](examples/github-actions/) · [Install](#install)

The invoice amount below moves **72 pt to the right**. A text-only check passes. A layout check finds one change, on page 1.

| Before · x = 72 pt | After · x = 144 pt |
| --- | --- |
| ![Original invoice](https://raw.githubusercontent.com/jinyounghub/docrefract/main/docs/assets/invoice-before.png) | ![Moved amount](https://raw.githubusercontent.com/jinyounghub/docrefract/main/docs/assets/invoice-after.png) |

[Switch between the PDFs](https://jinyounghub.github.io/docrefract/) · [Inspect the layout report](https://jinyounghub.github.io/docrefract/layout/) · [Run both policies locally](examples/shifted-total/)

## 30-second quickstart

Run a safe synthetic comparison once without permanently installing a tool:

```console
dnx DocRefract.Tool@0.3.0 -- demo --out report
```

Open `report/index.html`. The demo creates its own synthetic DOCX files, reports known `content`, `format`, and `layout` changes, and uploads nothing. `dnx` ships with the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

No .NET available? [Open the live report](https://jinyounghub.github.io/docrefract/report/) or use a [self-contained release archive](#self-contained-native-archives).

<details>
<summary>Preview the PDF layout report</summary>

![Layout report with a 72 pt shift](https://raw.githubusercontent.com/jinyounghub/docrefract/main/docs/assets/layout-report.png)

</details>

> [!IMPORTANT]
> DocRefract is an early alpha. Pin version `0.3.0` in automation and review the [current boundaries](#current-boundaries) before using it as a release gate.

## Install

### NuGet global tool

Install the pinned release from [NuGet.org](https://www.nuget.org/packages/DocRefract.Tool/). This path requires the [.NET 10 SDK](https://dotnet.microsoft.com/download/dotnet/10.0).

```console
dotnet tool install --global DocRefract.Tool --version 0.3.0
```

Confirm the command is available:

```console
docrefract --version
```

If DocRefract is already installed:

```console
dotnet tool update --global DocRefract.Tool --version 0.3.0
```

Open a new terminal if `docrefract` is not yet on `PATH`.

### Self-contained native archives

If the global tool is unsuitable, the [v0.3.0 GitHub Release](https://github.com/jinyounghub/docrefract/releases/tag/v0.3.0) provides six self-contained fallback archives that do not require a separately installed .NET runtime.

| Platform | Architecture | Release asset |
| --- | --- | --- |
| Linux | x64 | `docrefract-0.3.0-linux-x64.tar.gz` |
| Linux | Arm64 | `docrefract-0.3.0-linux-arm64.tar.gz` |
| macOS | Intel x64 | `docrefract-0.3.0-osx-x64.tar.gz` |
| macOS | Apple silicon | `docrefract-0.3.0-osx-arm64.tar.gz` |
| Windows | x64 | `docrefract-0.3.0-win-x64.zip` |
| Windows | Arm64 | `docrefract-0.3.0-win-arm64.zip` |

For example, on Linux x64:

```console
tar -xzf docrefract-0.3.0-linux-x64.tar.gz
./docrefract-0.3.0-linux-x64/docrefract --version
```

On Windows x64 in PowerShell:

```powershell
Expand-Archive .\docrefract-0.3.0-win-x64.zip
.\docrefract-0.3.0-win-x64\docrefract.exe --version
```

The Linux builds target glibc-based distributions; musl/Alpine is not supported yet. The macOS and Windows archives are not code-signed in v0.3.0, so Gatekeeper or SmartScreen may warn. Do not weaken operating-system security controls; use the NuGet tool install when an unsigned executable is not acceptable.

To verify downloaded release assets:

```console
gh release download v0.3.0 --repo jinyounghub/docrefract --dir .docrefract-release
cd .docrefract-release
sha256sum --check SHA256SUMS
```

On macOS, use `shasum -a 256 --check SHA256SUMS`. In PowerShell, compare each manifest entry with `Get-FileHash -Algorithm SHA256`.

## Try the demo

Generate two safe synthetic DOCX files and a complete report in about 30 seconds:

```console
docrefract demo --out report
```

Open `report/index.html` to explore the result, or inspect `report/diff.json` for the stable automation contract. The demo intentionally contains known changes and returns exit code `0`; it does not read your documents.

No installation available right now? Open the same generated report at [jinyounghub.github.io/docrefract](https://jinyounghub.github.io/docrefract/report/).

## Compare documents

```console
docrefract path/to/before.pdf path/to/after.pdf \
  --out artifacts/docrefract \
  --fail-on content,layout,media
```

The two inputs must currently have the same supported format: PDF-to-PDF or DOCX-to-DOCX. Open `artifacts/docrefract/index.html` for review or consume `artifacts/docrefract/diff.json` from another tool.

### CLI contract

```text
docrefract <before> <after> --out <directory> [options]
docrefract demo --out <directory>

Options:
  --out <directory>       Write diff.json and index.html to this directory.
  --config <file>         Read project policy, masks and tolerance from YAML.
  --fail-on <categories>  `any` or a comma-separated policy:
                          content,format,layout,media,structure
  --json-only             Write diff.json and remove any stale index.html.
  --quiet                 Suppress the console summary.
  -h, --help              Show help.
  -V, --version           Show the tool version.
```

| Exit code | Meaning |
| ---: | --- |
| `0` | Comparison passed, or the demo completed successfully |
| `1` | Comparison completed and one or more prohibited changes were found |
| `2` | Usage, input, parsing, configuration, or report generation failed |

Without a CLI or configured policy, any detected change fails the comparison. Processing errors always return `2`, regardless of policy.

### Project comparison rules

Use [explicit YAML configuration](docs/comparison-rules.md) to ignore a generated timestamp or a bounded PDF region and set position tolerance. Pass `--config docrefract.yml` to the CLI. An explicit `--fail-on` takes precedence over the configured policy. The composite Action uses its own `fail-on` input and does not load a YAML rules file.

## GitHub Action

The official composite Action installs the pinned tool, runs the comparison, uploads the report even when the policy fails, and writes a job summary. Its `artifact-url` output gives later workflow steps a direct evidence link. Start in observation mode so the first run teaches you what the pipeline changes before it blocks a pull request.

> [!WARNING]
> The uploaded HTML and JSON reports can contain text and metadata extracted from the inputs. Treat them with the same confidentiality as the documents, and do not publish confidential reports through public-repository workflows. See the [security policy](SECURITY.md#security-boundaries).

```yaml
name: Document regression

on:
  pull_request:

permissions:
  contents: read

jobs:
  compare:
    runs-on: ubuntu-latest
    steps:
      - uses: actions/checkout@9c091bb21b7c1c1d1991bb908d89e4e9dddfe3e0 # v7.0.0
      # Build your candidate document before this step.
      - name: Compare generated document (observe first)
        id: docrefract
        continue-on-error: true
        uses: jinyounghub/docrefract@v0.3.0
        with:
          before: test/baseline.pdf
          after: build/report.pdf
          fail-on: content,layout,media
          out: artifacts/docrefract

      - name: Require a completed comparison and uploaded report
        if: always()
        shell: bash
        env:
          RESULT: ${{ steps.docrefract.outcome }}
          CODE: ${{ steps.docrefract.outputs.exit-code }}
          ARTIFACT: ${{ steps.docrefract.outputs.artifact-id }}
        run: |
          test -n "$ARTIFACT" || exit 1
          case "$RESULT:$CODE" in
            success:0|failure:1) exit 0 ;;
            *) echo "DocRefract could not complete the comparison"; exit 1 ;;
          esac
```

Commit the approved baseline, point `after` at the document produced by your existing build, and inspect the uploaded HTML report. Keep the guard step: only a completed comparison with an artifact and code `0` or `1` is acceptable. After the policy matches your pipeline, remove `continue-on-error: true` to enforce the gate.

Want a copyable starting point? Use the [consumer workflow template](examples/github-actions/document-regression.yml). The [live consumer test](https://github.com/jinyounghub/docrefract/actions/workflows/consumer-example.yml) checks the Action against a published tool package and two synthetic PDFs.

The Action exposes `exit-code`, `report-path`, `json-path`, `html-path`, `artifact-id`, and `artifact-url` outputs. Exit codes keep the same CLI meaning, so a prohibited change fails the step after the evidence has been uploaded.

Official release packages are checked against `SHA256SUMS` on an immutable GitHub Release. If you override `source`, keep `source` and `version` as workflow-owned literals rather than pull-request data; direct non-official HTTPS `.nupkg` URLs also require the `sha256` input, and HTTP is rejected.

## Why DocRefract?

Document pipelines break in ways ordinary snapshot tests do not explain:

- a total changes while the page still looks almost identical;
- a font fallback moves content onto another page;
- a table cell changes but a full-page pixel diff becomes noisy;
- a regenerated DOCX changes package metadata even though its content does not.

DocRefract gives PDF and DOCX pipelines one offline CI contract:

- **Semantic changes:** distinguish text, styling, geometry, media, and document structure.
- **Stable automation:** canonical anchors and ordered JSON make results suitable for baselines, code review, and policy checks.
- **Useful evidence:** inspect an offline HTML report without uploading confidential documents to a service.
- **Intentional gates:** fail on `content` and `layout`, for example, while allowing an approved formatting refresh.

## Change categories

| Category | Typical examples |
| --- | --- |
| `content` | text inserted, deleted, or replaced |
| `format` | font, size, emphasis, color, or paragraph style changed |
| `layout` | margins, page geometry, position, or reflow changed |
| `media` | an embedded image was added, removed, or replaced |
| `visual` | schema-reserved for a future raster fallback; explicitly requesting this policy is a usage error (exit `2`) |
| `structure` | pages, paragraphs, rows, cells, or other nodes moved or changed |

See [Change categories](docs/categories.md) for classification rules and [diff.json](docs/diff-json.md) for the report contract.

## How it differs

| | DocRefract | Pixel diff | Word redline |
| --- | --- | --- | --- |
| Primary job | CI regression policy | visual snapshot | authoring review |
| Inputs | PDF and DOCX workflows | rendered images/pages | usually DOCX |
| Explains semantic changes | Yes | No | Yes, for editing changes |
| Separates change categories | Yes | Usually no | Partially |
| Stable machine-readable report | Yes | Tool-specific | Not the focus |
| Offline operation | Yes | Usually | Usually |

DocRefract does not replace a legal redline workflow and does not promise pixel identity across different renderers, operating systems, or font installations.

## Determinism and security

`diff.json` excludes timestamps and absolute paths, uses stable ordering, and records extractor context. For comparable results, pin the DocRefract version and use the same fonts and renderer profile across CI runs.

Treat every input as untrusted. DocRefract does not fetch external DOCX relationships or execute embedded content. Reports are self-contained and escape document text before display. Resource limits bound archive expansion and extracted evidence, but DocRefract is not a hard parser sandbox. See the [Security policy](SECURITY.md) for private reporting and [Determinism](docs/determinism.md) for reproducibility boundaries.

## Current boundaries

v0.3.0 intentionally does not include:

- PDF-to-DOCX or DOCX-to-PDF comparison;
- OCR for scanned or image-only PDFs;
- a built-in raster visual-diff fallback (`visual` remains schema-reserved);
- exact Microsoft Word pagination or layout emulation;
- exact visual equivalence across renderer, operating-system, or font environments;
- three-way merge or tracked-change document generation;
- a desktop GUI, hosted document service, or hard parser sandbox;
- musl Linux binaries or signed/notarized macOS and Windows executables.

## Build from source

Use this path when developing DocRefract rather than for a normal installation. It requires the exact [.NET SDK pinned by global.json](global.json).

```console
git clone https://github.com/jinyounghub/docrefract.git
cd docrefract
dotnet restore --locked-mode
dotnet test --configuration Release --no-restore
dotnet run --project src/DocRefract.Cli -- demo --out report
```

To build and install a local package:

```console
dotnet pack src/DocRefract.Cli -c Release -o artifacts/packages
dotnet tool install --global DocRefract.Tool --version 0.3.0 --source artifacts/packages
```

## Roadmap

- **Shipped in 0.2:** one-command synthetic demo, live report, official GitHub Action, NuGet global-tool distribution, and self-contained archives for six OS/architecture targets.
- **Shipped in 0.3:** mixed-change layout detection, effective DOCX pagination, interactive offline evidence and optional CLI comparison rules.
- **Next:** more layout evidence, renderer fingerprints, improved table/move matching, and CI adapters such as SARIF or JUnit.
- **Later:** baseline management and opt-in OCR or raster evidence after the deterministic semantic core is proven.

Roadmap items are direction, not promises. If a missing case matters to your pipeline, open a [feature request](https://github.com/jinyounghub/docrefract/issues/new?template=feature.yml) with a small synthetic reproduction.

## Contributing

Small, reproducible document cases are especially valuable. Read [CONTRIBUTING.md](CONTRIBUTING.md), the [architecture notes](docs/architecture.md), and the [Code of Conduct](CODE_OF_CONDUCT.md) before opening a pull request.

## License

Apache License 2.0. See [LICENSE](LICENSE).
