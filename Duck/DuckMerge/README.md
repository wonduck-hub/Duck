# Duck Merge

.NET 10 WPF desktop app for comparing two text files side by side.

## Current features

- Open one file for each comparison pane and swap sides.
- Align matching lines and mark added, removed, and modified lines.
- Navigate difference rows with F7 and Shift+F7.
- Copy selected comparison rows and select all rows.
- Re-run a comparison with F5.
- Edit either side in the comparison grid, add or remove lines, and save with Ctrl+S.
- Reload external file changes automatically after a short debounce.
- Keep local edits when an external change arrives, or reload the external version from the conflict prompt.
- Preserve the file's detected text encoding, line ending style, and trailing newline when saving.
- Open a Git working folder to browse only changed files in a folder tree.
- Compare each changed file from `HEAD` against its current working-tree contents; edit and save the working copy from Duck Merge.
- Refresh the Git change tree automatically when files in the repository change.

## Run

Open `DuckMerge.slnx` in Visual Studio for a single-project solution, or run `dotnet run --project DuckMerge.csproj` from this directory on Windows with the .NET 10 SDK and Windows Desktop runtime installed. If you open the parent `Duck.slnx`, right-click DuckMerge and choose Set as Startup Project before pressing F5.

