#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabTextbox : MonoBehaviour
    {
        [SerializeField] private TMP_InputField _inputField;
        [SerializeField] private TextMeshProUGUI _placeholder;
        [SerializeField] private Scrollbar _scrollBar;

        public void ReadInputField()
        {
        }
    }
}