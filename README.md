[English](README.md) | [日本語](README.ja.md)

# WPF Breaking Changes Playground (.NET 6 → .NET 7)

This repository is a **hands-on playground to reproduce and understand WPF breaking / behavior changes**
when upgrading from **.NET 6 to .NET 7**.

Instead of reading abstract breaking-change lists, you can **run real WPF apps**, switch the
**startup project** and **target framework**, and immediately see:

- ❌ What breaks / behaves differently
- ✅ How to fix it in a robust, production-safe way

---

## ✨ Features

- ✅ **Multi-project solution** (each project = one breaking-change scenario)
- ✅ **Multi-targeted**: `net6.0-windows` / `net7.0-windows`
- ✅ **BAD / FIX toggle** inside each app
- ✅ **Runtime framework is shown**
  - In the **window title**
  - In the **log output**
- ✅ Focused on **real-world WPF issues** (DataGrid, keyboard routing, ContextMenu, Drag & Drop, etc.)

---

## 📂 Solution Structure

BreakingChanges_WPF_NET7
├─ BreakingChanges.sln
├─ Directory.Build.props
├─ 01_ContextMenu_DetachedOwner
├─ 02_DataGrid_CtrlArrow_HeaderConflict
├─ 03_DataGrid_F2_Delete_Arrow_RenameEdit
├─ 04_DragDrop_TextFormats
├─ 05_FocusVisual_GlobalOverride
└─ 06_ComboBox_ToolTip_ContainerVsTemplate

Each folder is a **standalone WPF app**.

---

## 🚀 How to Use

### 1️⃣ Open the solution

BreakingChanges_WPF_NET7/BreakingChanges.sln


### 2️⃣ Select a startup project
Right-click a project → **Set as Startup Project**

### 3️⃣ Choose the target framework
In Visual Studio:
- Configuration Manager  
- or Project Properties → Application  

Select:
- `net6.0-windows`
- `net7.0-windows`

### 4️⃣ Run and compare
- Toggle **FIX ON / OFF** inside the app
- Observe:
  - Keyboard behavior
  - Focus behavior
  - Drag & Drop formats
  - ContextMenu stability
- Check the **window title**:
[.NETCoreApp,Version=v6.0]
[.NETCoreApp,Version=v7.0]


---

## 🧪 Included Scenarios

### 01) ContextMenu – Detached Owner
**Problem**
- ContextMenu breaks when its `PlacementTarget` is removed from the VisualTree  
  (Popup closed, virtualization, etc.)

**Fix**
- Detect detached owner
- Recreate ContextMenu with a safe `PlacementTarget` (Window / MousePoint)

---

### 02) DataGrid – Ctrl+← / → Key Conflict
**Problem**
- `DataGridColumnHeader` captures Ctrl+Arrow before the app can handle it

**Fix**
- Register a **class-level PreviewKeyDown handler**
- Intercept keys before default header logic

---

### 03) DataGrid – F2 / Delete / Arrow Rename Conflicts
**Problem**
- F2 rename, Delete, Backspace, Arrow keys conflict between:
  - DataGrid
  - TextBox
  - Window shortcuts

**Fix**
- Guard edit state
- Handle keys at **TextBox level**
- Implement:
  - Natural Delete / Backspace
  - Caret movement
  - Ctrl+Arrow word navigation
- Select filename **without extension** on rename

➡️ This scenario closely mirrors real file-explorer behavior.

---

### 04) Drag & Drop – Text Formats
**Problem**
- Assuming `DataFormats.StringFormat` breaks in .NET 7
- TextBox drag sources may not populate it consistently

**Fix**
- Prefer:
  1. `UnicodeText`
  2. `Text`
  3. `StringFormat`
- Log all available formats via `GetFormats()`

---

### 05) FocusVisualStyle – Global Override Trap
**Problem**
- Overriding `SystemParameters.FocusVisualStyleKey` does **not** affect:
  - Controls with explicit styles
  - Some control templates

**Fix**
- Use an **implicit `Style(typeof(Control))`**
- Enforce a consistent FocusVisual policy

---

### 06) ComboBox – ToolTip Stability
**Problem**
- ToolTip inside `ItemTemplate` behaves inconsistently
- Especially in complex layouts / virtualization

**Fix**
- Assign ToolTip on `ComboBoxItem` (container) instead of template content

---

## 🎯 Why This Repository Exists

Official breaking-change documents are:
- Broad
- Abstract
- Often unclear how they affect **real WPF apps**

This repo provides:
- ✅ Minimal repros
- ✅ Visual confirmation
- ✅ Production-ready fixes

---

## 📜 License

MIT

---

## 🙏 Notes

- All examples are intentionally **small but realistic**
- Designed for:
  - WPF developers
  - Framework upgrade verification
  - Bug reports / repro projects

