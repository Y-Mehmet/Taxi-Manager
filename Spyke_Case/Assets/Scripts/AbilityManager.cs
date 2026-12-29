using System.Collections.Generic;
using UnityEngine;
using System;
using System.Linq;


public class AbilityManager : MonoBehaviour
{
    public static AbilityManager Instance { get; private set; }

    public event Action<AbilityType, int> OnAbilityCountChanged;
    // Fired when Universal Pathfinding mode is entered/exited. Parameter = active (true=entered, false=exited)
    public static event Action<bool> OnUniversalPathfindingModeChanged;
    // Fired when Universal Pathfinding ability is used on a specific passenger
    public event Action<PassengerGroup> OnUniversalPathfindingUsed;

    private Dictionary<AbilityType, int> abilityInventory = new Dictionary<AbilityType, int>();

    private bool IsUniversalPathfindingModeActive = false;
    public bool FlightSelecting => IsUniversalPathfindingModeActive;
    public void PickParked(PassengerGroup group){
        if(!IsCraneModeActive || Time.timeScale<=0 || !GameManager.Instance ||
            GameManager.Instance.CurrentState!=GameManager.GameState.Playing || !CanPull(group))return;
        RushTouch.Sleigh();
        OnPassengerSelectedForCrane(group);
    }
    private bool IsCraneModeActive = false;
    public bool IsAbilityModeActive => IsUniversalPathfindingModeActive || IsCraneModeActive;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
           // DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void Start()
    {
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.OnDataLoaded += LoadData;
            LoadData(GameDataManager.Instance.GetSaveData());
        }
    }

    private void OnDestroy()
    {
        CancelAbilityMode();
        if (GameDataManager.Instance != null)
        {
            GameDataManager.Instance.OnDataLoaded -= LoadData;
        }
    }

    public void LoadData(SaveGameData data)
    {
        if (data == null) return;

        abilityInventory.Clear();

        // Use AddAbility to ensure OnAbilityCountChanged event is triggered for UI updates
        if (data.abilityUniversalPathfindingCount > 0) AddAbility(AbilityType.UniversalPathfinding, data.abilityUniversalPathfindingCount);
        if (data.abilityRemoveWagonsCount > 0) AddAbility(AbilityType.RemoveWagons, data.abilityRemoveWagonsCount);
        if (data.abilityAddNewStopCount > 0) AddAbility(AbilityType.AddNewStop, data.abilityAddNewStopCount);
        if (data.abilityShuffleWagonColorsCount > 0) AddAbility(AbilityType.ShuffleWagonColors, data.abilityShuffleWagonColorsCount);
    }

    public void SaveData(SaveGameData data)
    {
        if (data == null) return;

        data.abilityUniversalPathfindingCount = GetAbilityCount(AbilityType.UniversalPathfinding);
        data.abilityRemoveWagonsCount = GetAbilityCount(AbilityType.RemoveWagons);
        data.abilityAddNewStopCount = GetAbilityCount(AbilityType.AddNewStop);
        data.abilityShuffleWagonColorsCount = GetAbilityCount(AbilityType.ShuffleWagonColors);
    }

    /// <summary>
    /// Ability satın alır ve hemen kullanır, coin animasyonu gösterir.
    /// </summary>
    /// <param name="type">Ability tipi</param>
    /// <param name="cost">Maliyet</param>
    /// <param name="worldPosition">Animasyonun ba�Ylayaca�Yı pozisyon (opsiyonel)</param>
    public bool BuyAndUseAbility(AbilityType type, int cost, Vector3? worldPosition = null)
    {
        // Show animation if position is provided
        if (worldPosition.HasValue && GameEconomy.Instance != null)
        {
            /* Debug.Log($"[AbilityManager] BuyAndUseAbility called with animation. Position: {worldPosition.Value}, Cost: {cost}"); */
            
            // Use GameEconomy's SpendCoins which includes animation
            if (GameEconomy.Instance.GetCurrentCoins() >= cost)
            {
                GameEconomy.Instance.SpendCoins(cost, worldPosition.Value);
                // Execute directly without adding to inventory
                ExecuteAbility(type);
                return true;
            }
            else
            {
//                 Debug.LogWarning($"Not enough coins to buy and use {type}.");
                return false;
            }
        }
        else
        {
            // Fallback to old behavior without animation
            if (ResourceManager.Instance.SpendCoins(cost))
            {
                // Execute directly without adding to inventory
                ExecuteAbility(type);
                return true;
            }
            else
            {
//                 Debug.LogWarning($"Not enough coins to buy and use {type}.");
                return false;
            }
        }
    }

    public bool BuyAbility(AbilityType type, int cost)
    {
        if (ResourceManager.Instance.SpendCoins(cost))
        {
            AddAbility(type);
            return true;
        }
        else
        {
//             Debug.LogWarning($"Not enough coins to buy {type}.");
            return false;
        }
    }

    public void AddAbility(AbilityType type, int count = 1)
    {
        if (abilityInventory.ContainsKey(type))
        {
            abilityInventory[type] += count;
        }
        else
        {
            abilityInventory.Add(type, count);
        }
        OnAbilityCountChanged?.Invoke(type, abilityInventory[type]);
        /* Debug.Log($"Added {count} of {type}. You now have {abilityInventory[type]}."); */
    }

    public void UseAbility(AbilityType type)
    {
//         Debug.LogWarning($"<color=magenta>ability is active:</color>  [AbilityManager] UI button clicked for ability: {type}");

        if (!abilityInventory.ContainsKey(type) || abilityInventory[type] <= 0)
        {
//             Debug.LogWarning($"You don't have the {type} ability.");
            return;
        }

        ConsumeAbility(type);
        ExecuteAbility(type);
    }

    /// <summary>
    /// Directly execute an ability without consuming from inventory (used by new economy system)
    /// </summary>
    public void ExecuteAbilityDirect(AbilityType type)
    {
        ExecuteAbility(type);
    }

    private void ExecuteAbility(AbilityType type)
    {
        // Abilities that enter a mode and wait for input
        switch (type)
        {
            case AbilityType.UniversalPathfinding:
                if (IsUniversalPathfindingModeActive) CancelAbilityMode();
                else EnterUniversalPathfindingMode();
                return;
            case AbilityType.RemoveWagons:
                if (IsCraneModeActive) CancelAbilityMode();
                else EnterCraneMode();
                return;
        }

        // Abilities that execute immediately
        switch (type)
        {
            case AbilityType.AddNewStop:
                ExecuteAddNewStop();
                break;
            case AbilityType.ShuffleWagonColors:
                MetroManager.Instance.ShuffleWagonColors();
                break;
        }
    }


    private void ConsumeAbility(AbilityType type)
    {
        if (abilityInventory.ContainsKey(type) && abilityInventory[type] > 0)
        {
            abilityInventory[type]--;
            OnAbilityCountChanged?.Invoke(type, abilityInventory[type]);
            /* Debug.Log($"[AbilityManager] ABILITY CONSUMED: {type}. Remaining: {abilityInventory[type]}."); */
        }
        else
        {
//             Debug.LogWarning($"[AbilityManager] Tried to consume {type}, but none are in inventory.");
        }
    }

    bool chargeFlight;
    public void SelectPaidFlight(){
        EnterUniversalPathfindingMode();
        chargeFlight=IsUniversalPathfindingModeActive;
    }
    private void EnterUniversalPathfindingMode()
    {
        if (StopManager.Instance == null || !StopManager.Instance.HasAvailableStops())
        {
//             Debug.LogWarning("[AbilityManager] Cannot activate Universal Pathfinding: No available stops.");
            return;
        }

        CancelAbilityMode(); // Cancel any other active modes first
        IsUniversalPathfindingModeActive = true;

        InputManager.OnPassengerGroupTapped += OnPassengerSelectedForUniversalPathfinding;
        OnUniversalPathfindingModeChanged?.Invoke(true);
        /* Debug.Log("[AbilityManager] Universal Pathfinding mode ACTIVE. Select a passenger."); */
    }

    private void OnPassengerSelectedForUniversalPathfinding(PassengerGroup selectedPassenger)
    {
        /* Debug.Log($"Passenger '{selectedPassenger.name}' selected for Universal Pathfinding."); */
        if(chargeFlight){
            if(!selectedPassenger || selectedPassenger.Moving || selectedPassenger.onConveyorBelt ||
               !StopManager.Instance || StopManager.Instance.GetOccupiedStops().ContainsValue(selectedPassenger))return;
            const AbilityType flight=AbilityType.UniversalPathfinding;
            int price=NorthPole.Stock(flight)>0?0:NorthPole.Cost(flight);
            if(!StopManager.Instance.HasAvailableStops() || !NorthPole.Use(flight)){CancelAbilityMode();return;}
            if(price>0)GameManager.Instance?.CurrentInvoice?.OnBoosterUsed(price);
            if(AbilityUsageTracker.Instance)AbilityUsageTracker.Instance.OnAbilityUsed(flight);
            AbilityButton.Learned(flight);
        }
        // Deactivate the mode first so listeners know we're leaving the selection state
        CancelAbilityMode();
        // Notify listeners that the ability was used on this passenger
        OnUniversalPathfindingUsed?.Invoke(selectedPassenger);
        // ConsumeAbility(AbilityType.UniversalPathfinding); // Consumed upfront now
        selectedPassenger.TryUniversalMove();
    }

    public bool LassoSelecting=>IsCraneModeActive;
    public bool LassoActive => IsCraneModeActive || casting;
    bool casting;
    public static bool CanPull(PassengerGroup p) => p && p.isActiveAndEnabled && !p.Moving && p.GroupSize>0 && StopManager.Instance && StopManager.Instance.GetOccupiedStops().ContainsValue(p);
    public static bool HasTarget(){
        if(!StopManager.Instance)return false;
        foreach(var p in StopManager.Instance.GetOccupiedStops().Values)if(CanPull(p))return true;
        return false;
    }
    void Update(){
        if(IsCraneModeActive && !HasTarget())CancelAbilityMode();
    }
    private void EnterCraneMode()
    {
        if(casting||!HasTarget())return;
        CancelAbilityMode(); // Cancel any other active modes first
        IsCraneModeActive = true;
        InputManager.OnPassengerGroupTapped += OnPassengerSelectedForCrane;
        /* Debug.Log("[AbilityManager] Crane mode ACTIVE. Select a passenger group at a stop."); */
    }

    private void OnPassengerSelectedForCrane(PassengerGroup selectedPassenger)
    {
        if (StopManager.Instance == null)
        {
            Debug.LogError("[AbilityManager] StopManager not found. Cannot perform crane ability.");
            CancelAbilityMode();
            return;
        }

        if(!CanPull(selectedPassenger)||casting)return;
        CancelAbilityMode();
        StartCoroutine(CastLasso(selectedPassenger));
    }
    System.Collections.IEnumerator CastLasso(PassengerGroup selectedPassenger){
        casting=true;
        try{
            var line=SleighGuide.Cast(selectedPassenger);
            yield return new WaitForSeconds(.32f);
            int price=NorthPole.Stock(AbilityType.RemoveWagons)>0?0:NorthPole.Cost(AbilityType.RemoveWagons);
            if(!CanPull(selectedPassenger)||!GameManager.Instance||GameManager.Instance.CurrentState!=GameManager.GameState.Playing||!NorthPole.Use(AbilityType.RemoveWagons)){
                if(line)Destroy(line);
                yield break;
            }
            if(price>0)GameManager.Instance.CurrentInvoice?.OnBoosterUsed(price);
            AbilityButton.Learned(AbilityType.RemoveWagons);
            if(AbilityUsageTracker.Instance)AbilityUsageTracker.Instance.OnAbilityUsed(AbilityType.RemoveWagons);
            if(selectedPassenger.OriginUnderpass || selectedPassenger.fromConveyor){
                StopManager.Instance.EvictPassenger(selectedPassenger);
                var model=selectedPassenger.modelTransform;
                Vector3 old=model.localPosition,start=model.position;
                Vector3 finish=selectedPassenger.OriginUnderpass?selectedPassenger.OriginUnderpass.transform.position:new Vector3(start.x,0,-9.1f);
                for(float time=0;time<.42f;time+=Time.deltaTime){
                    float t=time/.42f;
                    model.position=Vector3.Lerp(start,finish,Mathf.SmoothStep(0,1,t))+Vector3.up*(.6f*Mathf.Sin(t*Mathf.PI));
                    yield return null;
                }
                model.localPosition=old;
            }
            Recall(selectedPassenger);
            yield return new WaitForSeconds(.46f);
        }finally{casting=false;}
    }
    void Recall(PassengerGroup selectedPassenger){
        bool isAtStop = selectedPassenger!=null;

        if (isAtStop)
        {
            // Evict from the stop first
            StopManager.Instance.EvictPassenger(selectedPassenger);

            bool handled = false;
            // Scenario 1: Passenger is from an Underpass
            if (selectedPassenger.OriginUnderpass != null)
            {
                /* Debug.Log($"[AbilityManager] Recalling passenger '{selectedPassenger.name}' to its Underpass."); */
                selectedPassenger.OriginUnderpass.ReturnPassengerToEndOfQueue(selectedPassenger);
                handled = true;
            }
            // Scenario 2: Passenger is from a Conveyor
            else if (selectedPassenger.fromConveyor)
            {
                /* Debug.Log($"[AbilityManager] Recalling passenger '{selectedPassenger.name}' to the Conveyor Belt."); */
                if (ConveyorBelt.Instance != null)
                {
                    ConveyorBelt.Instance.AddPassengerToEmptySlot(selectedPassenger);
                    handled = true;
                }
                else
                {
                    Debug.LogError("[AbilityManager] ConveyorBelt instance not found! Cannot return passenger.");
                }
            }

            // Fallback for any other passenger type
            if (!handled)
            {
//                 Debug.LogWarning($"[AbilityManager] Passenger '{selectedPassenger.name}' has an unknown origin. Using generic ReturnToOrigin().");
                selectedPassenger.ReturnToOrigin();
            }

            // Consume the ability and exit the mode
            CancelAbilityMode();
            // ConsumeAbility(AbilityType.RemoveWagons); // Consumed upfront now
        }
        else
        {
//             Debug.LogWarning($"[AbilityManager] Invalid target for Crane. '{selectedPassenger.name}' is not at a stop. Please select another.");
            // Do not cancel mode, allow user to select another passenger.
        }
    }

    public void CancelAbilityMode()
    {
        if (IsUniversalPathfindingModeActive)
        {
            chargeFlight=false;
            IsUniversalPathfindingModeActive = false;
            InputManager.OnPassengerGroupTapped -= OnPassengerSelectedForUniversalPathfinding;
            /* Debug.Log("[AbilityManager] Universal Pathfinding mode CANCELED."); */
            OnUniversalPathfindingModeChanged?.Invoke(false);
        }
        if (IsCraneModeActive)
        {
            IsCraneModeActive = false;
            InputManager.OnPassengerGroupTapped -= OnPassengerSelectedForCrane;
            /* Debug.Log("[AbilityManager] Crane mode CANCELED."); */
        }
    }

    private void ExecuteAddNewStop()
    {
        if (StopManager.Instance != null)
        {
            StopManager.Instance.ActivateNextStop();

            // Check if the max number of stops has been reached
            if (StopManager.Instance.AllStops.Count >= StopManager.Instance.AllPossibleStops.Count)
            {
                /* Debug.Log("[AbilityManager] Max stops reached. Disabling AddNewStop ability."); */
                // Set count to 0 to signal UI to disable the button
                if (abilityInventory.ContainsKey(AbilityType.AddNewStop))
                {
                    abilityInventory[AbilityType.AddNewStop] = 0;
                    OnAbilityCountChanged?.Invoke(AbilityType.AddNewStop, 0);
                }
            }
        }
        else
        {
            Debug.LogError("StopManager instance not found! Cannot execute AddNewStop ability.");
            // Refund the ability if it failed
            AddAbility(AbilityType.AddNewStop, 1);
        }
    }

    public int GetAbilityCount(AbilityType type)
    {
        if (abilityInventory.ContainsKey(type))
        {
            return abilityInventory[type];
        }
        return 0;
    }

    public bool IsAbilityAvailable(AbilityType type)
    {
        if(casting)return false;
        if(type==AbilityType.UniversalPathfinding)return IsUniversalPathfindingModeActive || (StopManager.Instance && StopManager.Instance.HasAvailableStops());
        if(type==AbilityType.RemoveWagons)return HasTarget();
        if(type==AbilityType.ShuffleWagonColors)return MetroManager.Instance && !MetroManager.Instance.IsAdjusting() &&
            WagonManager.Instance && WagonManager.Instance.GetActiveWagons().Count>=2;
        switch (type)
        {
            case AbilityType.AddNewStop:
                if (StopManager.Instance != null)
                {
                    return StopManager.Instance.HasInactiveStops();
                }
                return false;
            default:
                return true;
        }
    }
}
