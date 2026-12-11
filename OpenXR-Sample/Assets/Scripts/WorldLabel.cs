// Copyright (c) 2026 Takashi Yoshinaga. Licensed under the MIT License.

using TMPro;
using UnityEngine;

namespace AndroidXRStarterKit
{
    /// <summary>
    /// Shows a short text in the scene at this object's position (for example, how to use a sample).
    /// </summary>
    public class WorldLabel : MonoBehaviour
    {
        [SerializeField, TextArea(3, 8)] string _text;
        [SerializeField] float _fontSize = 0.6f;

        void Start()
        {
            var label = gameObject.AddComponent<TextMeshPro>();
            label.text = _text;
            label.fontSize = _fontSize;
            label.alignment = TextAlignmentOptions.Center;
            label.rectTransform.sizeDelta = new Vector2(4f, 2f);
        }
    }
}
