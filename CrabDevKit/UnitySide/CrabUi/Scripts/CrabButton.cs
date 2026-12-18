#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabButton : MonoBehaviour
    {
        [SerializeField] private Button _button;
        [SerializeField] private TextMeshProUGUI _text;

        public void Press()
        {
        }
    }
}