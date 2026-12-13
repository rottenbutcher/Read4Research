# Release checks — 2026-12-13

Validated on Windows x64 using an isolated isolated test library.

- Core: 26 checks passed for sorting, importance, manual order, moving/copying, restart persistence, backup merge and idempotence, concurrent independent edits, incomplete record handling, relative-path containment, filename collisions and Markdown image import.
- Desktop: native WPF startup, chronological sort selection, importance selection, drag from a card into another section, Markdown generation and note autosave were exercised in the app.
- PDF conversion: selectable-text extraction, scanned-page Windows OCR, original page PNG link and existing-MD preservation were checked. The self-contained EXE also converted the scan fixture successfully.
- Existing library baseline and paper files are preserved during deployment. Testing uses separate data roots.

The native PDF picker opens. File-copy logic is covered by the isolated store checks; completing the operating-system picker through the UI automation helper was limited by the helper's modal-window coordinate bounds.

Cross-PC merge behavior is covered with separate library instances. Actual OneDrive transport between two physical PCs, Windows ARM64, unavailable OCR language resources and every possible PDF format have not been tested. The application does not claim that a PDF conversion equals a full reading or perfect reconstruction of scientific equations and tables.

The public seed contains zero sections, subsections, or papers. Section creation/rename, subsection creation/rename/reparenting with placements retained, hierarchy backup merge and legacy catalog compatibility are covered by the tests.
