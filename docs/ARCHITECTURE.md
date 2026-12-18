# Data and desktop architecture

Read4Research.Desktop is a native WPF app targeting .NET 10 and Windows 10 build 19041 or later. Read4Research.Core contains the JSON store, merge logic, placement ordering and portable file import. No browser or local HTTP server is used.

## Library data

`data/catalog.json` is a baseline. On first launch only, a new empty library with no preset sections or papers is created from the embedded `seed/catalog.json`. Existing libraries are never reset. `data/events` contains append-only JSON events with a GUID, logical clock, UTC timestamp, device name, action and payload. Files are written to a unique pending file, flushed, then renamed into place.

Readers ignore incomplete JSON records and expose a warning. Events merge by GUID and sort by clock followed by ordinal GUID. Fields on different papers and different patch keys can merge independently. Concurrent changes to the same key resolve deterministically to the final event in that order; they are not text-merged. The original note revisions remain available in event history. A cloud synchronization provider is required for cross-PC transport.

The app understands existing `paper.add`, `paper.patch`, `section.add` and `placement` events, plus `section.patch` for a section's sort mode. Importance is `core`, `normal` or `reference`. Existing papers without an importance value use their old role/favorite fields as initial defaults without changing the baseline.

Paper files live beneath `paper_all` and records store relative paths. Import collisions receive an added suffix. Markdown images referenced within the source Markdown directory are copied into a unique `_md_assets/import-*` directory and linked relatively. Remote URLs and files outside that directory are not copied.

## Image notes

Image notes use a `paper.patch` field named `imageNotes`: an ordered array of `{id, path, caption}` records. PNG assets are written and flushed to unique pending files, then renamed under `paper_all/_note_images`. Assets are immutable and retained after removal to preserve note history. Paths are relative; JSON backups contain metadata, while the `paper_all` directory transports image bytes. Missing assets show a placeholder without losing captions. Concurrent changes to the same image-note list resolve as one field, consistently with the existing event store.

## Ordering

Section membership rank is independent of the chosen display sort. Chronological modes place unknown years last. Importance sort uses core, normal, reference, then membership rank. Automatic sort modes survive a drop. Manual placement computes a rank before the target card or appends at the end. Shift-drop retains the source membership.

## PDF conversion

PdfPig extracts native text page by page. Sparse text pages are rendered using Windows.Data.Pdf and processed with Windows.Media.Ocr. The renderer stores PNGs for those pages. Existing Markdown files are never overwritten. A completed document is written atomically after all pages finish. Cancellation can leave unreferenced image assets from the interrupted conversion, but no incomplete final Markdown document. Encrypted or malformed PDFs may fail with an explanatory message.

## Testing

The console test suite uses temporary isolated libraries and checks sorting, manual placement, move/copy, importance, persistence, backup merge, concurrent independent fields, partial files, path validation, naming collisions and Markdown image copying. Desktop interaction and PDF extraction/OCR are also checked on Windows during release preparation. Tests never use or mutate a real user's reading records.

## Section / Subsection hierarchy

In the UI, Section is the parent and Subsection is the child. For compatibility, the JSON fields retain chapters and sections respectively. New chapter.add and chapter.patch events maintain parent sections. The section.patch event can rename a subsection, change its parent, or change its sort. Reparenting keeps subsection IDs and paper memberships intact. Display labels use the parent/child titles, never internal generated IDs.
