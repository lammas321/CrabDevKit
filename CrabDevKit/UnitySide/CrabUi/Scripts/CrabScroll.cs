#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabScroll : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _optionText;
        [SerializeField] private RawImage _previousArrow;
        [SerializeField] private RawImage _nextArrow;

        public void ScrollToPrevious()
        {
        }

        public void ScrollToNext()
        {
        }
    }
}