# Project rules

Pass the file explicitly. DocRefract never discovers rules in the input
directory. In CI, use a configuration you trust, such as one from the
approved baseline. This option is available in the CLI starting in v0.3.0. The composite Action does not read a configuration file.

```console
docrefract before.pdf after.pdf --out report --config docrefract.yml
```

```yaml
fail-on: [content, layout, media]
ignore:
  literals: ['DRAFT ', 'FINAL ']
  patterns:
    - 'Generated at: \d{2}:\d{2}'
  regions:
    - {page: 1, x: 440, y: 20, width: 120, height: 24}
tolerance:
  position: 2pt
```

All sections are optional. Remove `regions` for DOCX. Use single quotes for
regexes to preserve backslashes. The CLI `--fail-on` overrides the configured
list. The implicit policy is `any`. Rules never turn a processing error into
a successful comparison.

- **Text:** case-sensitive literals and .NET non-backtracking regular
  expressions match each original block independently. Only a matched
  content replacement whose remaining text is identical is suppressed.
  For example, changing the timestamp and editing a total still produces
  a content change. Insertions, deletions, styling and layout remain visible.
  Reports may still contain original text: this feature is not redaction.
- **PDF regions:** coordinates are points from the top left; page numbers
  start at 1. Every existing side of a change must fit entirely inside the
  same rectangle. A boundary crossing or a page resize stays visible.
- **Position:** for matched blocks, ignore X and Y movement up to and
  including the threshold on each axis (default 0.5 pt). This does not
  relax size checks or change alignment. Range: 0 to 1000 pt.
- **Accounting:** only retained changes count toward category totals and
  policy failure. Suppressed records, including movements above the default
  tolerance hidden by a larger one, count once in `ignoredChanges` (omitted
  when zero), in the console summary and in HTML.

Use one UTF-8 YAML document up to 64 KiB with unique keys. Tags, aliases,
empty lists, empty matches and unknown keys fail with exit code 2. Limit
text rules to 32 of at most 256 characters each, regions to 64. A
comparison is bounded to 40 million input characters across rule evaluations
and one second per regex match. Use a narrow pattern that describes only
the variable field. Review ignored counts when adopting or changing rules.
