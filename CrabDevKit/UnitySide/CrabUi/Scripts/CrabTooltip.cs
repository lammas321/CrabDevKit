#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;

namespace CrabDevKit.Utilities
{
    public sealed class CrabTooltip : MonoBehaviour
    {
        [SerializeField] private Canvas _canvas;
        [SerializeField] private TextMeshProUGUI _text;
    }
}