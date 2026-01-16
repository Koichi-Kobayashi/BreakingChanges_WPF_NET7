# WPF 破壊的変更Playground（.NET 6 → .NET 7）

このリポジトリは、**.NET 6 から .NET 7 へアップグレードした際に発生する  
WPF の破壊的変更・挙動差分を「実際に動かして確認する」ための検証用Playground**です。

公式ドキュメントの抽象的な breaking changes を読む代わりに、

- ❌ **何が壊れるのか**
- ✅ **どう直すのが安全なのか**

を、**実際の WPF アプリを起動して目で確認**できます。

---

## ✨ 特徴

- ✅ **マルチプロジェクト構成**（1プロジェクト = 1破壊的変更テーマ）
- ✅ **マルチターゲット**
  - `net6.0-windows`
  - `net7.0-windows`
- ✅ 各アプリに **BAD / FIX 切り替え UI** を搭載
- ✅ 実行中のフレームワークを
  - **ウィンドウタイトル**
  - **ログ**
  に表示
- ✅ DataGrid / キー入力 / ContextMenu / Drag & Drop など  
  **実務で踏みやすい WPF 問題に特化**

---

## 📂 ソリューション構成

BreakingChanges/
├─ BreakingChanges.sln
├─ Directory.Build.props
├─ 01_ContextMenu_DetachedOwner
├─ 02_DataGrid_CtrlArrow_HeaderConflict
├─ 03_DataGrid_F2_Delete_Arrow_RenameEdit
├─ 04_DragDrop_TextFormats
├─ 05_FocusVisual_GlobalOverride
└─ 06_ComboBox_ToolTip_ContainerVsTemplate


各フォルダは **単体で起動可能な WPF アプリ**です。

---

## 🚀 使い方

### 1️⃣ ソリューションを開く

BreakingChanges/BreakingChanges.sln


---

### 2️⃣ スタートアッププロジェクトを選択

Visual Studio で  
**右クリック →「スタートアップ プロジェクトに設定」**

---

### 3️⃣ ターゲットフレームワークを切り替える

- Configuration Manager  
- または プロジェクトのプロパティ → アプリケーション

から以下を切り替えます：

- `net6.0-windows`
- `net7.0-windows`

---

### 4️⃣ 実行して挙動を比較

- 画面内の **FIX チェックを ON / OFF**
- キー操作・フォーカス・挙動の違いを確認
- ウィンドウタイトルで実行中のフレームワークを確認：

[.NETCoreApp,Version=v6.0]
[.NETCoreApp,Version=v7.0]


---

## 🧪 含まれている検証シナリオ

---

### 01) ContextMenu – Owner がツリー外に出た場合

**問題点**
- `ContextMenu` の `PlacementTarget` が  
  `Popup` のクローズや仮想化で **VisualTree から外れる**
- .NET 6 では動いていたコードが不安定／壊れる

**対策**
- Owner がツリー外かを検出
- **新しい ContextMenu を生成**
- `PlacementTarget=Window` や `MousePoint` に切り替えて表示

---

### 02) DataGrid – Ctrl + ← / → キー競合

**問題点**
- `DataGridColumnHeader` にフォーカスがあると
- `Ctrl + ← / →` が **アプリ側で拾えない**
- ヘッダー既定処理に吸われる

**対策**
- `DataGridColumnHeader` に **ClassHandler を登録**
- `PreviewKeyDown` で先取りしてアプリショートカットとして処理

---

### 03) DataGrid – F2 / Delete / 矢印キーの競合（リネーム）

**問題点**
- F2（リネーム）
- Delete / Backspace
- ← →（キャレット移動）

が、

- DataGrid
- TextBox
- Window ショートカット

の間で競合し、挙動が不安定になる

**対策**
- 編集状態をガード
- **TextBox 側でキー入力を先に処理**
- 以下を自前実装：
  - 自然な Delete / Backspace
  - キャレット移動
  - Ctrl + ← / → の単語移動
- リネーム開始時に **拡張子を除外してファイル名のみ選択**

➡️ ファイルエクスプローラー系 UI に最も近い挙動です。

---

### 04) Drag & Drop – テキスト形式の違い

**問題点**
- `DataFormats.StringFormat` 前提の実装
- .NET 7 では TextBox 由来の D&D で **入らない場合がある**

**対策**
- 以下の優先順位で取得：
  1. `UnicodeText`
  2. `Text`
  3. `StringFormat`
- `GetFormats()` をログに出して確認

---

### 05) FocusVisualStyle – 全体上書きの罠

**問題点**
- `SystemParameters.FocusVisualStyleKey` を上書きしても
- **個別 Style / ControlTemplate が優先される**
- 一部のコントロールだけフォーカス枠が残る

**対策**
- `Style TargetType=Control` の **暗黙スタイル**で統一
- 明示的な Style でも同じ方針を貫く

---

### 06) ComboBox – ToolTip の安定性

**問題点**
- `ItemTemplate` 内の `TextBlock.ToolTip`
- 環境やレイアウトによって **表示が不安定**

**対策**
- `ComboBoxItem`（コンテナ）側に `ToolTip` を設定
- 仮想化・再利用でも安定

---

## 🎯 このリポジトリの目的

公式の breaking changes 一覧は：

- 抽象的
- 範囲が広い
- 実務でどう影響するか分かりにくい

このリポジトリは：

- ✅ **最小再現コード**
- ✅ **目で見て分かる挙動差**
- ✅ **そのまま使える修正版**

を提供することを目的としています。

---

## 📜 ライセンス

MIT License

---

## 🙏 補足

- すべての例は **小さいが実務で起きやすいケース**を厳選しています
- WPF のバージョンアップ検証
- GitHub Issue / バグレポート用 repro

として自由に使ってください。
