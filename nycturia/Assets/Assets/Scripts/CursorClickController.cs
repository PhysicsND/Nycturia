using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Toggles the cursor between free and locked, and, while it is free,
/// turns left-clicks into raycasts that trigger <see cref="ClickableObject"/>s.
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

        if (IsCursorActive && Input.GetMouseButtonDown(LeftMouseButton) && !IsPointerOverUI())
        {
            TryClick();
        }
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
    }

    /// <summary>True if the cursor is over a UI element that has Raycast Target enabled.</summary>
    private static bool IsPointerOverUI()
    {
        // EventSystem.current is a cached reference; it is null in scenes without UI.
        EventSystem eventSystem = EventSystem.current;
        return eventSystem != null && eventSystem.IsPointerOverGameObject();
    }

    /// <summary>Casts a ray through the cursor and clicks the first object hit, if clickable.</summary>
    private void TryClick()
    {
        Ray ray = playerCamera.ScreenPointToRay(Input.mousePosition);

        // Only the nearest hit counts, so walls block clicks on objects behind them.
        if (!Physics.Raycast(ray, out RaycastHit hit, maxClickDistance)
            || !hit.collider.CompareTag(ClickableTag))
        {
            return;
        }

        // Runs only on a click that hit a tagged object, never every frame.
        if (hit.collider.TryGetComponent(out ClickableObject clickable))
        {
            clickable.Click();
        }
        else
        {
            Debug.LogWarning($"'{hit.collider.name}' is tagged {ClickableTag} but has no ClickableObject.", hit.collider);
        }
    }
}
