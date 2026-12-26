# Same invoice, shifted total

These one-page synthetic fixtures contain identical text. Only the origin
of the amount moves, from x = 72 pt to x = 144 pt. [Toggle the pages](https://jinyounghub.github.io/docrefract/)
or [inspect the generated comparison](https://jinyounghub.github.io/docrefract/layout/).

Run from the repository root with the [installed CLI](../../README.md#install).
The checked-in examples require no Python installation.

```console
docrefract examples/shifted-total/before.pdf examples/shifted-total/before.pdf --out artifacts/control
docrefract examples/shifted-total/before.pdf examples/shifted-total/after.pdf --out artifacts/text --fail-on content
docrefract examples/shifted-total/before.pdf examples/shifted-total/after.pdf --out artifacts/layout --fail-on layout
```

| Check | Exit | Why |
| --- | --- | --- |
| Same input twice | 0 | No changes |
| Text policy | 0 | The amount is still USD 1,200.00 |
| Layout policy | 1 | One layout replacement on page 1 |

Open `artifacts/layout/index.html` or read `artifacts/layout/diff.json`.
The hosted report uses the development build. Published releases may
present the same evidence differently.

In the [observation workflow](../github-actions/document-regression.yml),
replace the two inputs with these files and use `fail-on: layout`.
Keep the upload guard while observing. For a DOCX with three change
categories, run `docrefract demo --out artifacts/docx` and
[inspect the DOCX report](https://jinyounghub.github.io/docrefract/report/).

## Rebuild the fixtures

With Python and `reportlab==4.4.9`, run
`python examples/shifted-total/generate.py`. The generator fixes PDF metadata
and uses standard fonts. Generate the matching preview images with Poppler:

```console
pdftoppm -singlefile -png -r 168 examples/shifted-total/before.pdf docs/assets/invoice-before
pdftoppm -singlefile -png -r 168 examples/shifted-total/after.pdf docs/assets/invoice-after
```

The release build's `tools/ci/verify-layout-example.ps1` checks all three
policies and the exact coordinates on each CI platform.
