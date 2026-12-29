using System.Collections.Generic;
using Unity.Scripting.LifecycleManagement;
using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Makes an object respond to clicks from <see cref="CursorClickController"/>.
/// Needs a Collider tagged "Clickable", on this object or on a child to limit the clickable area.
/// </summary>
// Clicking any child mesh in the Scene view selects this object, so the model and collider move together.
[SelectionBase]
public class ClickableObject : MonoBehaviour
{
    // Lets the click controller find objects by collider without calling GetComponent while hovering.
    // OnDisable empties it, so Unity does not need to reset it between Play sessions.
    [NoAutoStaticsCleanup]
    private static readonly Dictionary<Collider, ClickableObject> byCollider = new Dictionary<Collider, ClickableObject>();

    private Collider[] colliders;

    [Tooltip("Prompt shown while the cursor is over this object.")]
    [SerializeField] private string hoverText = "[LMB] interact";

    [Tooltip("Actions to run when this object is clicked.")]
    [SerializeField] private UnityEvent onClicked = new UnityEvent();

    /// <summary>Prompt shown while the cursor is over this object.</summary>
    public string HoverText => hoverText;

    /// <summary>Lets other scripts subscribe with OnClicked.AddListener(...).</summary>
    public UnityEvent OnClicked => onClicked;

    private void Awake()
    {
        colliders = GetComponentsInChildren<Collider>(true);
    }

    private void OnEnable()
    {
        foreach (Collider ownCollider in colliders)
        {
            byCollider[ownCollider] = this;
        }
    }

    private void OnDisable()
    {
        foreach (Collider ownCollider in colliders)
        {
            byCollider.Remove(ownCollider);
        }
    }

    /// <summary>Finds the enabled ClickableObject that owns a collider.</summary>
    public static bool TryFind(Collider target, out ClickableObject clickable)
    {
        return byCollider.TryGetValue(target, out clickable);
    }

    /// <summary>Triggers the click event. Can also be called directly from code.</summary>
    public void Click()
    {
        onClicked.Invoke();
    }
}
