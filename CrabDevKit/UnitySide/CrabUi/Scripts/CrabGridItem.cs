#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;
using UnityEngine.UI;

namespace CrabDevKit.Utilities
{
    public sealed class CrabGridItem : MonoBehaviour
    {
        [SerializeField] private TextMeshProUGUI _nameText;
        [SerializeField] private RawImage _picture;
        [SerializeField] private GameObject _selectedMark;
        [SerializeField] private GameObject _unselectedShade;

        public void Click()
        {
        }
    }
}