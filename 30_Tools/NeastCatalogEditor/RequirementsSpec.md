# NeastCatalogEditor 要件定義書

| 項目 | 内容 |
|------|------|
| プロダクト名 | Neast Catalog Editor |
| バージョン | 1.0 |
| 最終更新 | 2026-02-26 |
| 対象プロジェクト | Neastverse（Unity キャラ育成＋CTBバトルゲーム） |

---

## 1. 概要

### 1.1 目的

NeastverseのゲームデータをGUIで安全に編集するデスクトップツール。UnityのJSON→ScriptableObject自動変換パイプラインと連携し、JSONファイルを直接編集する。

### 1.2 解決する課題

| 課題 | 解決策 |
|------|--------|
| JSONの手動編集はミスが多い | スキーマ駆動の動的フォームUI |
| IDの参照整合性が壊れやすい | クロスリファレンス自動検証 |
| 14種類のデータ型に個別UIが必要 | スキーマ定義1つで自動生成 |
| 素材（画像/音声）の管理が煩雑 | SAEエディタ + 音量正規化ツール統合 |

### 1.3 ユーザー

- ゲーム開発者（1名、個人開発）
- Windows環境限定

---

## 2. 技術スタック

| カテゴリ | 技術 | バージョン |
|----------|------|-----------|
| ランタイム | .NET | 9.0 |
| UIフレームワーク | WPF | 3.0 |
| デザインシステム | WPF-UI (Fluent) | 3.0.5 |
| MVVM | CommunityToolkit.Mvvm | 8.4.0 |
| DI | Microsoft.Extensions.DependencyInjection | 9.0.1 |
| JSON | System.Text.Json (JsonNode) | ビルトイン |
| 音声再生 | NAudio + NAudio.Vorbis | 2.2.1 / 1.5.0 |

データベース不使用。ファイルベースJSON I/O。

---

## 3. アーキテクチャ

### 3.1 全体構成

```
┌─────────────────────────────────────────────────┐
│ Views (XAML)                                    │
│  MainWindow → Frame → Pages/Controls/Dialogs   │
├─────────────────────────────────────────────────┤
│ ViewModels (CommunityToolkit.Mvvm)              │
│  ObservableObject + RelayCommand                │
├─────────────────────────────────────────────────┤
│ Services (Singleton)                            │
│  CatalogFileService, ValidationService, etc.    │
├─────────────────────────────────────────────────┤
│ Schemas (定義)                                   │
│  SchemaRegistry → CatalogSchemaDefinition[]     │
├─────────────────────────────────────────────────┤
│ Helpers (Static)                                │
│  FormBuilder, JsonHelper, PathHelper, etc.      │
├─────────────────────────────────────────────────┤
│ File System                                     │
│  Neastverse/Assets/_Project/Catalog/*.json      │
│  Neastverse/Assets/_Content/Audio|Images/       │
└─────────────────────────────────────────────────┘
```

### 3.2 MVVM + DI パターン

- **Composition Root**: `App.xaml.cs` で全サービス・ViewModelを登録
- **Service**: Singleton（共有状態）
- **ViewModel**: Transient（ページ遷移ごとに新規インスタンス）
- **Navigation**: Frame ベース。`MainWindow.xaml.cs` が `NavigateTo*()` メソッドを提供
- **ページ間通信**: イベント（EditRequested, BackRequested, CharacterSelected）

### 3.3 スキーマ駆動アーキテクチャ

```
CatalogSchemaDefinition
├── CategoryName: string          // "Enemies"
├── DisplayName: string           // "敵キャラ"
├── CatalogSubPath: string        // "Battle/Enemies"
├── GroupName: string             // "バトル"
├── IdField: string               // "enemyId"
├── NameField: string             // "enemyName"
├── IconGlyph: string             // Fluent icon
├── IsReadOnly: bool              // true → 閲覧のみ
├── IsArrayWrapper: bool          // true → { "enemies": [...] } 形式
├── ArrayWrapperProperty: string  // "enemies"
└── Fields: FieldDefinition[]     // UI生成用フィールド定義
```

新しいデータ型の追加手順:
1. `Schemas/Definitions/FooSchema.cs` を作成（`static Create()` メソッド）
2. `SchemaRegistry` コンストラクタに `Register(FooSchema.Create())` を追加

コード変更はこの2箇所のみ。UIは自動生成される。

### 3.4 データフロー

```
JSON files (Catalog/)
  ↓ CatalogFileService.LoadAll()
CatalogListViewModel (一覧表示・フィルタ・検索)
  ↓ Edit選択
CatalogEditorViewModel + FormBuilder (動的フォーム生成)
  ↓ ユーザー編集
UndoRedoService (変更追跡)
  ↓ Save
CatalogFileService.SaveItem() → JSON更新
  ↓ Unity PlayMode開始
JSON→SO自動変換パイプライン → ScriptableObject生成
```

---

## 4. 機能要件

### 4.1 カタログ管理（コア機能）

#### 4.1.1 対応データ型（14種）

| # | スキーマ | パス | グループ | ID | ArrayWrapper | 備考 |
|---|---------|------|---------|-----|:---:|------|
| 1 | Items | Items | 基本 | itemId | - | アイテム |
| 2 | Characters | Characters | 基本 | characterId | - | キャラクター基本情報 |
| 3 | Stories | Story | 基本 | storyId | - | ストーリー定義 |
| 4 | Scenarios | Scenarios | 基本 | scenarioId | - | **読み取り専用** |
| 5 | ScreenSettings | ScreenSettings | 基本 | sceneId | - | 画面BGM/背景設定 |
| 6 | Enemies | Battle/Enemies | バトル | enemyId | Yes | 敵データ（20フィールド）|
| 7 | EnemyGroups | Battle/EnemyGroups | バトル | groupId | Yes | 敵グループ |
| 8 | BattleCharacterStatus | Battle/BattleCharacterStatus | バトル | characterId | - | バトルステータス |
| 9 | EffectTimelines | Battle/Effects | バトル | effectId | - | エフェクトタイムライン |
| 10 | Quests | Map/Quests | マップ | questId | - | クエスト |
| 11 | Areas | Map/Areas | マップ | areaId | - | エリア |
| 12 | Chapters | Map/Chapters | マップ | chapterId | - | チャプター |
| 13 | Commissions | System/Commissions | システム | commissionId | - | 委託書 |
| 14 | RecruitTags | System/RecruitTags | システム | tagId | - | 人材発掘タグ |

#### 4.1.2 フィールド型（14種）

| FieldType | UIコントロール | 主要プロパティ |
|-----------|---------------|---------------|
| String | TextBox | IsReadOnly |
| TextArea | 複数行TextBox | IsReadOnly |
| Int | NumberBox | MinValue, MaxValue |
| Float | NumberBox | MinValue, MaxValue |
| Bool | ToggleSwitch | — |
| Enum | ComboBox | EnumValues[] |
| Color | RGBAスライダー + プレビュー | ObjectFields（r/g/b/a） |
| Array | 繰り返しグループ + 追加/削除 | ArrayItemFields[] |
| Object | ネストされたフィールド群 | ObjectFields[] |
| IdReference | 編集可能ComboBox（候補リスト） | ReferenceCategory, ReferenceIdField |
| FilePath | TextBox + 参照ボタン | — |
| StringArray | リスト + 追加/削除ボタン | — |
| KeyValue | キー・バリューペア | — |
| AudioFile | 編集可能ComboBox + 再生ボタン | AudioSubDirectory ("BGM" / "SE") |

#### 4.1.3 一覧ページ (CatalogListPage)

- カテゴリ内全アイテムをテーブル表示
- カラム: ID, Name, + スキーマ定義のカスタムカラム
- リアルタイム検索フィルタ
- 新規作成ボタン → NewItemDialog
- 編集ボタン → CatalogEditorPage
- 削除ボタン（ArrayWrapper以外）
- ファイルサイズ表示

#### 4.1.4 編集ページ (CatalogEditorPage)

- FormBuilder によるスキーマ駆動の動的フォーム
- 必須フィールド表示（`*` マーク）
- フィールド説明文表示
- 保存 / キャンセルボタン
- バリデーションエラーのインライン表示
- 読み取り専用スキーマ（Scenarios）は閲覧モード

#### 4.1.5 新規アイテム作成 (NewItemDialog)

- IDフィールド入力
- スキーマのデフォルト値で初期化
- ID重複チェック
- 作成後 → 編集ページへ遷移

### 4.2 ダッシュボード

| 機能 | 詳細 |
|------|------|
| 統計パネル | カテゴリ別ファイル数・合計サイズ |
| バリデーションエラー | 全カタログ横断検証結果（上限50件表示） |
| クロスリファレンスエラー | ID参照整合性エラー（上限50件表示） |
| グローバル検索 | 全カタログ横断テキスト検索（上限100件） |
| リフレッシュ | 検証 + 参照チェック再実行 |

### 4.3 バリデーション

#### 4.3.1 アイテムバリデーション (ValidationService)

| チェック項目 | 内容 |
|-------------|------|
| 必須フィールド | 空でないこと |
| 型チェック | フィールド型とJSON値型の一致 |
| Enum値 | 定義済み値リスト内であること |
| 数値範囲 | MinValue / MaxValue 制約 |
| ID重複 | 同一カテゴリ内でIDが一意であること |
| 不明フィールド | スキーマ未定義のフィールド検出（警告） |
| 欠落フィールド | 必須でないが定義済みフィールドの欠落検出（警告） |

#### 4.3.2 クロスリファレンス検証 (CrossReferenceService)

| チェック項目 | 内容 |
|-------------|------|
| ID参照先存在確認 | `ReferenceCategory` 指定フィールドのID先が存在すること |
| StringArray参照 | 文字列配列内の各IDが参照先に存在すること |
| ネスト配列参照 | 配列内オブジェクトのID参照も検証 |
| レポート | 参照元（カテゴリ/ファイル/フィールド）→ 参照先（カテゴリ/ID）|

### 4.4 SAEエディタ（スプライト / アニメーション / サウンド）

#### 4.4.1 キャラクター選択ページ

- `Character/Catalog/` 配下のキャラクター一覧表示
- キャラクター選択 → SAEエディタへ遷移

#### 4.4.2 スプライトタブ (SpriteDbTab)

| 機能 | 詳細 |
|------|------|
| ツリービュー | グループ / インデックス の階層表示 |
| プレビュー | 選択スプライトの画像プレビュー |
| ピボット編集 | X / Y（0.0〜1.0） |
| メモ | 自由記述 |
| ファイルパス | `Battle/{charId}/` からの相対パス |

#### 4.4.3 アニメーションタブ (AnimationDbTab)

| 機能 | 詳細 |
|------|------|
| アクション一覧 | actionId / actionName / loop |
| フレーム編集 | group, index, offsetX, offsetY, ticks, soundGroup, soundIndex |
| フレーム追加/削除 | — |

#### 4.4.4 サウンドタブ (SoundDbTab)

| 機能 | 詳細 |
|------|------|
| サウンド一覧 | group / index |
| ファイルパス | 音声ファイルパス指定 |
| 音量 | 0.0〜1.0 |
| プレビュー再生 | NAudio による OGG/MP3/WAV 再生 |
| メモ | 自由記述 |

### 4.5 音量正規化 (AudioNormalizePage)

| 項目 | 詳細 |
|------|------|
| 入力フォルダ | フォルダブラウザで選択 |
| LUFS設定 | BGM: -18, SE: -14, デフォルト: -16 |
| TruePeak | 上限値スライダー |
| LoudnessRange | レンジスライダー |
| 並列数 | ワーカースレッド数 |
| 出力形式 | .ogg / .mp3 / .wav 選択 |
| 出力サフィックス | `_norm`（デフォルト） |
| 実行/キャンセル | 外部スクリプト（ffmpeg）実行 |
| ログ出力 | stdout/stderr のリアルタイム表示 |

### 4.6 シナリオビューア (ScenarioViewerPage)

- 読み取り専用（シナリオJSONは専用ツールで編集）
- メッセージ配列の構造化表示（話者、テキスト）
- 戻るボタン → 一覧ページ

### 4.7 テーマシステム

#### 4.7.1 搭載テーマ（10種）

| # | テーマ名 | 特徴 |
|---|---------|------|
| 1 | NeastverseOriginal | ゲーム内カラーパレット |
| 2 | MaterialDark | Google Material Design |
| 3 | Dracula | Dracula 公式カラー |
| 4 | SolarizedDark | Solarized スキーム |
| 5 | NordAurora | Arctic パレット |
| 6 | MonokaiPro | Sublime Editor テーマ |
| 7 | MidnightGold | ダーク＋ゴールドの高級感 |
| 8 | Glassmorphism | すりガラスエフェクト |
| 9 | GitHubDimmed | GitHub ダークモード |
| 10 | CyberpunkNeon | ネオン＋グリッチ |

#### 4.7.2 テーマ構成要素

- SolidColorBrush: 40+ 色定義（primary, secondary, tertiary, background, control等）
- GradientBrush: 10+ グラデーション（sidebar, panel, accent, glow）
- カスタムStyle: ナビゲーションボタン、セクションラベル、フォームコントロール
- ControlTemplate: カスタムボーダー、シャドウ、グロー効果（NeastSharedStyles.xaml）

#### 4.7.3 ランタイム切替

- SettingsPage のドロップダウンで即時切替
- 選択はAppSettingsServiceで永続化

### 4.8 Undo/Redo

| 項目 | 詳細 |
|------|------|
| スコープ | エディタセッション単位（ページ遷移でリセット） |
| 実装 | コマンドベース（UndoRedoService） |
| 永続化 | なし（インメモリのみ） |

### 4.9 グローバル検索 (SearchService)

| 検索対象 | 詳細 |
|---------|------|
| ID | IdField の値 |
| Name | NameField の値 |
| ファイル名 | JSONファイル名 |
| 文字列フィールド | 全String型フィールドの値 |
| 結果上限 | 100件 |

---

## 5. 非機能要件

### 5.1 パス解決

| パス種別 | 解決方法 |
|---------|---------|
| カタログJSON | `{CatalogBasePath}/Assets/_Project/Catalog/{CatalogSubPath}/` |
| オーディオファイル | `{CatalogBasePath}/Assets/_Content/Audio/{BGM\|SE}/` |
| スプライト画像 | `{CatalogBasePath}/Assets/_Content/Images/Characters/` |
| アプリ設定 | `%LOCALAPPDATA%\NeastCatalogEditor\` |

`CatalogBasePath` は `AppSettingsService` が自動検出（`K:\Work\UnityProject\NeastverseProject\Neastverse`）。初回起動時にSettingsPageで設定。

### 5.2 ロギング

- `AppLogger` によるファイルベースログ
- 日次ローテーション
- ログレベル: Info / Warning / Error

### 5.3 起動フロー

```
App() → DI構築
  ↓
OnStartup() → Logger + AppSettings + Theme 初期化
  ↓
MainWindow.OnLoaded()
  ├─ CatalogBasePath設定済み → Dashboard
  └─ 未設定 → SettingsPage（パス設定を促す）
```

### 5.4 パフォーマンス

- 全カタログ一括ロード（起動時、数百ファイル規模）
- 検索はインメモリフィルタリング（DB不使用）
- 画像キャッシュ（SpriteImageHelper）

### 5.5 制約事項

- Windows専用（WPF依存）
- .NET 9.0 必須
- シングルユーザー（排他制御なし）
- Undo永続化なし（セッション内のみ）

---

## 6. ファイル構成

```
NeastCatalogEditor/
├── NeastCatalogEditor.sln
├── CLAUDE.md                         # 開発ガイダンス
├── start.bat                         # クイック起動
├── RequirementsSpec.md               # 本ドキュメント
├── ClaudeDoc/ChangeReports/          # 変更履歴
│
└── src/NeastCatalogEditor/
    ├── NeastCatalogEditor.csproj      # .NET 9.0 WPF
    ├── App.xaml(.cs)                  # DI Composition Root
    │
    ├── Helpers/                       # 静的ユーティリティ
    │   ├── FormBuilder.cs             #   FieldType → WPFコントロール生成
    │   ├── JsonHelper.cs              #   JSON読み書き
    │   ├── PathHelper.cs              #   パス解決
    │   ├── SpriteImageHelper.cs       #   画像読込・キャッシュ
    │   └── AudioPlaybackHelper.cs     #   NAudio音声再生ラッパー
    │
    ├── Models/                        # データモデル
    │   ├── SpriteEntry.cs
    │   ├── SoundEntry.cs
    │   └── AnimationAction.cs
    │
    ├── Schemas/                       # スキーマ定義
    │   ├── CatalogSchemaDefinition.cs #   スキーマ基底
    │   ├── FieldDefinition.cs         #   フィールドメタデータ
    │   ├── FieldType.cs               #   フィールド型列挙（14種）
    │   ├── SchemaRegistry.cs          #   全スキーマ登録（14種）
    │   └── Definitions/               #   各データ型のスキーマ定義
    │       ├── ItemSchema.cs
    │       ├── CharacterSchema.cs
    │       ├── EnemySchema.cs
    │       ├── ... (計14ファイル)
    │       └── ScenarioSchema.cs
    │
    ├── Services/                      # ビジネスロジック
    │   ├── CatalogFileService.cs      #   JSON I/O + ArrayWrapper
    │   ├── ValidationService.cs       #   フィールド検証
    │   ├── CrossReferenceService.cs   #   ID参照整合性チェック
    │   ├── SearchService.cs           #   全文検索
    │   ├── UndoRedoService.cs         #   Undo/Redo スタック
    │   ├── SaeFileService.cs          #   SAEデータ I/O
    │   ├── ThemeService.cs            #   テーマ切替（10テーマ）
    │   ├── AudioNormalizeService.cs   #   LUFS正規化（外部スクリプト）
    │   ├── AppSettingsService.cs      #   設定永続化
    │   └── AppLogger.cs               #   ファイルログ
    │
    ├── ViewModels/                    # MVVM ViewModel
    │   ├── MainWindowViewModel.cs     #   ナビゲーション + サイドバー
    │   ├── DashboardViewModel.cs      #   統計・検証・検索
    │   ├── CatalogListViewModel.cs    #   一覧・フィルタ・ページング
    │   ├── CatalogEditorViewModel.cs  #   単一アイテム編集
    │   ├── SettingsViewModel.cs       #   パス設定
    │   ├── AudioNormalizeViewModel.cs  #   音量正規化UI
    │   ├── SpriteDbViewModel.cs       #   スプライト編集
    │   └── SaeCharacterSelectViewModel.cs
    │
    ├── Views/                         # WPF UI
    │   ├── MainWindow.xaml(.cs)       #   FluentWindow コンテナ
    │   ├── Pages/                     #   各ページ（8ページ）
    │   │   ├── DashboardPage.xaml(.cs)
    │   │   ├── CatalogListPage.xaml(.cs)
    │   │   ├── CatalogEditorPage.xaml(.cs)
    │   │   ├── SettingsPage.xaml(.cs)
    │   │   ├── AudioNormalizePage.xaml(.cs)
    │   │   ├── SaeCharacterSelectPage.xaml(.cs)
    │   │   ├── SaeEditorPage.xaml(.cs)
    │   │   └── ScenarioViewerPage.xaml(.cs)
    │   ├── Controls/                  #   再利用コントロール（3タブ）
    │   │   ├── SpriteDbTab.xaml(.cs)
    │   │   ├── SoundDbTab.xaml(.cs)
    │   │   └── AnimationDbTab.xaml(.cs)
    │   └── Dialogs/
    │       └── NewItemDialog.xaml(.cs)
    │
    ├── Themes/                        # テーマリソース（10テーマ）
    │   ├── NeastSharedStyles.xaml      #   共有ControlTemplate
    │   ├── NeastverseOriginalTheme.xaml
    │   ├── MaterialDarkTheme.xaml
    │   ├── ... (計10ファイル)
    │   └── CyberpunkNeonTheme.xaml
    │
    └── scripts/                       # 外部スクリプト（ビルド出力にコピー）
```

---

## 7. Unity連携

### 7.1 データパイプライン

```
NeastCatalogEditor (JSON編集)
  ↓ 保存
Assets/_Project/Catalog/{Feature}/*.json
  ↓ PlayMode開始 or 手動再生成
Assets/_Project/Features/{Feature}/_Generated/*.asset (ScriptableObject)
  ↓ ランタイム
ゲーム内システムが SO を参照
```

### 7.2 対応するUnity側Importer

| カタログ | Unity側Importer |
|---------|----------------|
| Enemies | EnemyJsonImporter → EnemyData SO |
| Characters | CharacterBasicJsonImporter → CharacterBasicData SO |
| Items | ItemJsonImporter → ItemData SO |
| Scenarios | ScenarioJsonImporter → ScenarioMessage SO |
| ScreenSettings | ScreenSettingsJsonImporter → ScreenSettingsData SO |
| CharacterDecks | CharacterDeckJsonImporter → CharacterDeckData SO |

### 7.3 カタログフォルダマッピング

NeastCatalogEditor の `CatalogSubPath` とUnity側 `Features/{Feature}/Catalog/` の対応:

| CatalogSubPath | Unity側パス |
|---------------|------------|
| Items | Features/Item/Catalog/ |
| Characters | Features/Character/Catalog/BasicData/ |
| Battle/Enemies | Features/Battle/Catalog/Enemies/ |
| Battle/EnemyGroups | Features/Battle/Catalog/EnemyGroups/ |
| Battle/BattleCharacterStatus | Features/Battle/Catalog/BattleCharacterStatus/ |
| Battle/Effects | Features/Battle/Catalog/Effects/ |
| Map/Quests | Features/Map/Catalog/Quests/ |
| Scenarios | Features/Story/Catalog/Scenarios/ |

---

## 8. 拡張ポイント

### 8.1 新データ型の追加

1. `Schemas/Definitions/FooSchema.cs` 作成
2. `SchemaRegistry` に `Register(FooSchema.Create())` 追加
3. 対応するUnity側Importerを作成（JSON→SO）

**UIコード変更不要。** FormBuilderがスキーマから自動生成。

### 8.2 新フィールド型の追加

1. `FieldType` enumに値追加
2. `FieldDefinition` に必要なプロパティ追加
3. `FormBuilder` に `case FieldType.NewType:` 分岐追加
4. `GetDefaultForFieldType()` にデフォルト値追加

### 8.3 新テーマの追加

1. `Themes/MyTheme.xaml` 作成（既存テーマをコピーしてカラー変更）
2. `ThemeService.AvailableThemes` に登録

---

## 9. 現状の制限事項と今後の検討課題

| カテゴリ | 内容 | 優先度 |
|---------|------|--------|
| バッチ編集 | 複数アイテムの一括変更機能なし | 中 |
| Undo永続化 | セッション内のみ（ディスク保存なし） | 低 |
| インポート/エクスポート | CSV/Excel形式の入出力なし | 低 |
| 差分/マージ | 競合解決ツールなし | 低 |
| Scenarios | 読み取り専用（編集は別ツール） | 仕様 |
| プラグインシステム | カスタムスクリプト/拡張機構なし | 低 |
| マルチプラットフォーム | Windows限定（WPF依存） | 対象外 |
