# BESkit 0.1.0
Windows CLI prototype, C# / .NET 10. Requires .NET 10 SDK for installation, Windows x64. Git must be installed for git-status.

Extract ZIP, open PowerShell in extracted folder and run:

```powershell
powershell -ExecutionPolicy Bypass -File .\scripts\install.ps1
```

Open a new PowerShell window. Examples:

```powershell
beskit
beskit 'D:\Projects'
beskit help
beskit clean --path 'D:\Projects' --dry-run
beskit clean bin obj
beskit grep ExternalEvent .cs
beskit duplicates
beskit zip 'D:\backup.zip' --path 'D:\Projects'
```

Destructive actions require typing YES. Clean recursively deletes matching directory names; inspect dry-run first, since a directory named bin may contain important files. Deletion is permanent. Empty removes currently empty directories only. ZIP output must be outside source directory. No undo, updates, Revit, conversion or media modules yet. Source prototype not compiled or tested on Windows in the creation environment. Menu is English. Commands are registered in Modules.cs via ICommand.

## 0.2.0
Categorized menu; new commands:
- `beskit rename old new --dry-run` (filename stem only, recursive)
- `beskit replace old new .cs --dry-run` (UTF-8 only, backups in LocalAppData/BESkit/backups)
- `beskit lines .cs`
- `beskit build MyProject.csproj`
- `beskit git-fetch`, `beskit git-pull` (fast-forward only)
- `beskit revit-backups`, `beskit revit-addins 2025`, `beskit revit-journals 2025`
- `beskit ports`, `beskit unzip archive.zip output`

Revit commands are read-only. Rename and replace are not transactional; replacement backups are manual recovery files. Run on a test directory first. Build and runtime testing require .NET 10 on Windows.

## 0.3.0
- `beskit quarantine .bak` — move matching files to local recovery storage.
- `beskit history` — list recorded move operations.
- `beskit undo ID` — restore moved files, refusing collisions. Use newest operation first.
- `beskit sort` — move top-level files into Sorted/<extension>.
- `beskit checksum FILE` — SHA-256.
- `beskit compare DIRECTORY` — compare relative names and content.
- `beskit revit-disable 2025 Plugin.addin` / `revit-enable` — user-level manifests only; close Revit first.
All new move operations preview and confirm; --dry-run makes no changes. Recovery manifests are written before moves, so partial operations may be restored. Existing clean/empty/rename/replace commands are not integrated into undo. Recovery data is local and is not a backup against disk failure. Build/runtime not verified.

## 1.0.0 source milestone
New commands: pdf-merge, pdf-pages, office-pdf, media-convert, audio-extract, video-compress, image-resize, git-branches, git-diff, system-info, dns, tcp-test, revit-cache, doctor, workflow.

Install as above. Run `beskit doctor` to inspect optional dependencies (FFmpeg, qpdf, LibreOffice, Git). Install these separately and add them to PATH as needed. LibreOffice standard Windows installation is also detected. Examples:

```powershell
beskit pdf-merge a.pdf b.pdf merged.pdf
beskit pdf-pages a.pdf 1-3 extracted.pdf
beskit office-pdf report.docx .
beskit image-resize a.png small.png 800
beskit video-compress input.mp4 output.mp4
beskit workflow workflow.example.json --dry-run
beskit revit-cache 2025
. "$env:LOCALAPPDATA\BESkit\completion.ps1"
.\tests\smoke-test.ps1
```

Workflows are JSON arrays of command argument arrays, use the current working directory, and preserve each command's confirmation behavior. They are not transactional. Completion is opt-in; dot-source the installed completion script in your PowerShell profile for persistence. Revit cache inspection is read-only to protect unsynchronized changes. Existing clean and empty operations still permanently delete after confirmation; rename has no automatic undo and replace uses manual backups. Dry-run is not an offline mode for read-only network commands. English UI only; no automatic updater or plugin loading yet. No Windows compilation or runtime testing was performed in the authoring environment. The smoke test is supplied for local execution.

## 1.1.0
- `clean`, `empty`, `rename` now use recovery manifests. Directory cleanup moves data into `.beskit-recovery` under the working directory, on the same volume; it does not free disk space. Do not delete this folder until recovery is no longer needed. Scans exclude it.
- `beskit language uk` translates category labels; `beskit language en` switches back. Command descriptions and prompts remain English.
- `replace` still uses separate backups; `undo` does not restore replacements. Directory moves can fail across volume boundaries. No Windows build validation performed.

## 2.0.0
- Text replacement now records recovery IDs. Undo refuses to overwrite subsequently edited files.
- Quarantine stays on the source volume.
- Recursive scans exclude .git internals.
- Fixed smoke test version.
- Windows build and execution remain unverified.

## 2.0.0 additions
- `deps-install ffmpeg` (or git, qpdf, libreoffice): invokes winget after confirmation. Package IDs require verification on Windows.
- `module-add path.ps1`, `module-list`, `module-run name`, `module-remove name`: local trusted PowerShell extensions. Scripts run with your permissions and normal execution policy; never install untrusted scripts.
- Ukrainian menu now includes command names; command prompts and output remain English.
- `update.ps1 -Package archive.zip -Sha256 HASH`: manual update from a trusted archive and independently obtained checksum. No automatic GitHub updates until a release repository is configured.
- Windows CI workflow builds and runs smoke tests; not yet executed.

## 2.1.0
Confirmation now uses a single y or Y keypress, without Enter. Any other key cancels. Redirected input and dry-run never confirm changes.

## 2.1.0 Bulk file operations
All patterns are recursive, case-insensitive wildcards (e.g. `*.pdf`). `.git`, recovery folders and reparse points are skipped. Transfer destinations must be outside the source directory. Existing destinations are never overwritten by new bulk transfer commands. Rename conflicts abort the plan; case-only renames are skipped. Move and quarantine operations use the existing recovery history. Copy, tree creation and CSV export do not have undo. Preview with `--dry-run`; confirm with one `y` key.

```
beskit rename-prefix '*.pdf' '2026_'
beskit rename-suffix '*.rvt' '_backup'
beskit rename-number '*.jpg' 'Photo_' 1
beskit rename-regex '*.txt' '[0-9]+' 'X'
beskit rename-spaces '*' '_'
beskit change-extension '*.jpeg' jpg
beskit rename-folders '*' Old New
beskit bulk-copy '*.pdf' D:\Export
beskit bulk-move '*.pdf' D:\Export
beskit flatten-copy '*.pdf' D:\Export
beskit flatten-move '*.pdf' D:\Export
beskit clone-tree D:\Template
beskit sort-date '*' D:\Sorted
beskit sort-size '*' D:\Sorted
beskit sort-type '*' D:\Sorted
beskit bulk-remove '*.bak' --dry-run
beskit remove-zero '*'
beskit remove-old '*.log' 30
beskit remove-duplicates '*.pdf'
beskit list-pattern '*.rvt'
beskit extension-stats
beskit folder-sizes
beskit inventory '*' inventory.csv
```
Cross-volume directory moves may fail; no copy/delete fallback is attempted. Recovery is not a substitute for backups. Duplicate removal retains the first path in alphabetical order, not necessarily the preferred copy.

## 2.2.0 Advanced file operations

New commands: rename-template, rename-trim, mkdir-list, mkdir-number, folder-per-file, split-folders, filter-files, pick-remove, pick-move, long-paths, verify-readable, attributes, touch-date, backup-new.

Examples:

```powershell
beskit rename-template '*.pdf' '{date}_{n}_{name}{ext}' --dry-run
beskit filter-files '*.rvt' 1048576 1073741824 30 2
beskit pick-remove '*.bak'
beskit mkdir-number 'Project_' 20
beskit split-folders '*.jpg' 100 'Batches'
beskit backup-new 'D:\Backup' '*'
```

Backup-new copies missing files only; changed destination files are reported, never overwritten. Metadata changes and folder creation do not support undo. Template rename does not support case-only changes. File readability does not establish format validity. New prompts are English. Windows compilation is not verified.

## 2.4.0 terminal dashboard
Two panes, global search (/), Tab/arrow navigation, compact fallback, operation header. Direct CLI unchanged. Windows runtime testing pending.

## 2.4.0
New commands: copy-missing, sync-plan (read-only), zip-folders, zip-verify (entry readability, not independent CRC validation), same-name, missing-extension. Colored prompts, move plan headers and progress counters. New copy and ZIP operations do not support undo. Windows build not verified.

## 2.5.0 — navigation
Five sections, grouped categories and operations. Wide terminals show three columns; narrow terminals show the active level. Tab or arrows switch levels, Enter opens the selection, Esc goes back, / searches globally. `beskit --catalog` prints the grouped command catalog. Existing CLI names are unchanged.

## 2.6.0
- `sync-missing DEST PATTERN`: two-way copy of missing files, conflicts skipped.
- `backup-versioned DEST PATTERN`: incremental snapshots, no deletions or overwrites. Restore by overlaying snapshots oldest to newest; deleted source files are not tracked. Use a dedicated backup directory for each source.
- `merge-folders DEST PATTERN`: merge without overwriting.
- `unzip-batch DEST`: extract ZIP files into separate directories.
- `find-empty-folders`, `find-hidden`: read-only inspection.
New copy/extraction commands do not support undo. Windows compilation not verified.

## 2.7.0 — managed copying

- `copy-managed "*.pdf" "D:\Backup" rename` — preserve relative paths; conflict policies: stop, skip, rename. Never overwrites.
- `duplicate-files "*.txt" 2` — create two copies next to each matching original.
- `copy-history` and `copy-undo ID` — quarantine unchanged copies recorded by the new commands. Changed copies block undo. Undo does not remove empty directories. A crash between copying and recording may leave an untracked copy.
- `find-by-size 0 1024` — inclusive byte range.
- `find-by-date 2026-01-01 2026-12-31` — inclusive UTC modification dates.
- All new write commands honor --dry-run and single-key y confirmation. No Windows build performed in this environment.

## 2.8.0
- `rename-case "*.pdf" lower` / `upper`: changes full filename including extension; no undo yet.
- `duplicate-folders "Project*" 2`: copies matching immediate subfolders, excluding links and internal .git/recovery folders; no undo yet.
- `hash-list "*.pdf"`, `find-readonly`, `find-large-folders 1048576` are read-only.
- Write commands support dry-run and single-key confirmation. Folder copy may leave partial output if interrupted. Windows compilation not verified.

## 2.9.0 — Shortcuts

Favorites: `beskit favorite-add rename-prefix`, `beskit favorite-run rename-prefix`.
Recent launches: `beskit recent`; `beskit repeat-last` reopens the command in the current working directory and prompts again. History records command names and paths, not arguments, and is not an audit of successful mutations.
Presets: `beskit preset-save pdf-prefix rename-prefix '*.pdf' Draft_` (confirm with y), then `beskit preset-run pdf-prefix --dry-run`. Presets store explicit arguments in plain text; never include secrets. Existing presets cannot be overwritten. All settings are local to the current user. Existing command confirmation behavior remains unchanged.

## 3.0.0 shared file filters
Run `beskit --filter-help` for supported commands. Filters combine with existing positional patterns using AND. `--include` and `--exclude` accept semicolon-separated filename masks; `--ext` accepts comma-separated extensions. Dates are inclusive local modification dates. Depth 0 means root only. Filters are restricted to direct commands using the shared scanner; unsupported commands fail instead of silently ignoring filters.

```powershell
beskit bulk-remove "*.log" --min-bytes 1024 --before 2026-12-01 --depth 2 --dry-run
beskit find report --ext pdf,docx --exclude "*draft*"
```

## 3.1.0 Interactive filters
Supported direct file commands now offer an optional editable filter screen in the dashboard. Continue is the first choice; Escape cancels. Empty values clear individual filters. Filters apply only to the current operation. Existing command arguments and single-key confirmation are unchanged. Progress displays item throughput and estimated remaining time where the existing FileUi.Progress helper is used; this is not byte throughput. Windows build and interactive rendering are unverified.

## 3.2.0 — recoverable replacement
- `beskit copy-replace "*.pdf" "D:\Backup"` copies new and changed files; identical files are skipped.
- `beskit sync-changed "*.pdf" "D:\Backup"` updates existing changed files only, one direction.
- `beskit replace-history` lists recovery IDs; `beskit replace-undo ID` restores old content and quarantines new copies.
- Both copy commands support universal filters and dry-run. Recovery journals and backups are stored in LocalAppData/BESkit/safe-sync. No automatic purge. Do not run concurrent operations against the same destination. Windows build not tested.

## 3.3.0 terminal UI
- `beskit theme Midnight|Graphite|Nord|Matrix|Light|Dracula` persists a console palette.
- `beskit browse` opens a single-path browser (drives, parent, search, paging).
- `beskit file-table` opens a sortable, paged file inventory; S changes sort column, R reverses, Enter shows full path.
- Selected bulk operations have editable parameter screens, including destination folder browsing. Existing command validation and confirmation still apply. Other commands retain their original prompts. Browser does not yet provide multi-selection; existing pick commands remain available.
- No Windows runtime or SDK test was performed in the authoring environment.

## 4.0.0 Desktop preview
Install with scripts/install.ps1; launch `beskit gui [directory]`. WPF browser supports directory navigation, search, sorting and extended selection. Selection is visual only; CLI operations use their own patterns and filters. Catalog and parameter definitions come from the CLI. Reviewed commands support asynchronous dry-run output; actual operations open a console and retain its confirmation rules. No GUI-only execution or shared library refactor yet. No Windows compilation performed.

## 4.4.0 distribution
Use one public repository named BESkit. The release workflow uses GITHUB_REPOSITORY for both the update feed and release destination, and the built-in GITHUB_TOKEN with contents: write. No custom secret or repository variable is needed. Push tag v4.4.0 to publish after successful Windows build and smoke test. Manual workflow runs produce artifacts only. Local installer build: `./scripts/build-installer.ps1 -ReleaseRepository OWNER/BESkit`. Explorer integration uses the classic context menu. The installer is unsigned; SHA-256 verifies integrity, not publisher identity. Windows build remains unverified.
