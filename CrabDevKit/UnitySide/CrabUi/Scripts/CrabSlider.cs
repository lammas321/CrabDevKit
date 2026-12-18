#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabSlider : MonoBehaviour
    {
        [SerializeField] private Slider _slider;
        [SerializeField] private TextMeshProUGUI _valueText;

        public void ReadSlider()
        {
        }
    }
}