using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteInEditMode]
public class SnapToHexGrid : MonoBehaviour {

    public HexGrid grid;

    [HideInInspector]
    public HexSlot hexSlot;

    private Vector3 previousPosition;
    private bool complained;

    private void Start()
    {
        previousPosition = this.transform.position;

        if (!HasGrid())
            return;

        grid.AddChild(this.transform);
    }

    // Update is called once per frame
    void Update ()
    {
        if (this.transform.position.x == previousPosition.x && this.transform.position.z == previousPosition.z)
            return;

        if (!HasGrid())
            return;

        var nearestHexSlot = grid.NearestHexSlot(this.transform.position);
        if (nearestHexSlot == null)
        {
            // Off the grid's edge: leave the object where it is rather than throwing every frame.
            Debug.LogWarning("No hex slot near " + transform.name + " at " + transform.position);
            previousPosition = this.transform.position;
            return;
        }

        this.transform.position = new Vector3(nearestHexSlot.Position.x, transform.position.y, nearestHexSlot.Position.z);
        nearestHexSlot.Contents.Add(this.gameObject);
        hexSlot = nearestHexSlot;

        previousPosition = this.transform.position;
    }

    /// <summary>True when there is a grid to snap to. Complains once rather than every frame.</summary>
    private bool HasGrid()
    {
        if (grid != null)
            return true;

        if (!complained)
        {
            complained = true;
            Debug.LogWarning("No HexGrid set: " + transform.name);
        }
        return false;
    }
}
