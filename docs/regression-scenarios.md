# Document regression acceptance scenarios

These synthetic scenarios describe the target behavior of the improvement series.
Run them in order when evaluating a candidate build. They are not a release notice.

## 1. Layout and policy reliability

- Move `Total 120` from x=72 to x=144. Also change its color or the amount. Expect `layout` in all three cases, plus `format` or `content` when applicable. Width growth from a longer amount alone must not trigger movement.
- Toggle `pageBreakBefore`, `keepNext` and `keepLines`, including explicit false and inherited settings. Move a manual page break within unchanged text. Verify layout changes only when effective pagination differs.
- Exercise pass, policy failure and malformed input. Only a policy failure may be tolerated in observation mode. Explicit `visual` must not silently succeed.

## 2. Reviewable offline evidence

- Review an invoice amount and position change. Identify the changed digits, page, coordinate delta and blocking category without opening JSON.
- For the table-width fixture expose actual dimensions, not just a signature. Check the unchanged and warning-only views.
- Filter the change list without network access. Check escaping, keyboard access, narrow screens and repeatable JSON output.

## 3. Opt-in comparison rules

- Allow an updated generated timestamp while still detecting an edited total, including both edits in one text block.
- Restrict a PDF region to the configured page and bounds. Verify movement just inside and outside the position tolerance.
- Report suppressed differences separately. Invalid, ambiguous or excessive configuration must produce an error, not a pass.

## 4. Reproducible adoption demo

- Compare two generated invoices with identical text and a 72 pt shift. Text-only policy passes, layout policy fails and the report shows where. Reprocessing the same file passes.
- Open the hosted example without installing the tool. Verify local commands and the workflow against synthetic data.
- Verify preview links and readable presentation in compact and wide layouts. Keep unreleased options separate from published installation instructions.
