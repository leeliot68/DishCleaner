
using System.Collections;
using UnityEngine;

public class Sink : MonoBehaviour, IInteractable
{
    [SerializeField] private float washDuration = 2f;

    private SinkState state = SinkState.Empty;
    private Coroutine wash;
    private float washEndTime;

    public float WashTimeRemaining =>
        state == SinkState.Washing ? Mathf.Max(0f, washEndTime - Time.time) : 0f;

    public bool TryAcceptDirtyPlate()
    {
        if (state != SinkState.Empty)
            return false;

        StartWash(washDuration);
        return true;
    }

    public void ReleaseCleanPlate()
    {
        if (state == SinkState.Ready)
            state = SinkState.Empty;
    }

    public void Interact(PlayerInteractor player)
    {
        PlayerInventory inventory =
            player.GetComponent<PlayerInventory>();

        if (inventory == null)
            return;

        // Collect a completed plate
        if (state == SinkState.Ready &&
            inventory.HeldPlate == PlateType.None)
        {
            if (inventory.TryPickup(PlateType.Clean))
                ReleaseCleanPlate();

            return;
        }

        // Deposit a dirty plate
        if (inventory.HeldPlate == PlateType.Dirty)
        {
            if (state != SinkState.Empty)
            {
                Debug.Log("Sink full!");
                return;
            }

            if (inventory.TryRemovePlate(PlateType.Dirty))
                TryAcceptDirtyPlate();

            return;
        }

        if (inventory.HeldPlate == PlateType.Clean)
        {
            Debug.Log("Need a dirty plate!");
            return;
        }

        if (state == SinkState.Washing)
            Debug.Log("Washing in progress!");
        else
            Debug.Log("Need a dirty plate!");
    }


    public void RestoreState(SinkState savedState, float remaining)
    {
        if (wash != null)
            StopCoroutine(wash);

        wash = null;
        state = savedState;
        if (state == SinkState.Washing)
            StartWash(remaining);
    }

    private void StartWash(float duration)
    {
        state = SinkState.Washing;
        washEndTime = Time.time + duration;
        wash = StartCoroutine(WashPlate(duration));
    }

    private IEnumerator WashPlate(float duration)
    {
        Debug.Log("Washing started...");

        yield return new WaitForSeconds(duration);

        state = SinkState.Ready;
        wash = null;

        Debug.Log("Washing complete! Plate ready for collection.");
    }


    public SinkState getState()
    {
        return state;
    }
}
