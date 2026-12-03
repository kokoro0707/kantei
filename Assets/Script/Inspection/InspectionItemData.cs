using System;
using UnityEngine;

/// <summary>第3段階用の商品画像・調査箇所データ。UIの見た目には依存しない。</summary>
[CreateAssetMenu(fileName = "InspectionItem", menuName = "鑑定屋/商品鑑定画像")]
public sealed class InspectionItemData : ScriptableObject
{
    [Serializable]
    public sealed class Spot
    {
        [Tooltip("同じ証拠は全視点で同じIDにする")]
        public string evidenceId;
        public string title;
        [TextArea] public string note;

        [Tooltip("画像左下を(0,0)、右上を(1,1)とする領域。X,Y,Width,Height")]
        public Rect region = new Rect(0.4f, 0.4f, 0.2f, 0.2f);
    }

    [Serializable]
    public sealed class View
    {
        public string label;
        public Sprite sprite;
        public Spot[] spots = Array.Empty<Spot>();
    }

    public View[] views = Array.Empty<View>();
}
