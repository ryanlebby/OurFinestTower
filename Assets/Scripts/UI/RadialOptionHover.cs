using UnityEngine;
using UnityEngine.EventSystems;

/// <summary>
/// Tells the radial menu which build option the pointer is over, so it can show that
/// tower's range before you buy it. Added in code by <see cref="RadialMenu"/>.
/// </summary>
public class RadialOptionHover : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler
{
    public RadialMenu Menu { get; set; }
    public string TowerName { get; set; }

    public void OnPointerEnter(PointerEventData eventData)
    {
        if (Menu != null)
            Menu.HoverOption(TowerName);
    }

    public void OnPointerExit(PointerEventData eventData)
    {
        if (Menu != null)
            Menu.HoverOption(null);
    }
}
