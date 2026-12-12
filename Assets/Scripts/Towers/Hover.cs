using UnityEngine;

/// <summary>
/// Floats an object up and down about where it was placed. The Mystic's orb and shards hang in the
/// air, and a thing that hangs in the air and is perfectly still reads as a thing that is stuck.
/// </summary>
public class Hover : MonoBehaviour
{
    [Tooltip("How far it rises and falls, in world units.")]
    public float height = 0.07f;

    [Tooltip("Rises and falls per second.")]
    public float rate = 0.5f;

    Vector3 resting;
    float offset;

    void Start()
    {
        resting = transform.localPosition;
        // Spread the shards out around the cycle, or four of them bob as one.
        offset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        // Only the height is ours: Rotate_Y_FocalPoint moves these in X and Z on the same frame,
        // so writing the whole position back would cancel the orbit.
        var at = transform.localPosition;
        at.y = resting.y + Mathf.Sin(Time.time * rate * Mathf.PI * 2f + offset) * height;
        transform.localPosition = at;
    }
}
