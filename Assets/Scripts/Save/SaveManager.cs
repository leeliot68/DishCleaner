using System;
using System.Collections.Generic;
using System.IO;
using UnityEngine;
using UnityEngine.InputSystem;

public class SaveManager : MonoBehaviour
{
    private const int CurrentVersion = 2;

    [SerializeField] private PlayerInventory playerInventory;
    [SerializeField] private GridOccupancy occupancy;
    [SerializeField] private GridPlacementManager placement;
    [SerializeField] private ConveyorSystem conveyorSystem;

    public static SaveManager Instance { get; private set; }

    private string SavePath =>
        Path.Combine(Application.persistentDataPath, "save.json");

    public bool HasSave => File.Exists(SavePath);

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(this);
            return;
        }

        Instance = this;
    }

    private void Update()
    {
        if (Keyboard.current == null)
            return;

        if (Keyboard.current.jKey.wasPressedThisFrame)
            SaveGame();

        if (Keyboard.current.kKey.wasPressedThisFrame)
            LoadGame();
    }

    public void SaveGame()
    {
        try
        {
            Rigidbody2D playerBody = GetPlayerBody();
            var data = new SaveData
            {
                saveVersion = CurrentVersion,
                money = CurrencyManager.Instance.Money,
                platesRemaining = PlateManager.Instance.PlatesRemaining,
                totalPlatesTaken = PlateManager.Instance.TotalPlatesTaken,
                playerPosition = playerBody.position,
                heldPlate = playerInventory.HeldPlate,
                facilities = CaptureFacilities(),
                conveyorPlates = CaptureConveyorPlates()
            };

            ValidateSnapshot(data);

            string path = SavePath;
            string temporaryPath = path + ".tmp";
            Directory.CreateDirectory(Application.persistentDataPath);
            File.WriteAllText(temporaryPath, JsonUtility.ToJson(data, true));
            if (File.Exists(path))
                File.Replace(temporaryPath, path, null);
            else
                File.Move(temporaryPath, path);

            Debug.Log($"Game saved to {path}");
        }
        catch (Exception e)
        {
            Debug.LogError($"Save failed: {e.Message}");
        }
    }

    public void LoadGame()
    {
        if (!HasSave)
        {
            Debug.Log("No save file found.");
            return;
        }

        try
        {
            Rigidbody2D playerBody = GetPlayerBody();
            string json = File.ReadAllText(SavePath);
            SaveData data = JsonUtility.FromJson<SaveData>(json);
            if (data == null || (data.saveVersion != 1 && data.saveVersion != CurrentVersion))
                throw new InvalidDataException("Unsupported save version.");

            if (data.saveVersion == CurrentVersion)
            {
                ValidateSnapshot(data);
                RestoreFactory(data);
                playerBody.position = data.playerPosition;
                playerBody.linearVelocity = Vector2.zero;
                playerInventory.RestoreHeldPlate(data.heldPlate);
                Physics2D.SyncTransforms();
            }

            CurrencyManager.Instance.SetMoney(data.money);
            PlateManager.Instance.RestoreState(data.platesRemaining, data.totalPlatesTaken);
            Debug.Log("Game loaded successfully.");
        }
        catch (Exception e)
        {
            Debug.LogError($"Load failed: {e.Message}");
        }
    }

    private Rigidbody2D GetPlayerBody()
    {
        if (playerInventory == null || !playerInventory.TryGetComponent(out Rigidbody2D body) ||
            occupancy == null || !occupancy.IsInitialized || placement == null ||
            conveyorSystem == null || CurrencyManager.Instance == null || PlateManager.Instance == null)
            throw new InvalidOperationException("The factory is not ready for saving or loading.");

        return body;
    }

    private SavedFacility[] CaptureFacilities()
    {
        var facilities = new List<SavedFacility>();
        foreach (PlaceableFacility facility in occupancy.GetRegisteredFacilities())
        {
            var saved = new SavedFacility { cell = facility.GridPosition };
            if (facility.TryGetComponent(out Sink sink))
            {
                saved.kind = FacilityKind.Sink;
                saved.sinkState = sink.getState();
                saved.washTimeRemaining = sink.WashTimeRemaining;
            }
            else if (facility.TryGetComponent(out Conveyor conveyor))
            {
                saved.kind = FacilityKind.Conveyor;
                saved.direction = conveyor.Direction;
            }
            else if (facility.TryGetComponent(out SellingStation _))
            {
                saved.kind = FacilityKind.SellingStation;
            }
            else
            {
                throw new InvalidOperationException($"Unknown facility at {saved.cell}.");
            }

            facilities.Add(saved);
        }

        return facilities.ToArray();
    }

    private SavedConveyorPlate[] CaptureConveyorPlates()
    {
        var plates = new List<SavedConveyorPlate>();
        foreach (ConveyorLine line in conveyorSystem.Lines)
        {
            foreach (ConveyorItem item in line.Items)
            {
                int index = Mathf.Clamp(Mathf.FloorToInt(item.Distance), 0, line.Belts.Count - 1);
                Conveyor belt = line.Belts[index];
                PlateType plate = PlateType.None;
                if (belt.IsDirtyPlate(item.Item))
                    plate = PlateType.Dirty;
                else if (belt.IsCleanPlate(item.Item))
                    plate = PlateType.Clean;

                plates.Add(new SavedConveyorPlate
                {
                    plate = plate,
                    beltCell = belt.GridPosition,
                    beltOffset = item.Distance - index
                });
            }
        }

        return plates.ToArray();
    }

    private void ValidateSnapshot(SaveData data)
    {
        if (data.facilities == null || data.conveyorPlates == null ||
            !Enum.IsDefined(typeof(PlateType), data.heldPlate) ||
            !float.IsFinite(data.playerPosition.x) || !float.IsFinite(data.playerPosition.y))
            throw new InvalidDataException("Invalid factory snapshot.");

        var cells = new HashSet<Vector3Int>();
        var belts = new Dictionary<Vector3Int, Conveyor>();
        foreach (SavedFacility saved in data.facilities)
        {
            if (saved == null)
                throw new InvalidDataException("Missing facility data.");

            PlaceableFacility prefab = placement.GetFacilityPrefab(saved.kind);
            if (prefab == null)
                throw new InvalidDataException($"Unknown facility type at {saved.cell}.");

            for (int x = 0; x < prefab.Footprint.x; x++)
            {
                for (int y = 0; y < prefab.Footprint.y; y++)
                {
                    Vector3Int cell = saved.cell + new Vector3Int(x, y, 0);
                    if (!occupancy.IsBuildableCell(cell) || !cells.Add(cell))
                        throw new InvalidDataException($"Invalid or overlapping facility cell {cell}.");
                }
            }

            if (saved.kind == FacilityKind.Sink &&
                (!prefab.TryGetComponent(out Sink _) ||
                 !Enum.IsDefined(typeof(SinkState), saved.sinkState) ||
                 !float.IsFinite(saved.washTimeRemaining) || saved.washTimeRemaining < 0f))
                throw new InvalidDataException($"Invalid sink at {saved.cell}.");

            if (saved.kind == FacilityKind.Conveyor)
            {
                if (!prefab.TryGetComponent(out Conveyor belt) ||
                    !Enum.IsDefined(typeof(ConveyorDirection), saved.direction))
                    throw new InvalidDataException($"Invalid conveyor at {saved.cell}.");

                belts.Add(saved.cell, belt);
            }
        }

        foreach (SavedConveyorPlate plate in data.conveyorPlates)
        {
            if (plate == null || !belts.TryGetValue(plate.beltCell, out Conveyor belt) ||
                !belt.CanCreatePlate(plate.plate) || !float.IsFinite(plate.beltOffset) ||
                plate.beltOffset >= 1f)
                throw new InvalidDataException("Invalid conveyor plate data.");
        }
    }

    private void RestoreFactory(SaveData data)
    {
        placement.CancelPlacement();
        conveyorSystem.ClearItems();
        foreach (PlaceableFacility facility in occupancy.GetRegisteredFacilities())
        {
            occupancy.Unregister(facility);
            facility.gameObject.SetActive(false);
            Destroy(facility.gameObject);
        }

        foreach (SavedFacility saved in data.facilities)
        {
            PlaceableFacility prefab = placement.GetFacilityPrefab(saved.kind);
            PlaceableFacility facility = Instantiate(
                prefab, placement.GetFacilityPosition(prefab, saved.cell), Quaternion.identity);
            occupancy.Register(facility, saved.cell);

            if (facility.TryGetComponent(out Sink sink))
                sink.RestoreState(saved.sinkState, saved.washTimeRemaining);

            if (facility.TryGetComponent(out Conveyor conveyor))
                conveyor.SetDirection(saved.direction);
        }

        conveyorSystem.RebuildLines();
        foreach (SavedConveyorPlate plate in data.conveyorPlates)
        {
            Conveyor belt = occupancy.GetFacilityAt(plate.beltCell).GetComponent<Conveyor>();
            belt.RestorePlate(plate.plate, plate.beltOffset);
        }
    }
}
