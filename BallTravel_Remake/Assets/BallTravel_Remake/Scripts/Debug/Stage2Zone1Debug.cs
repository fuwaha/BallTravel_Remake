using UnityEngine;
using UnityEngine.Events;
using UnityEngine.InputSystem;

public class Stage2Zone1Debug : MonoBehaviour
{
    [SerializeField] private UnityEvent _debugClear;

#if UNITY_EDITOR
    void Update()
    {
        if (Keyboard.current != null && Keyboard.current.f2Key.wasPressedThisFrame)
        {
            _debugClear?.Invoke();
            enabled = false;
        }
    }

#endif
}

