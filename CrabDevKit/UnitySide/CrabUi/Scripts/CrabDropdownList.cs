#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabDropdownList : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown _dropdown;
        [SerializeField] private ScrollRect _scrollRect;
    }
}