using UnityEngine;

/// <summary>
/// A thin circle drawn on the ground to show how far a tower reaches. Built in code and
/// reused: <see cref="RadialMenu"/> shows it for the base you clicked.
/// </summary>
[RequireComponent(typeof(LineRenderer))]
public class RangeRing : MonoBehaviour
{
    const int Segments = 48;
    const float Height = 0.4f;   // above the ground, so it is not hidden by the tiles

    private LineRenderer line;
    private float radius = -1f;

    public static RangeRing Create()
    {
        var go = new GameObject("RangeRing", typeof(LineRenderer));
        var ring = go.AddComponent<RangeRing>();
        ring.Hide();
        return ring;
    }

    void Awake()
    {
        line = GetComponent<LineRenderer>();
        line.useWorldSpace = false;
        line.loop = true;
        line.positionCount = Segments;
        line.widthMultiplier = 0.2f;
        line.receiveShadows = false;
        line.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        line.startColor = line.endColor = new Color(1f, 0.88f, 0.45f, 0.75f);

        // Shader.Find is quiet when it finds nothing; a LineRenderer already has a default
        // material, so a miss costs the tint, not the ring.
        var shader = Shader.Find("Sprites/Default");
        if (shader != null)
            line.material = new Material(shader);
    }

    /// <summary>Draws the ring around a point on the map.</summary>
    public void Show(Vector3 center, float worldRadius)
    {
        if (worldRadius <= 0f)
        {
            Hide();
            return;
        }

        gameObject.SetActive(true);
        transform.position = new Vector3(center.x, center.y + Height, center.z);

        if (!Mathf.Approximately(radius, worldRadius))
        {
            radius = worldRadius;
            for (int i = 0; i < Segments; i++)
            {
                float angle = i * 2f * Mathf.PI / Segments;
                line.SetPosition(i, new Vector3(Mathf.Cos(angle), 0f, Mathf.Sin(angle)) * worldRadius);
            }
        }
    }

    public void Hide()
    {
        gameObject.SetActive(false);
    }

    public bool IsShowing { get { return gameObject.activeSelf; } }
    public float Radius { get { return radius; } }
}
