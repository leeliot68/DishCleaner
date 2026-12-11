
using System;
using UnityEngine;

public class PlateManager : MonoBehaviour
{
    public static PlateManager Instance { get; private set; }

    [Header("Plate Pile")]
    [SerializeField, Min(0)] private int startingPlates = 1000;

    public int PlatesRemaining { get; private set; }

    // Lifetime statistic, useful for future prestige mechanics.
    public long TotalPlatesTaken { get; private set; }

    public event Action<int> OnPlatesChanged;

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        PlatesRemaining = startingPlates;
    }

    public bool TryTakePlate()
    {
        if (PlatesRemaining <= 0)
            return false;

        PlatesRemaining--;
        TotalPlatesTaken++;

        OnPlatesChanged?.Invoke(PlatesRemaining);
        return true;
    }

    public void SetPlatesRemaining(int amount)
    {
        PlatesRemaining = Mathf.Max(0, amount);
        OnPlatesChanged?.Invoke(PlatesRemaining);
    }

    public void RestoreState(int remaining, long totalTaken)
    {
        PlatesRemaining = Mathf.Max(0, remaining);
        TotalPlatesTaken = Math.Max(0L, totalTaken);

        OnPlatesChanged?.Invoke(PlatesRemaining);
    }

    public void ResetForPrestige()
    {
        PlatesRemaining = startingPlates;

        // Do not reset lifetime statistics.
        OnPlatesChanged?.Invoke(PlatesRemaining);
    }
}
