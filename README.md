# DevotionDesk

DevotionDesk is a desktop devotional study application that combines a PDF devotional library with an integrated Bible reader, allowing users to read devotionals, explore Scripture, and compare Bible translations within a focused and distraction-free workspace.

## Features

- PDF library with a unified reader toolbar, collapsible sidebar, and drag-and-drop import
- Scripture references detected on the current PDF page, shown as clickable verse chips
- Bible reader with labeled passage pickers, Sepia / Light / Dark themes, and adjustable type size
- Offline downloads for supported translations and verse compare mode
- Study memory: restore last PDF, page, and Bible passage; Jump to Today; Markdown notes; bookmarks
- Keyboard shortcuts: `Ctrl+K` verse jump, `Ctrl+B` library sidebar, `Left` / `Right` page turns

## Build

Requirements:

- .NET SDK 8.x
- WebView2 Runtime (for the PDF viewer)

Build:

```bat
dotnet build "DevotionDesk\DevotionDesk.csproj" -c Release
```

Run:

```bat
dotnet run --project "DevotionDesk\DevotionDesk.csproj"
```

Publish a self-contained Windows build:

```bat
dotnet publish "DevotionDesk\DevotionDesk.csproj" -c Release -r win-x64 --self-contained true -p:PublishSingleFile=true -p:IncludeNativeLibrariesForSelfExtract=true -o "artifacts/publish"
```

Run the automated tests:

```bat
dotnet test "DevotionDesk.Tests\DevotionDesk.Tests.csproj" -c Release
```

## Data Location

DevotionDesk stores local data under:

- `%LOCALAPPDATA%\DevotionDesk\`

Existing `settings.json`, `pdf_reader_state.json`, `BibleCache`, `BibleSources`, and `Devotionals` stay compatible with v1. Notes are saved as Markdown under `%LOCALAPPDATA%\DevotionDesk\Notes\`. Bookmarks are stored in `bookmarks.json`.

## License

MIT (see `LICENSE`).

## Third-Party Notices

See `THIRD_PARTY_NOTICES.md`.

## Installer / Releases

When a version tag like `v2.0.0` is pushed, GitHub Actions builds:

- A portable zip (self-contained)
- A Windows installer (Inno Setup)

You can download them from the GitHub Releases page.
