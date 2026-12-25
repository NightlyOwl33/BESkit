# Architecture

CLI and WPF Desktop are separate projects. CLI feature folders group operations by responsibility; CommandRegistry is the composition point. Presentation and configuration are separate folders. Desktop views and services are separate. Desktop still invokes CLI processes; the shared UI-independent Core extraction is future work. No new command names are introduced.

## Migration
Clone the existing repository into a new folder, then remove only tracked old project files using `git rm -r -- .` from its root. Copy the contents of the 4.4 archive into that clone (do not copy over an old working tree). Review `git status`, build and test, then commit and push. Do not remove `.git`.
