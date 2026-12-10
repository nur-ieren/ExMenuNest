# ExMenuNest

[日本語](README.ja.md)

A Unity editor tool that instantly re-points VRChat ExpressionMenu SubMenu references from a copied-from folder to the copied-to folder.

## Requirements

- Unity 6000.0.67f1
- VRChat SDK3 Avatars (`VRCExpressionsMenu`)

## Usage

1. Copy the files in this repository to `Assets/nur_ieren/ExMenuNest` in your Unity project.
2. Open **nur_ieren → ExMenuNest** from the top menu bar.
3. Specify the **destination folder** and optionally the **source folder**. Menus in subfolders are included.
4. Click **Scan** to list the references that will be changed.
5. Review the list and click **Apply**.

After applying, the tool rescans automatically. When the target count reaches 0, you are done.

## How it works

The tool checks every SubMenu reference of every ExpressionMenu in the destination folder. References that already point inside the destination folder are left untouched.

| Source folder | Targets | Matching |
| --- | --- | --- |
| Specified | References pointing into the source folder | Same relative path in the destination folder. If none, a file name that is unique in the destination folder |
| Empty | References pointing outside the destination folder | A file name that is unique in the destination folder |

When a source folder is specified, references with no matching menu in the destination are listed as **unresolved**. When no source folder is specified, references without a unique file name match are left as they are and are not listed.

## Notes

- Only SubMenu references are processed. ExpressionParameters and icon textures are not touched.
- Entries whose checkbox is cleared are excluded from the apply step.
- Before applying, the tool rechecks each control's current SubMenu reference. Entries whose current reference differs from the scan-time reference are skipped, and the skipped count is logged. Entries whose Menu asset was deleted or whose control count decreased after scanning are also skipped and logged.
- If you edit Menu assets after scanning, scan again before applying.
- Changes are grouped into a single Undo operation, so they can be reverted with Ctrl+Z.
- The UI language can be switched between EN and JP with the toggle at the top of the window, and the selection is saved in EditorPrefs.
- The tool does not directly reference VRC SDK types, but it depends on the type name `VRCExpressionsMenu` and the serialized property names `controls`, `subMenu`, and `name`. If the SDK renames these, the tool will need to be updated.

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
