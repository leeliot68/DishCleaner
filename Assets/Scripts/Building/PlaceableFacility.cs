
using Unity.VisualScripting;
using UnityEngine;

public class PlaceableFacility : MonoBehaviour
{
    [SerializeField] private Vector2Int footprint = Vector2Int.one;
    
    [Header("Economy")]
    [SerializeField] private int buildCost = 50;

    public int BuildCost => buildCost;

    public Vector2Int Footprint => footprint;

    // The bottom-left grid cell occupied by this facility.
    public Vector3Int GridPosition { get; private set; }

    public void SetGridPosition(Vector3Int cell)
    {
        GridPosition = cell;
    }

    private void OnValidate()
    {
        footprint.x = Mathf.Max(1, footprint.x);
        footprint.y = Mathf.Max(1, footprint.y);
    }

    public bool CanRelocate
    {
        get
        {
            Sink sink = GetComponent<Sink>();

            if (sink != null)
                return sink.getState() == SinkState.Empty;

            Conveyor conveyor = GetComponent<Conveyor>();

            if (conveyor != null &&
                conveyor.Line != null &&
                conveyor.Line.Items.Count > 0)
                return false;

            return true;
        }
    }
}
