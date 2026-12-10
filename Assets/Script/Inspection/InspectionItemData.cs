using System;
using UnityEngine;

[CreateAssetMenu(
    fileName = "InspectionItem",
    menuName = "鑑定屋/商品鑑定画像")]
public sealed class InspectionItemData : ScriptableObject
{
    [Serializable]
    public sealed class Spot
    {
        [Tooltip("同じ証拠は全視点で同じIDにする")]
        public string evidenceId;

        public string title;

        [TextArea]
        public string note;

        [Tooltip("画像左下を(0,0)、右上を(1,1)とする領域")]
        public Rect region =
            new Rect(0.4f, 0.4f, 0.2f, 0.2f);
    }

    [Serializable]
    public sealed class View
    {
        public string label;

        public Sprite sprite;

        public Spot[] spots =
            Array.Empty<Spot>();


        [Header("分解設定")]

        [Tooltip("分解するまで表示できない画像")]
        public bool requiresDisassembly;

        [Tooltip("この画像から分解できるか")]
        public bool canDisassembleHere;

        [Tooltip("分解工具を使用できる範囲")]
        public Rect disassemblyRegion =
            new Rect(0.3f, 0.3f, 0.4f, 0.4f);
    }

    public View[] views =
        Array.Empty<View>();
}