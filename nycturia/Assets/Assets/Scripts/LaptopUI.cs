using UnityEngine;
using UnityEngine.Events;

/// <summary>
/// Fullscreen laptop interface. Call <see cref="Open"/> from the laptop's ClickableObject event.
/// Keep this on an object that stays active; it shows and hides <see cref="screen"/> beneath it.
/// </summary>
public class LaptopUI : MonoBehaviour
{
    [Tooltip("Parent of everything shown while the laptop is open.")]
    [SerializeField] private GameObject screen;

    [Tooltip("Paused while the laptop is open, so Tab and clicks on 3D objects are ignored.")]
    [SerializeField] private CursorClickController cursorController;

    [Tooltip("Key that closes the laptop.")]
    [SerializeField] private KeyCode closeKey = KeyCode.Escape;

    [Header("Events")]
    [Tooltip("Runs when the laptop opens, e.g. to disable player movement.")]
    [SerializeField] private UnityEvent onOpened = new UnityEvent();

    [Tooltip("Runs when the laptop closes, e.g. to enable player movement again.")]
    [SerializeField] private UnityEvent onClosed = new UnityEvent();

    private GameObject currentApp;
    private bool cursorWasActive;

    /// <summary>True while the laptop fills the screen.</summary>
    public bool IsOpen { get; private set; }

    private void Awake()
    {
        // Start closed even if the screen was left visible while editing.
        screen.SetActive(false);
    }

    private void Update()
    {
        if (IsOpen && Input.GetKeyDown(closeKey))
        {
            Close();
        }
    }

    /// <summary>Shows the desktop and hands the cursor to the laptop.</summary>
    public void Open()
    {
        if (IsOpen)
        {
            return;
        }

        IsOpen = true;
        screen.SetActive(true);
        cursorWasActive = cursorController.IsCursorActive;
        cursorController.SetCursorActive(true);
        cursorController.enabled = false;
        onOpened.Invoke();
    }

    /// <summary>Hides the laptop, restores the cursor to how it was and returns control to the player.</summary>
    public void Close()
    {
        if (!IsOpen)
        {
            return;
        }

        IsOpen = false;
        CloseApp();
        screen.SetActive(false);
        cursorController.enabled = true;
        cursorController.SetCursorActive(cursorWasActive);
        onClosed.Invoke();
    }

    /// <summary>Shows an app's window, replacing any app already open.</summary>
    public void OpenApp(GameObject app)
    {
        CloseApp();
        currentApp = app;
        currentApp.SetActive(true);
    }

    /// <summary>Closes the open app, if any, and returns to the desktop.</summary>
    public void CloseApp()
    {
        if (currentApp != null)
        {
            currentApp.SetActive(false);
            currentApp = null;
        }
    }
}
