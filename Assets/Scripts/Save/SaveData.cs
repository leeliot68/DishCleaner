using System;
using UnityEngine;

[Serializable]
public class SaveData
{
    public int saveVersion;

    public int money;
    public int platesRemaining;
    public long totalPlatesTaken;
    public Vector2 playerPosition;
    public PlateType heldPlate;
    public SavedFacility[] facilities;
    public SavedConveyorPlate[] conveyorPlates;
}

public enum FacilityKind
{
    Sink = 1,
    SellingStation = 2,
    Conveyor = 3
}

[Serializable]
public class SavedFacility
{
    public FacilityKind kind;
    public Vector3Int cell;
    public ConveyorDirection direction;
    public SinkState sinkState;
    public float washTimeRemaining;
}

[Serializable]
public class SavedConveyorPlate
{
    public PlateType plate;
    public Vector3Int beltCell;
    public float beltOffset;
}
