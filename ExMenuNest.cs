#if UNITY_EDITOR
// 配置場所: Assets/nur_ieren/ExMenuNest/ExMenuNest.cs
// Assets/Editor には依存せず、このファイル1つだけで動作します(asmdef不要)。
// 全体を #if UNITY_EDITOR で囲んでいるため、ビルドには影響しません。
// VRC SDKの型を直接参照しませんが、型名 VRCExpressionsMenu と
// シリアライズプロパティ名 controls / subMenu / name に依存します。
// これらが改名された場合は更新が必要です。
// 動作確認バージョン: Unity 6000.0.67f1
using System.Collections.Generic;
using System.Linq;
using UnityEditor;
using UnityEngine;

namespace nur_ieren.ExMenuNest
{
    public class ExMenuNestWindow : EditorWindow
    {
        private class Entry
        {
            public string menuPath;     // 書き換え対象のMenuアセット
            public int controlIndex;    // controls配列内の位置
            public string controlName;
            public string oldPath;
            public string newPath;
            public bool selected = true;
        }

        private const string LangPrefKey = "nur_ieren.ExMenuNest.Language";

        private DefaultAsset sourceFolder;
        private DefaultAsset destFolder;
        private readonly List<Entry> entries = new List<Entry>();
        private readonly List<string> unresolved = new List<string>();
        private Vector2 scroll;
        private bool scanned;
        private int destMenuCount;
        private bool isJapanese;

        [MenuItem("nur_ieren/ExMenuNest", false, 1040)]
        private static void Open()
        {
            var w = GetWindow<ExMenuNestWindow>("ExMenuNest");
            w.minSize = new Vector2(480, 360);
            w.Show();
        }

        private void OnEnable()
        {
            isJapanese = EditorPrefs.GetBool(LangPrefKey, Application.systemLanguage == SystemLanguage.Japanese);
        }

        private string L(string ja, string en)
        {
            return isJapanese ? ja : en;
        }

        private void DrawLanguageToggle()
        {
            EditorGUILayout.BeginHorizontal();
            GUILayout.FlexibleSpace();
            bool en = GUILayout.Toggle(!isJapanese, "EN", EditorStyles.miniButtonLeft, GUILayout.Width(36));
            bool jp = GUILayout.Toggle(isJapanese, "JP", EditorStyles.miniButtonRight, GUILayout.Width(36));
            EditorGUILayout.EndHorizontal();

            bool newJapanese = isJapanese;
            if (en && isJapanese) newJapanese = false;
            else if (jp && !isJapanese) newJapanese = true;

            if (newJapanese != isJapanese)
            {
                isJapanese = newJapanese;
                EditorPrefs.SetBool(LangPrefKey, isJapanese);
                GUI.FocusControl(null);
            }
        }

        private void OnGUI()
        {
            DrawLanguageToggle();

            EditorGUI.BeginChangeCheck();
            sourceFolder = (DefaultAsset)EditorGUILayout.ObjectField(
                L("コピー元フォルダ (任意)", "Source Folder (optional)"), sourceFolder, typeof(DefaultAsset), false);
            destFolder = (DefaultAsset)EditorGUILayout.ObjectField(
                L("コピー先フォルダ", "Destination Folder"), destFolder, typeof(DefaultAsset), false);
            if (EditorGUI.EndChangeCheck())
            {
                scanned = false;
                entries.Clear();
                unresolved.Clear();
            }

            string srcPath = GetFolderPath(sourceFolder);
            string dstPath = GetFolderPath(destFolder);

            if (sourceFolder != null && srcPath == null)
                EditorGUILayout.HelpBox(L("コピー元にはフォルダを指定してください。", "Please specify a folder as the source."), MessageType.Warning);
            if (destFolder != null && dstPath == null)
                EditorGUILayout.HelpBox(L("コピー先にはフォルダを指定してください。", "Please specify a folder as the destination."), MessageType.Warning);
            if (srcPath != null && dstPath != null && srcPath == dstPath)
                EditorGUILayout.HelpBox(L("コピー元とコピー先が同じです。", "The source and destination are the same."), MessageType.Warning);

            bool canScan = dstPath != null && (sourceFolder == null || srcPath != null) && srcPath != dstPath;

            using (new EditorGUI.DisabledScope(!canScan))
            {
                if (GUILayout.Button(L("スキャン", "Scan"), GUILayout.Height(26)))
                    Scan(srcPath, dstPath);
            }

            if (!scanned) return;

            EditorGUILayout.Space();
            EditorGUILayout.LabelField(isJapanese
                ? $"コピー先のMenu数: {destMenuCount} / 付け替え対象: {entries.Count} / 未解決: {unresolved.Count}"
                : $"Menus in destination: {destMenuCount} / To relink: {entries.Count} / Unresolved: {unresolved.Count}");

            scroll = EditorGUILayout.BeginScrollView(scroll);
            foreach (var e in entries)
            {
                EditorGUILayout.BeginVertical("box");
                e.selected = EditorGUILayout.ToggleLeft(
                    $"{System.IO.Path.GetFileName(e.menuPath)}  >  [{e.controlIndex}] {e.controlName}", e.selected);
                EditorGUI.indentLevel++;
                EditorGUILayout.LabelField(L("現在", "Current"), e.oldPath, EditorStyles.miniLabel);
                EditorGUILayout.LabelField(L("変更後", "New"), e.newPath, EditorStyles.miniLabel);
                EditorGUI.indentLevel--;
                EditorGUILayout.EndVertical();
            }

            if (unresolved.Count > 0)
            {
                EditorGUILayout.Space();
                EditorGUILayout.LabelField(
                    L("未解決 (コピー先に対応するMenuが見つからない)", "Unresolved (no matching Menu in destination)"),
                    EditorStyles.boldLabel);
                foreach (var u in unresolved)
                    EditorGUILayout.LabelField(u, EditorStyles.miniLabel);
            }
            EditorGUILayout.EndScrollView();

            using (new EditorGUI.DisabledScope(!entries.Any(x => x.selected)))
            {
                if (GUILayout.Button(L("付け替え実行", "Apply"), GUILayout.Height(30)))
                    Apply();
            }
        }

        private static string GetFolderPath(Object obj)
        {
            if (obj == null) return null;
            string p = AssetDatabase.GetAssetPath(obj);
            return AssetDatabase.IsValidFolder(p) ? p : null;
        }

        private static bool IsUnder(string path, string folder)
        {
            return path.StartsWith(folder + "/", System.StringComparison.Ordinal);
        }

        private void Scan(string srcPath, string dstPath)
        {
            entries.Clear();
            unresolved.Clear();

            var destMenus = AssetDatabase.FindAssets("t:VRCExpressionsMenu", new[] { dstPath })
                .Select(AssetDatabase.GUIDToAssetPath)
                .Distinct()
                .ToList();
            destMenuCount = destMenus.Count;

            var byRelative = new Dictionary<string, string>();
            var byName = new Dictionary<string, List<string>>();
            foreach (var p in destMenus)
            {
                byRelative[p.Substring(dstPath.Length + 1)] = p;
                string n = System.IO.Path.GetFileName(p);
                if (!byName.TryGetValue(n, out var list))
                    byName[n] = list = new List<string>();
                list.Add(p);
            }

            foreach (var menuPath in destMenus)
            {
                var menu = AssetDatabase.LoadMainAssetAtPath(menuPath);
                if (menu == null) continue;

                var so = new SerializedObject(menu);
                var controls = so.FindProperty("controls");
                if (controls == null || !controls.isArray) continue;

                for (int i = 0; i < controls.arraySize; i++)
                {
                    var ctrl = controls.GetArrayElementAtIndex(i);
                    var sub = ctrl.FindPropertyRelative("subMenu");
                    if (sub == null || sub.objectReferenceValue == null) continue;

                    string oldPath = AssetDatabase.GetAssetPath(sub.objectReferenceValue);
                    if (string.IsNullOrEmpty(oldPath) || IsUnder(oldPath, dstPath)) continue;

                    string newPath = null;
                    if (srcPath != null)
                    {
                        if (!IsUnder(oldPath, srcPath)) continue;
                        string rel = oldPath.Substring(srcPath.Length + 1);
                        if (!byRelative.TryGetValue(rel, out newPath))
                            newPath = FindUniqueByName(byName, oldPath);
                    }
                    else
                    {
                        newPath = FindUniqueByName(byName, oldPath);
                    }

                    string ctrlName = ctrl.FindPropertyRelative("name")?.stringValue ?? "";
                    if (newPath == null)
                    {
                        if (srcPath != null)
                            unresolved.Add($"{System.IO.Path.GetFileName(menuPath)} > [{i}] {ctrlName}  →  {oldPath}");
                        continue;
                    }

                    entries.Add(new Entry
                    {
                        menuPath = menuPath,
                        controlIndex = i,
                        controlName = ctrlName,
                        oldPath = oldPath,
                        newPath = newPath
                    });
                }
            }

            scanned = true;
        }

        private static string FindUniqueByName(Dictionary<string, List<string>> byName, string oldPath)
        {
            string n = System.IO.Path.GetFileName(oldPath);
            return byName.TryGetValue(n, out var list) && list.Count == 1 ? list[0] : null;
        }

        private void Apply()
        {
            int done = 0;

            // 複数Menuの変更を1回のUndoでまとめて戻せるようにグループ化する
            Undo.IncrementCurrentGroup();
            Undo.SetCurrentGroupName("ExMenuNest");
            int undoGroup = Undo.GetCurrentGroup();

            int skippedStale = 0;
            int skippedMissing = 0;

            try
            {
                AssetDatabase.StartAssetEditing();
                foreach (var group in entries.Where(e => e.selected).GroupBy(e => e.menuPath))
                {
                    var menu = AssetDatabase.LoadMainAssetAtPath(group.Key);
                    if (menu == null)
                    {
                        skippedMissing += group.Count();
                        continue;
                    }

                    Undo.RecordObject(menu, "ExMenuNest");
                    var so = new SerializedObject(menu);
                    var controls = so.FindProperty("controls");
                    if (controls == null || !controls.isArray)
                    {
                        skippedMissing += group.Count();
                        continue;
                    }

                    foreach (var e in group)
                    {
                        if (e.controlIndex >= controls.arraySize)
                        {
                            skippedMissing++;
                            continue;
                        }
                        var sub = controls.GetArrayElementAtIndex(e.controlIndex).FindPropertyRelative("subMenu");
                        var target = AssetDatabase.LoadMainAssetAtPath(e.newPath);
                        if (sub == null || target == null)
                        {
                            skippedMissing++;
                            continue;
                        }

                        // スキャン後に編集されていたら、意図しない上書きを避けるためスキップする
                        string currentPath = sub.objectReferenceValue != null
                            ? AssetDatabase.GetAssetPath(sub.objectReferenceValue)
                            : null;
                        if (currentPath != e.oldPath)
                        {
                            skippedStale++;
                            continue;
                        }

                        sub.objectReferenceValue = target;
                        done++;
                    }

                    so.ApplyModifiedProperties();
                    EditorUtility.SetDirty(menu);
                }
            }
            finally
            {
                AssetDatabase.StopAssetEditing();
            }

            Undo.CollapseUndoOperations(undoGroup);

            AssetDatabase.SaveAssets();
            string staleSkipLog = skippedStale > 0
                ? (isJapanese
                    ? $"（スキャン後に変更されていたため {skippedStale} 件をスキップ）"
                    : $" (skipped {skippedStale} changed since scan)")
                : "";
            string missingSkipLog = skippedMissing > 0
                ? (isJapanese
                    ? $"（Menuアセットまたは対象コントロールが見つからない、またはコントロール数が減っていたため {skippedMissing} 件をスキップ）"
                    : $" (skipped {skippedMissing} whose Menu asset or target control could not be found, or whose control count had decreased)")
                : "";
            Debug.Log(isJapanese
                ? $"[nur_ieren] ExMenuNest: {done} 件を付け替えました。" + staleSkipLog + missingSkipLog
                : $"[nur_ieren] ExMenuNest: Relinked {done} reference(s)." + staleSkipLog + missingSkipLog);

            Scan(GetFolderPath(sourceFolder), GetFolderPath(destFolder));
        }
    }
}
#endif
