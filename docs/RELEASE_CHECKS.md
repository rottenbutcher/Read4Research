# Release checks — 2026-12-18

## Windows installer and public downloads

- Re-ran all 41 core checks and 7 WPF integration checks successfully.
- Built the self-contained 2.3.0 x64 app and compiled the installer with Inno Setup 7.1.1.
- Installed into an isolated temporary directory; confirmed the payload contains no data/catalog or paper_all library.
- Reinstalled and verified byte-for-byte preservation of fixture catalog, events, PDF, Markdown and note image files.
- Uninstalled and verified the executable and installer registration were removed while all five fixture files remained unchanged.
- Inspected the portable ZIP and Git source file list for private data, papers, captures and build artifacts. Packaging uses fresh staging and an empty public seed.
- README download paths match the installer and ZIP asset names. Workflow structure, version-tag guard and release-job permissions were checked locally.
- No commit, tag, push or public release was performed in this preparation. The owner will publish using docs/GITHUB.md. The hosted Actions run and live download URLs can only be verified after that push.
- Release files are unsigned. Windows ARM64 and an actual upgrade from a previous installer version have not been tested; same-version reinstall preservation was tested.

## Version 2.3 image notes

- 41 core checks passed, including image assets, captions, reopen persistence, backup merge, independent reading-note edits, removal/history, unique paths and invalid metadata rejection.
- 7 isolated WPF integration checks passed: multiple images/captions autosave, existing text preservation, detail reconstruction, released image file handles, save on close, read-only history and missing image recovery. The tests exercise the actual editor and PaperWindow on an STA dispatcher.
- Release build succeeded with zero warnings/errors. The self-contained Windows x64 executable was installed in the existing reading_program folder; SHA-256 checks confirmed the copied executable and all 176 existing data files unchanged during installation. The previous EXE remains beside it as Read4Research-before-2.3-20261217.exe.
- After restart, the deployed detail window was visually verified displaying the user's image, an editable caption, and the saved status. The user performed the paste; automated clipboard key injection was not exercised. Native automation launch/accessibility capture was unreliable, but screenshot capture of the main window showed its owned detail window.

## Previous release checks

Validated on Windows x64 using an isolated test library.

- Core: 32 checks passed for sorting, importance, manual order, moving/copying, restart persistence, backup merge and idempotence, concurrent independent edits, incomplete record handling, relative-path containment, filename collisions, Markdown image import and citation-role persistence/history/backup/merge/clearing.
- Desktop: native WPF startup, chronological sort selection, importance selection, drag from a card into another section, Markdown generation and note autosave were exercised in the app.
- PDF conversion: selectable-text extraction, scanned-page Windows OCR, original page PNG link and existing-MD preservation were checked. The self-contained EXE also converted the scan fixture successfully.
- Existing library baseline and paper files are preserved during deployment. Testing uses separate data roots.
- Version 2.2: the citation-role field was verified in the deployed desktop app; existing catalog and event hashes were preserved.

The native PDF picker opens. File-copy logic is covered by the isolated store checks; completing the operating-system picker through the UI automation helper was limited by the helper's modal-window coordinate bounds.

Cross-PC merge behavior is covered with separate library instances. Actual OneDrive transport between two physical PCs, Windows ARM64, unavailable OCR language resources and every possible PDF format have not been tested. The application does not claim that a PDF conversion equals a full reading or perfect reconstruction of scientific equations and tables.

The public seed contains zero sections, subsections, or papers. Section creation/rename, subsection creation/rename/reparenting with placements retained, hierarchy backup merge and legacy catalog compatibility are covered by the tests.
