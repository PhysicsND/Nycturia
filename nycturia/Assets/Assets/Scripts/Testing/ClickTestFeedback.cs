using UnityEngine;
using UnityEngine.UI;

/// <summary>Test helper: shows visibly that a click arrived. Not needed in the real game.</summary>
public class ClickTestFeedback : MonoBehaviour
{
    [Tooltip("On-screen text that reports the latest click.")]
    [SerializeField] private Text statusText;

    /// <summary>How many clicks this object has received.</summary>
    public int ClickCount { get; private set; }

    /// <summary>Hook this up to a ClickableObject or a UI Button.</summary>
    public void Respond()
    {
        ClickCount++;

        // UI buttons have no Renderer, so only 3D objects change colour.
        if (TryGetComponent(out Renderer objectRenderer))
        {
            objectRenderer.material.color = Random.ColorHSV(0f, 1f, 0.7f, 1f, 0.8f, 1f);
        }

        string message = $"{name} clicked ({ClickCount})";
        Debug.Log(message, this);

        if (statusText != null)
        {
            statusText.text = message;
        }
    }
}
