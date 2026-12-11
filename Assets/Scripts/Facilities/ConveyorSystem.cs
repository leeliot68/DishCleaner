
using System.Collections.Generic;
using System.Linq;
using UnityEngine;

public class ConveyorSystem : MonoBehaviour
{
    [SerializeField] private GridOccupancy occupancy;

    private readonly List<ConveyorLine> lines = new();
    private bool linesBuilt;

    public IReadOnlyList<ConveyorLine> Lines => lines;

    public void ClearItems()
    {
        foreach (ConveyorLine line in lines)
        {
            foreach (ConveyorItem plate in line.Items)
                Destroy(plate.Item.gameObject);

            line.Items.Clear();
        }
    }

    public void RebuildLines()
    {
        linesBuilt = true;
        var previousLines = new List<ConveyorLine>(lines);

        // Clear previous line assignments.
        foreach (ConveyorLine line in lines)
        {
            foreach (Conveyor belt in line.Belts)
                if (belt != null)
                    belt.SetLine(null);
        }

        lines.Clear();

        Conveyor[] belts =
            FindObjectsByType<Conveyor>(
                FindObjectsSortMode.None
            );

        HashSet<Conveyor> visited = new();

        Conveyor[] registeredBelts = belts
            .Where(belt => occupancy.GetFacilityAt(belt.GridPosition) == belt.GetComponent<PlaceableFacility>())
            .ToArray();

        // Count incoming connections to find path starts.
        Dictionary<Conveyor, int> incoming = new();

        foreach (Conveyor belt in registeredBelts)
            incoming[belt] = 0;

        foreach (Conveyor belt in registeredBelts)
        {
            Conveyor next = GetNextBelt(belt);

            if (next != null)
                incoming[next]++;
        }

        foreach (Conveyor belt in registeredBelts)
        {
            if (visited.Contains(belt))
                continue;

            // Start with tiles that have no incoming belt.
            if (incoming[belt] != 0)
                continue;

            BuildLine(belt, visited, incoming);
        }

        // Start closed loops at a stable cell so saved distances restore consistently.
        foreach (Conveyor belt in registeredBelts
            .Where(belt => !visited.Contains(belt))
            .OrderBy(belt => belt.GridPosition.x)
            .ThenBy(belt => belt.GridPosition.y)
            .ThenBy(belt => belt.GridPosition.z))
        {
            if (!visited.Contains(belt))
                BuildLine(belt, visited, incoming);
        }

        // Keep plates on their current belt when a layout edit rebuilds the lines.
        foreach (ConveyorLine previousLine in previousLines)
        {
            foreach (ConveyorItem plate in previousLine.Items)
            {
                int beltIndex = Mathf.Max(0, Mathf.FloorToInt(plate.Distance));
                Conveyor belt = previousLine.Belts[beltIndex];
                ConveyorLine newLine = belt.Line;
                float distance = newLine.GetDistanceAt(belt) + plate.Distance - beltIndex;
                plate.Distance = Mathf.Clamp(distance, 0f, newLine.EndDistance);
                newLine.Items.Add(plate);
                plate.Item.transform.position = newLine.GetWorldPosition(plate.Distance);
            }
        }

        Debug.Log($"Built {lines.Count} conveyor lines.");

        for (int i = 0; i < lines.Count; i++)
        {
            ConveyorLine line = lines[i];

            Debug.Log(
                $"Line {i}: {line.Belts.Count} belts, " +
                $"Capacity: {line.Capacity}"
            );

            for (int j = 0; j < line.Belts.Count; j++)
            {
                Conveyor belt = line.Belts[j];

                Debug.Log(
                    $"  [{j}] Cell: {belt.GridPosition}, " +
                    $"Direction: {belt.Direction}"
                );
            }
        }
    }

    private void BuildLine(
        Conveyor start,
        HashSet<Conveyor> visited,
        Dictionary<Conveyor, int> incoming)
    {
        List<Conveyor> path = new();

        Conveyor current = start;

        while (current != null && !visited.Contains(current))
        {
            visited.Add(current);
            path.Add(current);

            Conveyor next = GetNextBelt(current);

            // Stop at a merge point.
            if (next != null && incoming[next] > 1)
                break;

            current = next;
        }

        if (path.Count > 0)
            lines.Add(new ConveyorLine(path));
    }

    private Conveyor GetNextBelt(Conveyor belt)
    {
        Vector3Int nextCell = belt.GetOutputCell();

        PlaceableFacility facility =
            occupancy.GetFacilityAt(nextCell);

        if (facility == null)
            return null;

        return facility.GetComponent<Conveyor>();
    }
    public bool TryAddItem(Conveyor conveyor, Item item)
    {
        if (conveyor == null || conveyor.Line == null)
            return false;

        return conveyor.Line.TryAddItem(item, conveyor);
    }
    private void Update()
    {
        if (!linesBuilt)
            RebuildLines();

        if (Time.deltaTime <= 0f)
            return;

        foreach (ConveyorLine line in lines)
        {
            line.Update(Time.deltaTime);
            TryUnloadToDestination(line);
        }

        foreach (ConveyorLine line in lines)
            TryLoadFromSource(line);
    }

    private void TryUnloadToDestination(ConveyorLine line)
    {
        if (line.Items.Count == 0)
            return;

        // Update sorts the items from front to back before advancing them.
        ConveyorItem front = line.Items[0];
        Conveyor lastBelt = line.Belts[line.Belts.Count - 1];
        if (front.Distance < line.EndDistance)
            return;

        PlaceableFacility destination = occupancy.GetFacilityAt(lastBelt.GetOutputCell());
        if (destination == null)
            return;

        bool accepted = lastBelt.IsDirtyPlate(front.Item) &&
            destination.TryGetComponent(out Sink sink) &&
            sink.TryAcceptDirtyPlate();

        if (!accepted && lastBelt.IsCleanPlate(front.Item) &&
            destination.TryGetComponent(out SellingStation sellingStation))
            accepted = sellingStation.TrySellCleanPlate();

        if (!accepted)
            return;

        line.Items.RemoveAt(0);
        Destroy(front.Item.gameObject);
    }

    private void TryLoadFromSource(ConveyorLine line)
    {
        Conveyor firstBelt = line.Belts[0];
        Vector3Int inputCell = firstBelt.GridPosition * 2 - firstBelt.GetOutputCell();
        PlaceableFacility source = occupancy.GetFacilityAt(inputCell);
        if (source != null && source.TryGetComponent(out Sink sink))
        {
            if (sink.getState() == SinkState.Ready && firstBelt.TryLoadPlate(PlateType.Clean))
                sink.ReleaseCleanPlate();

            return;
        }

        PlateManager pile = PlateManager.Instance;
        if (occupancy.IsPileAt(inputCell) && pile != null &&
            pile.PlatesRemaining > 0 && firstBelt.TryLoadPlate(PlateType.Dirty))
            pile.TryTakePlate();
    }
}
