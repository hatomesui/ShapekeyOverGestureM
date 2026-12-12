using System;
using System.Collections.Generic;
using UnityEngine;

namespace ShapekeyOverGestureM
{
    /// <summary>
    /// Play中だけ付与される一時コンポーネント。
    /// LateUpdate: Animator(GestureManagerのPlayableGraph)が書き込んだ後に上書き値を書き戻し、最終値を記録する。
    /// Update: アニメーション評価前に記録と現在値を比べ、フレーム間(Inspector操作)で変わったキーを上書きに登録する。
    /// </summary>
    [DefaultExecutionOrder(32000)]
    [DisallowMultipleComponent]
    [AddComponentMenu("")]
    [RequireComponent(typeof(SkinnedMeshRenderer))]
    public class ShapekeyOverride : MonoBehaviour
    {
        private const float Epsilon = 0.0001f;

        /// <summary>差分検知を行うかどうか。エディタ側(選択中か等)から設定される。</summary>
        public static Func<ShapekeyOverride, bool> ShouldTrackEdits;

        private readonly SortedDictionary<int, float> _locked = new SortedDictionary<int, float>();
        private SkinnedMeshRenderer _renderer;
        private float[] _snapshot;

        public IReadOnlyDictionary<int, float> Locked => _locked;

        public SkinnedMeshRenderer Renderer => _renderer ? _renderer : _renderer = GetComponent<SkinnedMeshRenderer>();

        public void Lock(int index, float value) => _locked[index] = value;

        public void Unlock(int index) => _locked.Remove(index);

        public void Clear() => _locked.Clear();

        private void OnEnable() => _snapshot = null;

        private void Update()
        {
            var smr = Renderer;
            if (_snapshot == null || !smr || !smr.sharedMesh) return;
            if (ShouldTrackEdits == null || !ShouldTrackEdits(this)) return;

            var count = Mathf.Min(smr.sharedMesh.blendShapeCount, _snapshot.Length);
            for (var i = 0; i < count; i++)
            {
                var weight = smr.GetBlendShapeWeight(i);
                if (Mathf.Abs(weight - _snapshot[i]) > Epsilon) _locked[i] = weight;
            }
        }

        private void LateUpdate()
        {
            var smr = Renderer;
            if (!smr || !smr.sharedMesh) return;
            var count = smr.sharedMesh.blendShapeCount;

            foreach (var pair in _locked)
            {
                if (pair.Key < count) smr.SetBlendShapeWeight(pair.Key, pair.Value);
            }

            if (_snapshot == null || _snapshot.Length != count) _snapshot = new float[count];
            for (var i = 0; i < count; i++) _snapshot[i] = smr.GetBlendShapeWeight(i);
        }
    }
}
