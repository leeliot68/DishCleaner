
using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Tilemaps;

public class GridOccupancy : MonoBehaviour
{
    [SerializeField] private Grid grid;
    [SerializeField] private Tilemap groundTilemap;
    [SerializeField] private Tilemap collideTilemap;
    [SerializeField] private BoxCollider2D platePileCollider;

    private readonly HashSet<Vector3Int> pileCells = new();

    private Dictionary<Vector3Int, PlaceableFacility> occupiedCells =
        new Dictionary<Vector3Int, PlaceableFacility>();

    public bool IsInitialized { get; private set; }

    public HashSet<PlaceableFacility> GetRegisteredFacilities()
    {
        return new HashSet<PlaceableFacility>(occupiedCells.Values);
    }

    private void Start()
    {
        if (platePileCollider != null)
        {
            Bounds bounds = platePileCollider.bounds;
            // Exclude cells that only touch the top or right edge.
            Vector3Int min = grid.WorldToCell(bounds.min);
            Vector3Int max = grid.WorldToCell(bounds.max - new Vector3(0.0001f, 0.0001f, 0f));
            for (int x = min.x; x <= max.x; x++)
            {
                for (int y = min.y; y <= max.y; y++)
                    pileCells.Add(new Vector3Int(x, y, min.z));
            }
        }

        // Register facilities already present in the scene.
        PlaceableFacility[] facilities =
            FindObjectsByType<PlaceableFacility>(FindObjectsSortMode.None);

        foreach (PlaceableFacility facility in facilities)
        {
            Vector3Int cell = grid.WorldToCell(facility.transform.position);

            facility.SetGridPosition(cell);
            Register(facility, cell);
        }
        IsInitialized = true;
    }

    public bool CanPlace(
        PlaceableFacility facility,
        Vector3Int origin)
    {
        Vector2Int size = facility.Footprint;

        for (int x = 0; x < size.x; x++)
        {
            for (int y = 0; y < size.y; y++)
            {
                Vector3Int cell = origin + new Vector3Int(x, y, 0);

                // Must be on the factory floor.
                if (!IsBuildableCell(cell))
                    return false;

                // Cannot overlap other facilities.
                if (occupiedCells.TryGetValue(cell, out var occupant)
                    && occupant != facility)
                    return false;
            }
        }

        return true;
    }

    public bool IsPileAt(Vector3Int cell) => pileCells.Contains(cell);

    public bool IsBuildableCell(Vector3Int cell)
    {
        return groundTilemap.HasTile(cell) &&
            !collideTilemap.HasTile(cell) && !IsPileAt(cell);
    }

    public void Register(
        PlaceableFacility facility,
        Vector3Int origin)
    {
        for (int x = 0; x < facility.Footprint.x; x++)
        {
            for (int y = 0; y < facility.Footprint.y; y++)
            {
                Vector3Int cell = origin + new Vector3Int(x, y, 0);

                occupiedCells[cell] = facility;
            }
        }

        facility.SetGridPosition(origin);
    }

    public PlaceableFacility GetFacilityAt(Vector3Int cell)
{
    occupiedCells.TryGetValue(cell, out var facility);
    return facility;
}

    public void Unregister(PlaceableFacility facility)
    {
        List<Vector3Int> toRemove = new List<Vector3Int>();

        foreach (var pair in occupiedCells)
        {
            if (pair.Value == facility)
                toRemove.Add(pair.Key);
        }

        foreach (Vector3Int cell in toRemove)
            occupiedCells.Remove(cell);
    }
}
