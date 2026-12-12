using UnityEditor;
using UnityEngine;
using GM = BlackStartX.GestureManager.GestureManager;

namespace ShapekeyOverGestureM
{
    /// <summary>
    /// Play中、GestureManager配下アバターのSkinnedMeshRendererでInspectorから変更されたシェイプキーを検知し、
    /// ShapekeyOverrideに登録して毎フレーム上書きさせる。GameObjectのInspectorヘッダに上書き状態を表示する。
    /// </summary>
    [InitializeOnLoad]
    internal static class ShapekeyOverrideEditor
    {
        private const string EnabledKey = "ShapekeyOverGestureM.Enabled";
        private const string FoldoutKey = "ShapekeyOverGestureM.Foldout";

        private static bool Enabled
        {
            get => SessionState.GetBool(EnabledKey, true);
            set => SessionState.SetBool(EnabledKey, value);
        }

        static ShapekeyOverrideEditor()
        {
            Editor.finishedDefaultHeaderGUI += OnHeaderGUI;
            // Inspectorで操作できるのは選択中のオブジェクトだけなので、選択中のメッシュに限って差分検知する。
            // (GestureManagerのリップシンク等が書いた値を誤って上書きしないため)
            ShapekeyOverride.ShouldTrackEdits = shapekeyOverride => Enabled && Selection.Contains(shapekeyOverride.gameObject);
        }

        // ---------- 検知対象 ----------

        private static bool IsControlledByGestureManager(Component component)
        {
            if (GM.ControlledAvatars.Count == 0) return false;
            for (var t = component.transform; t; t = t.parent)
            {
                if (GM.ControlledAvatars.ContainsKey(t.gameObject)) return true;
            }

            return false;
        }

        private static ShapekeyOverride GetOrAddOverride(SkinnedMeshRenderer smr)
        {
            if (smr.TryGetComponent<ShapekeyOverride>(out var shapekeyOverride)) return shapekeyOverride;
            shapekeyOverride = smr.gameObject.AddComponent<ShapekeyOverride>();
            shapekeyOverride.hideFlags = HideFlags.HideInInspector | HideFlags.NotEditable;
            return shapekeyOverride;
        }

        // ---------- ヘッダUI ----------

        private static void OnHeaderGUI(Editor editor)
        {
            if (!EditorApplication.isPlaying || editor.targets.Length != 1) return;

            SkinnedMeshRenderer smr = null;
            switch (editor.target)
            {
                case GameObject go: go.TryGetComponent(out smr); break;
                case SkinnedMeshRenderer r: smr = r; break;
            }

            if (!smr || !smr.sharedMesh || !IsControlledByGestureManager(smr)) return;

            // Inspectorに表示された時点で付けておき、以降の変更を差分で検知できるようにする
            var shapekeyOverride = GetOrAddOverride(smr);
            var mesh = smr.sharedMesh;
            var lockedCount = shapekeyOverride.Locked.Count;

            using (new EditorGUILayout.VerticalScope(EditorStyles.helpBox))
            {
                using (new EditorGUILayout.HorizontalScope())
                {
                    var foldout = SessionState.GetBool(FoldoutKey, true);
                    var newFoldout = EditorGUILayout.Foldout(foldout, $"Shapekey over GestureM（上書き中: {lockedCount}）", true);
                    if (newFoldout != foldout) SessionState.SetBool(FoldoutKey, newFoldout);

                    var enabled = Enabled;
                    var newEnabled = GUILayout.Toggle(enabled, "編集を自動で上書き", GUILayout.ExpandWidth(false));
                    if (newEnabled != enabled) Enabled = newEnabled;

                    if (!newFoldout) return;
                }

                using (new EditorGUILayout.HorizontalScope())
                {
                    if (GUILayout.Button("全キーを現在値で上書き"))
                    {
                        for (var i = 0; i < mesh.blendShapeCount; i++) shapekeyOverride.Lock(i, smr.GetBlendShapeWeight(i));
                    }

                    using (new EditorGUI.DisabledScope(lockedCount == 0))
                    {
                        if (GUILayout.Button("すべて戻す")) shapekeyOverride.Clear();
                    }
                }

                if (shapekeyOverride.Locked.Count == 0)
                {
                    EditorGUILayout.LabelField("下のSkinned Mesh RendererでBlendShapesを変更すると上書きされます。", EditorStyles.miniLabel);
                    return;
                }

                int? unlock = null;
                foreach (var pair in shapekeyOverride.Locked)
                {
                    using (new EditorGUILayout.HorizontalScope())
                    {
                        var name = pair.Key < mesh.blendShapeCount ? mesh.GetBlendShapeName(pair.Key) : $"#{pair.Key}";
                        EditorGUILayout.LabelField(name, GUILayout.MinWidth(80));
                        EditorGUILayout.LabelField(pair.Value.ToString("0.##"), GUILayout.Width(50));
                        if (GUILayout.Button("戻す", GUILayout.Width(40))) unlock = pair.Key;
                    }
                }

                if (unlock.HasValue) shapekeyOverride.Unlock(unlock.Value);
            }
        }
    }
}
