using UnityEngine;

/// <summary>
/// Makes a generated flame burn: it breathes, leans and spins, and it only does so while the tower
/// it belongs to has something in reach.
///
/// The 2018 fire tower uses particle systems for this. These flames are a handful of flat-shaded
/// cones instead, like everything else the generators build, so they have to be moved by hand -
/// which is also what lets them answer <see cref="FireTower.IsBurning"/> rather than just looping.
/// </summary>
public class FlameFlicker : MonoBehaviour
{
    [Tooltip("How far the flame stretches and shrinks, as a share of its size.")]
    public float breath = 0.22f;

    [Tooltip("Breaths per second.")]
    public float rate = 3.4f;

    [Tooltip("Degrees per second the flame turns on its own axis.")]
    public float spin = 55f;

    [Tooltip("How far the tip leans off vertical, in degrees.")]
    public float sway = 7f;

    FireTower tower;
    Vector3 resting;
    float offset;

    void Start()
    {
        tower = GetComponentInParent<FireTower>();
        resting = transform.localScale;

        // Each flame on its own clock, or a brazier's cones pulse as one lump.
        offset = Random.Range(0f, Mathf.PI * 2f);
    }

    void Update()
    {
        // No tower above it (a render, a sheet, a test scene): just burn.
        bool lit = tower == null || tower.IsBurning;
        if (!lit)
        {
            if (transform.localScale != Vector3.zero)
                transform.localScale = Vector3.zero;
            return;
        }

        float clock = Time.time * rate + offset;
        float pulse = 1f + Mathf.Sin(clock) * breath;
        // Taller and thinner, then shorter and fatter: a flame does not breathe like a balloon.
        transform.localScale = new Vector3(resting.x / pulse, resting.y * pulse, resting.z / pulse);

        transform.localRotation = Quaternion.Euler(
            Mathf.Sin(clock * 0.7f) * sway,
            Time.time * spin + offset * Mathf.Rad2Deg,
            Mathf.Cos(clock * 0.9f) * sway);
    }
}
