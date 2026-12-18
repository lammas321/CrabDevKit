#pragma warning disable CS0169, CS0414
using UnityEngine;

namespace CrabDevKit.Utilities
{
    public sealed class CrabKeybind : MonoBehaviour
    {
        [SerializeField] private global::CrabGame.ControlSetting _listener;
        [SerializeField] private GameObject _unbindButton;

        public void Listen()
        {
        }

        public void Unbind()
        {
        }
    }
}