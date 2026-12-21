using UnityEngine;
using System;

/// <summary>
/// Yeni ekonomi sistemi: TempResource (level iÃ§i) ve MainResource (kalÄ±cÄ±) yÃ¶netimi
/// </summary>
public class GameEconomy : MonoBehaviour
{
    public static GameEconomy Instance { get; private set; }

    // Events
    public static event Action<int> OnTempCoinsChanged;
    public static event Action<int> OnMainCoinsChanged;

    // Temp Resource - Level iÃ§inde kazanÄ±lan para (gÃ¶rÃ¼nmez, sadece level sonunda hesaplanÄ±r)
    private int tempCoins = 0;

    // Main Resource - GerÃ§ek para (ResourceManager'dan alÄ±nÄ±r)
    public int MainCoins => ResourceManager.Instance != null ? ResourceManager.Instance.CurrentCoins : 0;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }
    }

    private void Start()
    {
        // Level baÅŸladÄ±ÄŸÄ±nda temp coins sÄ±fÄ±rlanÄ±r
        ResetTempCoins();
    }

    /// <summary>
    /// Level baÅŸÄ±nda temp coins sÄ±fÄ±rla
    /// </summary>
    public void ResetTempCoins()
    {
        tempCoins = 0;
        OnTempCoinsChanged?.Invoke(tempCoins);
        /* Debug.Log("[GameEconomy] Temp coins reset to 0"); */
    }

    /// <summary>
    /// Temp Resource'a coin ekle (level iÃ§i kazanÃ§)
    /// </summary>
    public void AddTempCoins(int amount)
    {
        if (amount <= 0) return;

        tempCoins += amount;
        OnTempCoinsChanged?.Invoke(tempCoins);
        /* Debug.Log($"[GameEconomy] +{amount} temp coins. Total temp: {tempCoins}"); */
    }

    /// <summary>
    /// Temp Resource'tan coin Ã§Ä±kar (cezalar iÃ§in)
    /// </summary>
    public void DeductTempCoins(int amount)
    {
        if (amount <= 0) return;

        tempCoins -= amount;
        OnTempCoinsChanged?.Invoke(tempCoins);
        /* Debug.Log($"[GameEconomy] -{amount} temp coins. Total temp: {tempCoins}"); */
    }

    /// <summary>
    /// Main Resource'tan coin harca (ability kullanÄ±mÄ± iÃ§in)
    /// </summary>
    public bool SpendMainCoins(int amount)
    {
        if (amount <= 0) return false;

        if (ResourceManager.Instance != null)
        {
            bool success = ResourceManager.Instance.SpendCoins(amount);
            if (success)
            {
                OnMainCoinsChanged?.Invoke(MainCoins);
                /* Debug.Log($"[GameEconomy] Spent {amount} main coins. Remaining: {MainCoins}"); */
            }
            return success;
        }

        return false;
    }

    /// <summary>
    /// Main Resource'a coin ekle
    /// </summary>
    public void AddMainCoins(int amount)
    {
        if (amount <= 0) return;

        if (ResourceManager.Instance != null)
        {
            ResourceManager.Instance.AddCoins(amount);
            OnMainCoinsChanged?.Invoke(MainCoins);
            /* Debug.Log($"[GameEconomy] Added {amount} main coins. Total: {MainCoins}"); */
        }
    }

    /// <summary>
    /// Level sonu: Temp coins'i fatura ile birlikte Main Resource'a aktar
    /// Negatif kazanÃ§ durumunda main resource'tan dÃ¼ÅŸer ama asla 0'Ä±n altÄ±na inmez
    /// </summary>
    public int GetTempCoins() => tempCoins;
    public int GetMainCoins() => MainCoins;

    // Eski sistemle uyumluluk iÃ§in
    public int GetCurrentCoins() => MainCoins;
    
    public void SpendCoins(int cost, Vector3 worldPosition)
    {
        SpendMainCoins(cost);
        // Animasyon iÃ§in CoinAnimationManager kullanÄ±labilir
        if (CoinAnimationManager.Instance != null)
        {
            CoinAnimationManager.Instance.ShowSpendingFeedback(cost, worldPosition);
        }
    }
}
