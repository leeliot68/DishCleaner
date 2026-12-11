using UnityEngine;

public class PlatePile : MonoBehaviour, IInteractable
{
    public void Interact(PlayerInteractor interactor)
    {
        PlayerInventory inventory =
            interactor.GetComponent<PlayerInventory>();

        if (inventory == null)
            return;

        
        if (PlateManager.Instance.PlatesRemaining <= 0)
            return;

        
        if (inventory.TryPickup(PlateType.Dirty))
        {
            PlateManager.Instance.TryTakePlate();
        }
    }
}
