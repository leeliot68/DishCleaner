
using UnityEngine;

public class CurrencyManager : MonoBehaviour
{
    public static CurrencyManager Instance { get; private set; }

    [SerializeField] private int startingMoney = 500;

    public int Money { get; private set; }

    private void Awake()
    {
        if (Instance != null && Instance != this)
        {
            Destroy(gameObject);
            return;
        }

        Instance = this;
        Money = startingMoney;
    }

    public bool CanAfford(int amount)
    {
        return amount >= 0 && Money >= amount;
    }

    public void AddMoney(int amount)
    {
        if (amount <= 0)
            return;

        Money += amount;
        Debug.Log($"Earned ${amount}. Total: ${Money}");
    }

    public bool TrySpendMoney(int amount)
    {
        if (!CanAfford(amount))
            return false;

        Money -= amount;
        Debug.Log($"Spent ${amount}. Total: ${Money}");
        return true;
    }

    public void SetMoney(int amount)
    {
        Money = Mathf.Max(0, amount);
    }
}
