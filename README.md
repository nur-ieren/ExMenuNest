# ExMenuNest

[日本語](README.ja.md)

A Unity editor tool that instantly re-points VRChat ExpressionMenu SubMenu references from a copied-from folder to the copied-to folder.

When you duplicate a folder of nearly identical ExpressionMenus for a new avatar, the copied menus still reference the **original** SubMenus. Fixing each reference by hand is tedious. This tool fixes all of them in one go by specifying folders.

## Requirements

- Unity 6000.0.67f1
- VRChat SDK3 Avatars (`VRCExpressionsMenu`)

The tool does not reference VRC SDK types directly. It does, however, rely on the type name `VRCExpressionsMenu` and on the serialized property names `controls` and `subMenu`. If a future SDK version renames those, the tool will need an update.

## Installation

Place the script at:

```
Assets/nur_ieren/ExMenuNest/ExMenuNest.cs
```

It does not need an `Editor` folder or an asmdef. The whole file is wrapped in `#if UNITY_EDITOR`.

## Usage

1. Open **nur_ieren → ExMenuNest** from the top menu bar.
2. Optionally set the **source folder** (the original folder).
3. Set the **destination folder** (the copied folder). Menus in its subfolders are included.
4. Click **Scan** to list the references that will be changed.
5. Review the list (you can uncheck individual items), then click **Apply**.

After applying, the tool rescans automatically. When the target count reaches 0, you are done.

## How it works

The tool checks every SubMenu reference of every ExpressionMenu in the destination folder. References that already point inside the destination folder are left untouched.

| Source folder | Targets | Matching |
| --- | --- | --- |
| Specified | References pointing into the source folder | Same relative path in the destination folder. If none, a file name that is unique in the destination folder |
| Empty | References pointing outside the destination folder | A file name that is unique in the destination folder |

When a source folder is specified, references with no matching menu in the destination are listed as **unresolved**. When no source folder is specified, references without a unique file name match are left as they are and are not listed.

## Notes

- Changes can be undone with Undo (Ctrl+Z).
- Only SubMenu references are processed. ExpressionParameters and icon textures are not touched.
- The apply step writes to the control positions found at scan time. If you edit the menu assets after scanning, scan again before applying.
- Back up the destination folder before the first use.

## Author

- nur_ieren
- vor_ges

## License

This project is distributed under the [PolyForm Noncommercial License 1.0.0](https://polyformproject.org/licenses/noncommercial/1.0.0) (SPDX: `PolyForm-Noncommercial-1.0.0`).

- Noncommercial use, modification, and redistribution are permitted for personal use, hobbies, research, educational institutions, nonprofit organizations, and public institutions.
- Commercial use, including use for business purposes by companies, is not permitted.
- When redistributing this software, you must include a copy of the license terms (or the URL above) and the following `Required Notice` line.
- This is a source-available license, not an open-source license as defined by the Open Source Initiative (OSI).

`Required Notice: Copyright (C) 2026 vor_ges and nur_ieren`
