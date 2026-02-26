# CLAUDE.md

This file provides guidance to Claude Code (claude.ai/code) when working with code in this repository.

## Build & Run

```bash
# Build
cd src/NeastCatalogEditor
dotnet build --configuration Release

# Run (or use start.bat)
dotnet run --configuration Release
```

Target: .NET 9.0, WPF (Windows only)

## Architecture

**Schema-driven WPF catalog editor** for the Neastverse Unity game project. Edits JSON files in `Neastverse/Assets/_Project/Catalog/`.

### Stack
- **WPF-UI 3.0.5** (Fluent design controls)
- **CommunityToolkit.Mvvm** (ObservableObject, RelayCommand)
- **Microsoft.Extensions.DependencyInjection** (service container)
- **NAudio + NAudio.Vorbis** (audio playback)
- **System.Text.Json** (JSON I/O via JsonNode)

### MVVM + DI Pattern

`App.xaml.cs` is the composition root. All services registered as singletons, ViewModels as transient (fresh per page). Static `App.GetService<T>()` used by FormBuilder and other static classes.

Navigation is Frame-based in `MainWindow.xaml.cs` with methods like `NavigateToCatalogList(categoryName)` and `NavigateToCatalogEditor(...)`.

### Schema System

Each data type has a `CatalogSchemaDefinition` in `Schemas/Definitions/`. Schemas define:
- `CategoryName`, `CatalogSubPath` — maps to JSON folder
- `IdField`, `NameField` — primary identifiers
- `Fields[]` — `FieldDefinition` array driving dynamic UI generation
- `IsArrayWrapper` / `ArrayWrapperProperty` — for wrapped JSON structures (e.g., EnemyGroups)
- `GroupName` — navigation sidebar grouping ("基本", "バトル", "マップ", "システム")

New data types: create `Schemas/Definitions/FooSchema.cs` with static `Create()` method, then register in `SchemaRegistry` constructor.

### Field Types (`FieldType` enum)

| Type | UI Control | Key Properties |
|------|-----------|----------------|
| String / TextArea | TextBox | IsReadOnly |
| Int / Float | NumberBox | MinValue, MaxValue |
| Bool | ToggleSwitch | — |
| Enum | ComboBox | EnumValues[] |
| IdReference | Editable ComboBox | ReferenceCategory, ReferenceIdField |
| AudioFile | Editable ComboBox + Play button | AudioSubDirectory ("BGM" or "SE") |
| Color | RGBA sliders + preview | ObjectFields for r/g/b/a |
| Array | Repeatable item groups | ArrayItemFields[] |
| Object | Nested fields | ObjectFields[] |
| StringArray | List + add/remove | — |

`FormBuilder.cs` (static) generates WPF controls from `FieldDefinition` via a switch on `FieldType`. Adding a new field type requires: enum value → FieldDefinition property (if needed) → FormBuilder case + Create method → GetDefaultForFieldType update.

### Data Flow

```
JSON files (_Project/Catalog/) → CatalogFileService.LoadAll() → CatalogEditorViewModel
  → FormBuilder renders UI → user edits → UpdateField() → UndoRedoService tracks state
  → SaveCommand → CatalogFileService.Save() → JSON file
```

### Key Services

| Service | Purpose |
|---------|---------|
| `CatalogFileService` | JSON load/save, array wrapper support, deep clone |
| `AppSettingsService` | Persisted settings in `%LOCALAPPDATA%\NeastCatalogEditor\` |
| `ValidationService` | Per-item + cross-reference validation |
| `SaeFileService` | Character sprites/animations/sounds editor data |
| `ThemeService` | Runtime theme switching (10 themes in `Themes/`) |
| `AudioPlaybackHelper` | NAudio wrapper for OGG/MP3/WAV playback |

### Path Resolution

`AppSettingsService.CatalogBasePath` → root of the Neastverse Unity project (auto-detected to `K:\Work\UnityProject\NeastverseProject\Neastverse`).

- Catalog JSON: `{CatalogBasePath}/Assets/_Project/Catalog/{CatalogSubPath}/`
- Audio files: `{CatalogBasePath}/Assets/_Content/Audio/{BGM|SE}/`
- Sprite images: `{CatalogBasePath}/Assets/_Content/Images/Characters/`

### Adding a New Theme

1. Create `Themes/MyTheme.xaml` with SolidColorBrush and GradientBrush resources
2. Add entry to `ThemeService.AvailableThemes` dictionary
3. Reference `NeastSharedStyles.xaml` for custom control templates (AccentBar, glow effects)

### 根本原因の追求（自問チェックリスト）

コードを書く前・問題に対処する前に、必ず以下を自問すること:

1. **「なぜこのエラーが起きているのか？」** — エラーや不具合に遭遇したら、まず原因を調べる。try/catchで握り潰す、nullチェックで回避する、デフォルト値で誤魔化す、別の方法で迂回する、といった「対処」に飛びつかない
2. **「この修正は原因を直しているか、それとも症状を隠しているだけか？」** — 修正を書いた後に振り返る。フォールバックやガード節を追加しただけなら、それは症状隠し
3. **「この問題をスルーしていないか？」** — 警告・文字化け・想定外の挙動を見たら、無視せずに原因を調べる。「動いてるからいい」は禁止
4. **「そもそもこの設計は正しいのか？」** — 実装に入る前に、アプローチ自体が妥当か立ち止まって考える。不要なファイルを作ろうとしていないか、冗長な仕組みを足そうとしていないか、既存の仕組みで十分ではないか
