# Mass Renamer

A batch renaming tool for Unity. Rename Hierarchy objects and Project assets with a live preview, type-based prefixes, and team-shareable presets.

Menu `Tools  Mass Renamer`
Requires Unity 2022 LTS or newer
Dependencies None. One self-contained editor script, no external libraries.

---

## Features

- Three modes Sequential Rename, Search & Replace, Type Prefix
- Live preview see current and new names side by side before anything changes
- Conflict detection duplicate names, existing files, invalid characters and empty names are flagged in red and block the rename
- Presets save, load, update and delete naming rules; stored in a plain JSON file your team can commit
- Scene-safe Hierarchy renames are a single Undo step and mark the scene dirty
- Fast with large selections the preview only draws visible rows

---

## Quick Start

1. Open Tools  Mass Renamer.
2. Select objects in the Hierarchy or assets in the Project window.
3. Pick a mode and fill in the settings.
4. Check the Preview panel. Green means the name will change.
5. Click Rename.

The Rename button is disabled when nothing is selected, a required field is empty, or the preview contains errors.

---

## Modes

### Sequential Rename

Gives every selected item a base name plus a number.

 Setting  Description 
------
 Base Name  Text placed before the number (required) 
 Start Number  First number in the sequence 
 Increment By  Step between numbers. Negative values count down 
 Digit Padding  Minimum digits, 0-9. Padding 3 gives `001`, `002`. 0 means no padding 

Example Base `Enemy_`, Start `1`, Padding `2` gives `Enemy_01`, `Enemy_02`, `Enemy_03`.

### Search & Replace

Finds text in each selected name and replaces it.

 Setting  Description 
------
 Search For  Text to find (required) 
 Replace With  Replacement text. May be empty, which deletes the matched text 
 Case Sensitive  When off, `texture` also matches `Texture` 

Only the first match in each name is replaced. `Copy_Copy_Data` with Search `Copy` and Replace `Original` becomes `Original_Copy_Data`.

A result that would be an empty name is shown as an error.

### Type Prefix

Detects each item's type and adds the matching prefix, so you don't type a base name.

The panel shows a summary such as `Detected Texture x12, Material x3`.

Default prefixes

 Type  Prefix 
------
 Texture  `T_` 
 Material  `M_` 
 Prefab  `PF_` 
 Model (FBX etc.)  `SM_` 
 Mesh  `SM_` 
 Animation Clip  `AN_` 
 Animator Controller  `AC_` 
 Audio Clip  `AU_` 
 Shader  `SH_` 
 ScriptableObject  `SO_` 
 Scene file  `SC_` 
 Scene Object (Hierarchy)  none 
 Other  none 

Every prefix can be edited under the Prefix Rules foldout. Reset Rules to Defaults restores the table above.

An empty prefix means do not rename this type. Those items appear as Skipped in the preview.

Replace Existing Prefixes

 Setting  Behavior  Example (Material rule `M_`) 
---------
 On  A known prefix is swapped for the correct one. Recognizes both your current rules and the default prefixes, so changing a rule from `M_` to `MS_` still replaces old `M_` names  `M_Wood` with rule `MS_` gives `MS_Wood` 
 Off  The prefix is always added in front, even if a prefix is already there  `M_Wood` gives `M_M_Wood` 

With Replace on, a name that already starts with the correct prefix is left unchanged, so you never get `T_T_Wood`.

Caution with Replace on a name that merely starts with prefix-like letters is treated as prefixed. For example, a material called `T_Shirt` becomes `M_Shirt`, because `T_` is a known prefix.

---

## Sort By Hierarchy Order

Applies to all modes and affects both the preview order and the numbering order.

- On (default) follows Hierarchy sibling order for scene objects, and natural path order for assets (`Item2` before `Item10`).
- Off follows the order in which you selected the objects.

---

## Presets

The preset bar at the top of the window stores your configuration.

 Control  Action 
------
 Preset dropdown  Load a saved preset. All settings, including the mode and the full prefix table, are restored 
 Update  Overwrite the selected preset with current settings. Enabled only when settings differ from the saved preset 
 Delete  Remove the selected preset (asks for confirmation) 
 Save As + Save  Save current settings under a new name. Saving an existing name asks before overwriting 

Where presets are stored `ProjectSettingsMassRenamerPresets.json` in your project folder (next to `Assets`, not inside it). The file is created when you save your first preset.

Sharing with a team commit the JSON file to version control. Teammates get your presets automatically. The list refreshes when the window regains focus, so changes pulled from Git appear without reopening it.

---

## Undo and Saving

 Item type  Undo with Ctrl+Z  Notes 
---------
 Hierarchy objects  Yes, one step for the whole batch  Scene is marked dirty. Prefab instance overrides are recorded 
 Project assets  No  Assets are renamed on disk through Unity's AssetDatabase, which has no undo 
 Mixed selection  Hierarchy objects only  Asset renames stay 

The window shows a notice whenever the batch includes Project assets. Because asset renames cannot be undone, always check the green column in the preview before clicking Rename.

---

## Preview Colors

 Color  Meaning 
------
 Green, bold  Will be renamed 
 Grey  Unchanged, or skipped (reason shown) 
 Red  Problem (reason shown). The Rename button is disabled until it is fixed 

---

## Skipped Items

These are shown in the preview with a reason and are never renamed

- Assets inside Packages or any path outside `Assets` (read-only)
- Sub-assets, such as a material inside an FBX. Rename the parent file instead
- Objects flagged as not editable
- In Type Prefix mode, types whose prefix rule is empty

---

## Troubleshooting

The Rename button is greyed out.
Read the message under the settings. Common causes nothing selected, an empty Base Name or Search For field, no prefix rules defined, nothing would actually change, or an item has an error (red).

An asset shows asset with this name already exists.
A file with the new name is already in that folder. Change the name or settings.

An asset shows duplicate name in this batch.
Two items would end up with the same name in the same folder. For example, an Increment of 0 in Sequential mode.

I can't undo an asset rename.
Expected. See Undo and Saving.

I can't find `ProjectSettingsMassRenamerPresets.json`.
It is created on the first preset save. Look in the project root folder in your file explorer (the folder containing `Assets`), not inside Unity's Project window.

Presets from a teammate don't show up.
Click on the Mass Renamer window to refocus it, or reopen it. Make sure the JSON file was pulled into your `ProjectSettings` folder.

---

## Notes for Developers

- The script is wrapped in `#if UNITY_EDITOR`, so it never ends up in builds.
- No runtime code, no scene components, no assets are added to your project.
- Preset data is plain JSON written with `JsonUtility`.

---

## Version History

1.0.0 Initial release Sequential Rename, Search & Replace, Type Prefix, live preview, presets, conflict detection.

---

## Support

Email `aiwithmann@gmail.com`