#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;

namespace CrabDevKit.Utilities
{
    public sealed class CrabDropdown : MonoBehaviour
    {
        [SerializeField] private TMP_Dropdown _dropdown;
        [SerializeField] private GameObject _applyButton;
        [SerializeField] private TextMeshProUGUI _applyText;

        public void ReadDropdown()
        {
        }

        public void Apply()
        {
        }
    }
}