using System.Linq;
using UnityEditor;
using UnityEditor.Events;
using UnityEditor.SceneManagement;
using UnityEditorInternal;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Adds the "Clickable" tag and places click-test objects in the open scene,
/// in front of its main camera. Run it from Tools > Click System > Add Test Objects.
/// To remove them, delete the "Click Test" object; the Click Controller is separate.
/// </summary>
public static class ClickTestSceneBuilder
{
    private const string ClickableTag = "Clickable";
    private const string RootName = "Click Test";
    private const float EyeHeight = 1.6f;

    [MenuItem("Tools/Click System/Add Test Objects")]
    public static void AddTestObjects()
    {
        if (EditorApplication.isPlaying)
        {
            Debug.LogWarning("Exit Play mode before adding the click test objects.");
            return;
        }

        Camera camera = Camera.main;
        if (camera == null)
        {
            Debug.LogError("The open scene needs a camera tagged MainCamera.");
            return;
        }

        GameObject existing = GameObject.Find(RootName);
        if (existing != null)
        {
            Selection.activeGameObject = existing;
            Debug.Log("The click test objects are already in this scene.", existing);
            return;
        }

        if (!InternalEditorUtility.tags.Contains(ClickableTag))
        {
            InternalEditorUtility.AddTag(ClickableTag);
            AssetDatabase.SaveAssets();
        }

        // Reuse the scene's controller if there is one: two would toggle the cursor twice.
        if (Object.FindAnyObjectByType<CursorClickController>() == null)
        {
            var controller = new GameObject("Click Controller").AddComponent<CursorClickController>();
            SetReference(controller, "playerCamera", camera);
            Undo.RegisterCreatedObjectUndo(controller.gameObject, "Add Click Test Objects");
        }

        GameObject root = BuildTestObjects();

        // Line the objects up with the camera, so the camera itself never has to move.
        root.transform.SetPositionAndRotation(
            camera.transform.position + Vector3.down * EyeHeight,
            Quaternion.Euler(0f, camera.transform.eulerAngles.y, 0f));

        Undo.RegisterCreatedObjectUndo(root, "Add Click Test Objects");
        EditorSceneManager.MarkSceneDirty(root.scene);
        Selection.activeGameObject = root;
        Debug.Log("Click test objects added. Press Play, then Tab to free the cursor.", root);
    }

    private static GameObject BuildTestObjects()
    {
        Transform root = new GameObject(RootName).transform;

        // UI
        var canvas = new GameObject("Canvas", typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        canvas.transform.SetParent(root, false);
        canvas.GetComponent<Canvas>().renderMode = RenderMode.ScreenSpaceOverlay;
        var scaler = canvas.GetComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        if (Object.FindAnyObjectByType<EventSystem>() == null)
        {
            var eventSystem = new GameObject("EventSystem", typeof(EventSystem), typeof(StandaloneInputModule));
            eventSystem.transform.SetParent(root, false);
        }

        Text instructions = CreateText("Instructions", canvas.transform, new Vector2(0f, -40f),
            "Tab: free or lock the cursor.   Left-click: interact.");
        Text status = CreateText("Status", canvas.transform, new Vector2(0f, -100f), "Nothing clicked yet");
        PinToTop(instructions);
        PinToTop(status);

        // 3D objects
        CreateBlock(root, "Floor", PrimitiveType.Plane, new Vector3(0f, 0f, 10f), new Vector3(3f, 1f, 3f));
        CreateBlock(root, "Wall", PrimitiveType.Cube, new Vector3(2.5f, 0.8f, 5f), new Vector3(1.2f, 1.6f, 0.2f));

        Vector3 size = Vector3.one * 1.5f;
        CreateClickable(root, "Near Cube", PrimitiveType.Cube, new Vector3(-3f, 1.6f, 6f), size, status);
        CreateClickable(root, "Cube Behind Button", PrimitiveType.Cube, new Vector3(0f, 1.6f, 6f), size, status);
        CreateClickable(root, "Sphere Behind Wall", PrimitiveType.Sphere, new Vector3(3.5f, 1.6f, 7f), size, status);
        CreateClickable(root, "Too Far Cube", PrimitiveType.Cube, new Vector3(5f, 1.6f, 16f), size, status);

        CreateButton(canvas.transform, status);

        return root.gameObject;
    }

    private static GameObject CreateBlock(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale)
    {
        GameObject block = GameObject.CreatePrimitive(type);
        block.name = name;
        block.transform.SetParent(parent, false);
        block.transform.localPosition = position;
        block.transform.localScale = scale;
        return block;
    }

    private static void CreateClickable(Transform parent, string name, PrimitiveType type, Vector3 position, Vector3 scale, Text status)
    {
        GameObject target = CreateBlock(parent, name, type, position, scale);
        target.tag = ClickableTag;

        var feedback = target.AddComponent<ClickTestFeedback>();
        SetReference(feedback, "statusText", status);
        UnityEventTools.AddPersistentListener(target.AddComponent<ClickableObject>().OnClicked, feedback.Respond);
    }

    private static void CreateButton(Transform canvas, Text status)
    {
        var buttonObject = new GameObject("UI Button", typeof(Image), typeof(Button));
        buttonObject.transform.SetParent(canvas, false);
        buttonObject.GetComponent<RectTransform>().sizeDelta = new Vector2(180f, 70f);

        Text label = CreateText("Label", buttonObject.transform, Vector2.zero, "UI Button");
        label.color = Color.black;

        var feedback = buttonObject.AddComponent<ClickTestFeedback>();
        SetReference(feedback, "statusText", status);
        UnityEventTools.AddPersistentListener(buttonObject.GetComponent<Button>().onClick, feedback.Respond);
    }

    private static Text CreateText(string name, Transform parent, Vector2 position, string content)
    {
        var text = new GameObject(name, typeof(Text)).GetComponent<Text>();
        text.transform.SetParent(parent, false);
        text.rectTransform.anchoredPosition = position;
        text.rectTransform.sizeDelta = new Vector2(1400f, 70f);
        text.font = Resources.GetBuiltinResource<Font>("LegacyRuntime.ttf");
        text.fontSize = 36;
        text.alignment = TextAnchor.MiddleCenter;
        text.text = content;
        text.raycastTarget = false; // Decorative text must not block clicks.
        return text;
    }

    /// <summary>Measures position from the top edge, so text stays visible at any window shape.</summary>
    private static void PinToTop(Text text)
    {
        text.rectTransform.anchorMin = text.rectTransform.anchorMax = new Vector2(0.5f, 1f);
    }

    /// <summary>Assigns a private [SerializeField] reference, as the Inspector would.</summary>
    private static void SetReference(Object target, string field, Object value)
    {
        var serialized = new SerializedObject(target);
        serialized.FindProperty(field).objectReferenceValue = value;
        serialized.ApplyModifiedPropertiesWithoutUndo();
    }
}
