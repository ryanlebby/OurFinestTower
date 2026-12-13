using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Flies the camera around a mosaic: a field of tiles that is a picture rather than a map.
///
/// It does its own panning rather than borrowing <see cref="RTSCamera"/>, which pans along the
/// world's axes and never turns. A mosaic is worth walking round - the tiles have thickness, and
/// at a low angle the picture becomes a relief - so this one orbits, and pans along the direction
/// it happens to be facing, which is the only kind of panning that still makes sense once the
/// camera has turned.
///
/// Put on the camera of a Mosaic_* scene by MosaicMaker. Nothing else uses it.
/// </summary>
public class MosaicViewer : MonoBehaviour
{
    [Tooltip("The point on the ground the camera looks at and turns around.")]
    public Vector3 Centre;

    public float Distance = 60f;
    public float Pitch = 55f;
    public float Yaw = 0f;

    [Tooltip("How far the field reaches, so panning cannot wander off and lose it.")]
    public float Reach = 60f;

    public float PanSpeed = 28f;
    public float TurnSpeed = 70f;
    public float ZoomSpeed = 40f;

    float nearest = 6f;
    float furthest = 220f;
    bool showHelp = true;

    void Start()
    {
        furthest = Mathf.Max(furthest, Reach * 2.6f);
        Apply();
    }

    void Update()
    {
        float step = Time.unscaledDeltaTime;

        // Along the way the camera is looking, flattened onto the ground: pushing forward should
        // walk into the picture whichever way the camera has been turned.
        var forward = Quaternion.Euler(0f, Yaw, 0f) * Vector3.forward;
        var right = Quaternion.Euler(0f, Yaw, 0f) * Vector3.right;

        // Panning scales with height, or crossing a mosaic from a long way out takes all day.
        float pan = PanSpeed * step * Mathf.Max(0.35f, Distance / 60f);
        var move = Vector3.zero;
        if (Input.GetKey(KeyCode.W) || Input.GetKey(KeyCode.UpArrow)) move += forward;
        if (Input.GetKey(KeyCode.S) || Input.GetKey(KeyCode.DownArrow)) move -= forward;
        if (Input.GetKey(KeyCode.D) || Input.GetKey(KeyCode.RightArrow)) move += right;
        if (Input.GetKey(KeyCode.A) || Input.GetKey(KeyCode.LeftArrow)) move -= right;

        Centre += move.normalized * pan;

        // Held inside the picture and a margin, so it can be lost sight of but not lost.
        Centre = new Vector3(
            Mathf.Clamp(Centre.x, -Reach * 0.6f, Reach * 1.6f),
            0f,
            Mathf.Clamp(Centre.z, -Reach * 0.6f, Reach * 1.6f));

        if (Input.GetKey(KeyCode.Q)) Yaw -= TurnSpeed * step;
        if (Input.GetKey(KeyCode.E)) Yaw += TurnSpeed * step;
        if (Input.GetKey(KeyCode.R)) Pitch = Mathf.Min(89f, Pitch + TurnSpeed * step);
        if (Input.GetKey(KeyCode.F)) Pitch = Mathf.Max(8f, Pitch - TurnSpeed * step);

        // The wheel, and the keys next to it for anyone on a trackpad.
        float wheel = Input.GetAxis("Mouse ScrollWheel") * 12f;
        if (Input.GetKey(KeyCode.Equals) || Input.GetKey(KeyCode.KeypadPlus)) wheel += step * 4f;
        if (Input.GetKey(KeyCode.Minus) || Input.GetKey(KeyCode.KeypadMinus)) wheel -= step * 4f;
        if (Mathf.Abs(wheel) > 0.0001f)
            Distance = Mathf.Clamp(Distance - wheel * ZoomSpeed * Mathf.Max(0.3f, Distance / 60f),
                                   nearest, furthest);

        // Dragging with the right button turns it, for anyone who would rather not hold a key.
        if (Input.GetMouseButton(1))
        {
            Yaw += Input.GetAxis("Mouse X") * 4f;
            Pitch = Mathf.Clamp(Pitch - Input.GetAxis("Mouse Y") * 3f, 8f, 89f);
        }

        if (Input.GetKeyDown(KeyCode.H))
            showHelp = !showHelp;

        if (Input.GetKeyDown(KeyCode.Escape))
            SceneManager.LoadScene(GameManager.MainMenuScene);

        Apply();
    }

    void Apply()
    {
        var rotation = Quaternion.Euler(Pitch, Yaw, 0f);
        transform.rotation = rotation;
        transform.position = Centre - rotation * Vector3.forward * Distance;
    }

    void OnGUI()
    {
        if (!showHelp)
            return;

        // Drawn the old way on purpose: a mosaic scene holds nothing but tiles, and a line of help
        // is not worth a canvas, an event system and a font asset in a scene that has none.
        var style = new GUIStyle(GUI.skin.box) { alignment = TextAnchor.MiddleLeft, fontSize = 13 };
        GUI.Box(new Rect(12, 12, 430, 26),
                "  WASD pan   Q/E turn   R/F tilt   wheel zoom   H hide   Esc menu", style);
    }
}
