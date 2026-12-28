using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Makes an object respond to clicks from <see cref="CursorClickController"/>.
/// The GameObject must be tagged "Clickable" and have a Collider on it.
/// </summary>
public class ClickableObject : MonoBehaviour
{
    [Tooltip("Actions to run when this object is clicked.")]
    [SerializeField] private UnityEvent onClicked = new UnityEvent();

    /// <summary>Lets other scripts subscribe with OnClicked.AddListener(...).</summary>
    public UnityEvent OnClicked => onClicked;

    /// <summary>Triggers the click event. Can also be called directly from code.</summary>
    public void Click()
    {
        onClicked.Invoke();
    }
}
