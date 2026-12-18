#pragma warning disable CS0169, CS0414
using TMPro;
using UnityEngine;

namespace CrabDevKit.Utilities
{
    public sealed class CrabWindowFrame : MonoBehaviour
    {
        [SerializeField] private global::CrabGame.TopNavigate _tabs;
        [SerializeField] private TextMeshProUGUI _titleText;

        public void Close()
        {
        }
    }
}