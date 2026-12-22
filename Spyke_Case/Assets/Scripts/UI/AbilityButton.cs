using UnityEngine;
using UnityEngine.UI;
using TMPro;

/// <summary>
/// Yetenekleri dinamik olarak satÄ±n almak veya kullanmak iÃ§in UI butonlarÄ±na eklenen script.
/// Buton, sahip olunan yetenek sayÄ±sÄ±na gÃ¶re "SatÄ±n Al" veya "Kullan" modlarÄ± arasÄ±nda geÃ§iÅŸ yapar.
/// Fiyat her kullanÄ±mda katlanÄ±r: 100, 200, 400, 800...
/// </summary>
[RequireComponent(typeof(Button))]
public class AbilityButton : MonoBehaviour
{
    [Header("Yetenek AyarlarÄ±")]
    [SerializeField] private AbilityType abilityType; // Bu butonun kontrol ettiÄŸi yetenek

    [Header("UI ReferanslarÄ±")]
    [SerializeField] private TextMeshProUGUI costText; // Maliyeti gÃ¶steren text (ability adÄ± yerine)
    [SerializeField] private TextMeshProUGUI abilityNameText;  // YeteneÄŸin adÄ±nÄ± gÃ¶steren text (opsiyonel)
    [SerializeField] private Image abilityIconImage; // Ability icon image

    private Button button;
    private Sprite originalIconSprite; // Original icon sprite
    private Vector2 originalIconSize; // Original icon size (to restore after SetNativeSize)

    private void Awake()
    {
        button = GetComponent<Button>();
        button.onClick.AddListener(HandleButtonClick);
    }

    private void Start()
    {
        if (AbilityManager.Instance != null)
        {
            AbilityManager.Instance.OnAbilityCountChanged += OnAbilityCountChanged;
        }
        else
        {
            Debug.LogError($"[AbilityButton:{abilityType}] AbilityManager.Instance is null. Cannot subscribe to events.");
        }

        // Listen to main coins changes (from GameEconomy)
        if (GameEconomy.Instance != null)
        {
            GameEconomy.OnMainCoinsChanged += OnCoinsChanged;
        }

        // Listen for stop changes to update availability
        if (abilityType == AbilityType.AddNewStop)
        {
             StopManager.OnStopRegistered += OnStopRegistered;
        }
        
        // Save original icon sprite and size
        if (abilityIconImage != null)
        {
            originalIconSprite = abilityIconImage.sprite;
            originalIconSize = abilityIconImage.rectTransform.sizeDelta;
        }

        InitializeButtonState();
    }

    private void OnDisable()
    {
        if (AbilityManager.Instance != null)
        {
            AbilityManager.Instance.OnAbilityCountChanged -= OnAbilityCountChanged;
        }
        
        if (GameEconomy.Instance != null)
        {
            GameEconomy.OnMainCoinsChanged -= OnCoinsChanged;
        }
        
        if (abilityType == AbilityType.AddNewStop)
        {
             StopManager.OnStopRegistered -= OnStopRegistered;
        }
    }

    private void OnDestroy()
    {
        button.onClick.RemoveListener(HandleButtonClick);
    }

    /// <summary>
    /// Resets the button's state, e.g., when a new level starts.
    /// </summary>
    public void ResetState()
    {
        InitializeButtonState();
    }

    private void InitializeButtonState()
    {
        if (AbilityManager.Instance == null || GameEconomy.Instance == null) 
        {
            Debug.LogError($"[AbilityButton:{abilityType}] Cannot initialize, a manager is missing.");
            return;
        }
        
        // Check if we're in AllLevel scene (build index 1)
        int currentSceneIndex = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        
        if (gameObject.scene.name == "AllLevel") // AllLevel scene
        {
            // Check if ability is unlocked
            if (AbilityUnlockManager.Instance != null)
            {
                bool isUnlocked = AbilityUnlockManager.Instance.IsAbilityUnlocked(abilityType);
                
                if (!isUnlocked)
                {
                    // Ability is locked - show unlock level and disable button
                    SetLockedState();
                    return;
                }
            }
        }

        int currentCoins = GameEconomy.Instance.GetMainCoins();
        UpdateButtonUI(currentCoins);
    }

    bool wasReady;
    int lastStock=-1;
    void LateUpdate(){
        if(!AbilityManager.Instance || !NorthPoleReady())return;
        bool ready=AbilityManager.Instance.IsAbilityAvailable(abilityType);
        int stock=NorthPole.Stock(abilityType);
        if(ready!=wasReady||stock!=lastStock){
            var badge=transform.Find("countImage/countText");
            if(badge && badge.TryGetComponent<TMPro.TMP_Text>(out var label))label.text=stock.ToString();
            wasReady=ready;lastStock=stock;UpdateButtonUI(NorthPole.Gold);
            var plate=transform.Find("Cost plate");
            if(plate && costText)plate.gameObject.SetActive(!string.IsNullOrEmpty(costText.text));
        }
    }
    bool NorthPoleReady()=>GameEconomy.Instance && NorthPole.Data!=null && button;
    private void HandleButtonClick()
    {
        if (AbilityManager.Instance == null || GameEconomy.Instance == null) return;
        if (AbilityUsageTracker.Instance == null) return;

        if (!AbilityManager.Instance.IsAbilityAvailable(abilityType) ||
            AbilityUnlockManager.Instance && !AbilityUnlockManager.Instance.IsAbilityUnlocked(abilityType)) return;
        int cost=NorthPole.Stock(abilityType)>0 ? 0 : NorthPole.Cost(abilityType);
        if(abilityType==AbilityType.RemoveWagons && (cost<=NorthPole.Gold || AbilityManager.Instance.LassoActive)){
            AbilityManager.Instance.ExecuteAbilityDirect(abilityType);
            return;
        }
        if(!NorthPole.Use(abilityType)){
            SnowShop.FreeBoost(this,abilityType,()=>UpdateButtonUI(NorthPole.Gold));
            return;
        }
        if(cost>0){
            GameManager.Instance?.CurrentInvoice?.OnBoosterUsed(cost);
            if(CoinAnimationManager.Instance)CoinAnimationManager.Instance.ShowCoinSpendWithShake(cost,GetWorldPositionFromUI());
        }
        AbilityUsageTracker.Instance.OnAbilityUsed(abilityType);
        AbilityManager.Instance.ExecuteAbilityDirect(abilityType);
        UpdateButtonUI(NorthPole.Gold);
    }

    /// <summary>
    /// UI pozisyonunu dÃ¼nya pozisyonuna Ã§evirir (animasyon iÃ§in)
    /// </summary>
    private Vector3 GetWorldPositionFromUI()
    {
        RectTransform rectTransform = GetComponent<RectTransform>();
        Canvas canvas = GetComponentInParent<Canvas>();
        
        if (canvas == null)
        {
//             Debug.LogWarning("[AbilityButton] Canvas not found, using transform.position");
            return transform.position;
        }

        // UI pozisyonunu dÃ¼nya pozisyonuna Ã§evir
        Vector3 worldPosition;
        if (canvas.renderMode == RenderMode.ScreenSpaceOverlay)
        {
            // Overlay mode iÃ§in ekran merkezinden offset hesapla
            worldPosition = rectTransform.position;
        }
        else
        {
            // Camera mode iÃ§in dÃ¼nya pozisyonunu al
            worldPosition = rectTransform.position;
        }

        /* Debug.Log($"[AbilityButton] UI Position: {rectTransform.position}, World Position: {worldPosition}"); */
        return worldPosition;
    }

    private void OnAbilityCountChanged(AbilityType type, int newCount)
    {
        if (type != this.abilityType) return;
        if (GameEconomy.Instance == null) return;

        UpdateButtonUI(GameEconomy.Instance.GetMainCoins());
    }

    private void OnCoinsChanged(int newCoins)
    {
        UpdateButtonUI(newCoins);
    }

    private void OnStopRegistered()
    {
        if (GameEconomy.Instance == null) return;
        UpdateButtonUI(GameEconomy.Instance.GetMainCoins());
    }

    private void UpdateButtonUI(int coinCount)
    {
        if (costText == null)
        {
          //  Debug.LogError($"[AbilityButton:{abilityType}] CostText reference is not set in the inspector!");
            return;
        }
        
        // Check if we're in AllLevel scene (build index 1)
        int currentSceneIndex = UnityEngine.SceneManagement.SceneManager.GetActiveScene().buildIndex;
        
        if (gameObject.scene.name == "AllLevel") // AllLevel scene
        {
            // Check if ability is unlocked
            if (AbilityUnlockManager.Instance != null)
            {
                bool isUnlocked = AbilityUnlockManager.Instance.IsAbilityUnlocked(abilityType);
                
                if (!isUnlocked)
                {
                    // Ability is locked - keep locked state
                    SetLockedState();
                    return;
                }
                else
                {
                    // Ability is unlocked - restore original icon and size
                    if (abilityIconImage != null && originalIconSprite != null)
                    {
                        abilityIconImage.sprite = originalIconSprite;
                        abilityIconImage.rectTransform.sizeDelta = originalIconSize;
                    }
                }
            }
        }

        // Check if ability is available (e.g., max stops not reached)
        bool isAvailable = AbilityManager.Instance.IsAbilityAvailable(abilityType);

        if (!isAvailable)
        {
            costText.text = abilityType==AbilityType.RemoveWagons ? (NorthPole.Stock(abilityType)>0?"":NorthPole.Cost(abilityType).ToString()) : "MAX";
            costText.color = Color.white;
            button.interactable = false;
            return;
        }

        // Get current cost based on usage count
        int stock=NorthPole.Stock(abilityType);
        int cost=NorthPole.Cost(abilityType);
        bool canPay=stock>0 || coinCount>=cost;
        bool video=!canPay && GameManager.Instance && GameManager.Instance.CurrentInvoice!=null &&
            !GameManager.Instance.CurrentInvoice.usedVideo && SnowShop.Available("boost");
        costText.text=stock>0?"":cost.ToString();
        costText.color=canPay||video?Color.white:Color.red;
        button.interactable=canPay||video;
    }

    private void SetLockedState()
    {
        if (AbilityUnlockManager.Instance == null) return;
        
        // Set unlock level text
        string unlockText = AbilityUnlockManager.Instance.GetUnlockLevelText(abilityType);
        costText.text = unlockText;
        // Don't change text color - keep original color
        
        // Change icon to locked sprite
        if (abilityIconImage != null)
        {
            Sprite lockedSprite = AbilityUnlockManager.Instance.GetLockedIconSprite();
            if (lockedSprite != null)
            {
                abilityIconImage.sprite = lockedSprite;
                // Use locked icon's native size instead of stretching
                abilityIconImage.SetNativeSize();
            }
        }
        
        // Disable button
        button.interactable = false;
        
        /* Debug.Log($"[AbilityButton] {abilityType} is LOCKED - {unlockText}"); */
    }
}
