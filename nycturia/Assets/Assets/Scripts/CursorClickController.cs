using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Toggles the cursor between free and locked, shows a prompt over <see cref="ClickableObject"/>s
/// and triggers them on left-click. The player points with the cursor while it is free,
/// and with a dot in the middle of the screen while it is locked.
/// Clicks on UI are left to Unity's EventSystem and never reach objects behind it.
/// Attach one instance to the player or another always-active object.
/// </summary>
public class CursorClickController : MonoBehaviour
{
    private const string ClickableTag = "Clickable";
    private const int LeftMouseButton = 0;

    [Header("Cursor")]
    [Tooltip("Key that switches the cursor between free/visible and locked/hidden.")]
    [SerializeField] private KeyCode toggleKey = KeyCode.Tab;

    [Tooltip("Whether the cursor is free and visible when the scene starts.")]
    [SerializeField] private bool cursorActiveOnStart = false;

    [Header("Clicking")]
    [Tooltip("Camera the click ray is cast from. Falls back to the MainCamera if left empty.")]
    [SerializeField] private Camera playerCamera;

    [Tooltip("How far away, in world units, an object can be clicked.")]
    [SerializeField, Min(0f)] private float maxClickDistance = 10f;

    [Tooltip("Optional text that shows the hovered object's prompt next to the pointer.")]
    [SerializeField] private Text hoverPrompt;

    [Tooltip("Optional dot in the middle of the screen, shown while the cursor is locked.")]
    [SerializeField] private GameObject centreDot;

    private ClickableObject hovered;

    /// <summary>
    /// True while the cursor is free and visible. Other scripts can read this,
    /// e.g. to stop mouse-look while the player is using the cursor.
    /// </summary>
    public bool IsCursorActive { get; private set; }

    private void Awake()
    {
        // Camera.main performs a lookup, so resolve it once here rather than per frame.
        if (playerCamera == null)
        {
            playerCamera = Camera.main;
        }

        if (playerCamera == null)
        {
            Debug.LogError("No playerCamera assigned and no camera tagged MainCamera was found.", this);
            enabled = false;
        }
    }

    private void Start()
    {
        SetCursorActive(cursorActiveOnStart);
    }

    private void Update()
    {
        if (Input.GetKeyDown(toggleKey))
        {
            SetCursorActive(!IsCursorActive);
        }

        // A locked cursor cannot touch UI, so only a free one can be blocked by it.
        Vector2 pointer = GetPointerPosition();
        bool canInteract = !IsCursorActive || !IsPointerOverUI();
        SetHovered(canInteract ? FindClickableAt(pointer) : null);

        if (hovered == null)
        {
            return;
        }

        // The prompt's canvas is Screen Space - Overlay, where positions are screen pixels.
        if (hoverPrompt != null)
        {
            hoverPrompt.rectTransform.position = pointer;
        }

        if (Input.GetMouseButtonDown(LeftMouseButton))
        {
            hovered.Click();
        }
    }

    private void OnDisable()
    {
        // Clears the prompt when another script, such as LaptopUI, takes over the cursor.
        SetHovered(null);
    }

    private void OnApplicationFocus(bool hasFocus)
    {
        // The OS releases the cursor when the window loses focus, so reapply our state.
        if (hasFocus && enabled)
        {
            SetCursorActive(IsCursorActive);
        }
    }

    /// <summary>Frees and shows the cursor, or locks and hides it.</summary>
    public void SetCursorActive(bool active)
    {
        IsCursorActive = active;
        Cursor.lockState = active ? CursorLockMode.None : CursorLockMode.Locked;
        Cursor.visible = active;

        if (centreDot != null)
        {
            centreDot.SetActive(!active);
        }
    }

    /// <summary>Where the player is pointing: the cursor, or the screen's centre while it is locked.</summary>
    private Vector2 GetPointerPosition()
    {
        return IsCursorActive ? (Vector2)Input.mousePosition : playerCamera.pixelRect.center;
    }

    /// <summary>True if the cursor is over a UI element that has Raycast Target enabled.</summary>
    private static bool IsPointerOverUI()
    {
        // EventSystem.current is a cached reference; it is null in scenes without UI.
        EventSystem eventSystem = EventSystem.current;
        return eventSystem != null && eventSystem.IsPointerOverGameObject();
    }

    /// <summary>Returns the clickable object at a screen position, or null if there is none.</summary>
    private ClickableObject FindClickableAt(Vector2 screenPosition)
    {
        Ray ray = playerCamera.ScreenPointToRay(screenPosition);

        // Only the nearest hit counts, so walls block objects behind them.
        if (Physics.Raycast(ray, out RaycastHit hit, maxClickDistance)
            && hit.collider.CompareTag(ClickableTag)
            && ClickableObject.TryFind(hit.collider, out ClickableObject clickable))
        {
            return clickable;
        }

        return null;
    }

    /// <summary>Remembers the hovered object and shows or hides its prompt.</summary>
    private void SetHovered(ClickableObject clickable)
    {
        if (clickable == hovered)
        {
            return;
        }

        hovered = clickable;

        if (hoverPrompt != null)
        {
            hoverPrompt.text = hovered != null ? hovered.HoverText : string.Empty;
        }
    }
}
