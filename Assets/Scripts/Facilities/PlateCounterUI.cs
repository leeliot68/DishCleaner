
using TMPro;
using UnityEngine;

public class PlateCounterUI : MonoBehaviour
{
    [SerializeField] private TMP_Text plateCountText;

    private void Start()
    {
        PlateManager.Instance.OnPlatesChanged += UpdateCount;

        UpdateCount(PlateManager.Instance.PlatesRemaining);
    }

    private void OnDestroy()
    {
        if (PlateManager.Instance != null)
            PlateManager.Instance.OnPlatesChanged -= UpdateCount;
    }

    private void UpdateCount(int remaining)
    {
        plateCountText.text =
            $"Plates Remaining: {remaining:N0}";
    }
}
