using System.Collections.Generic;
using System.Collections;
using UnityEngine;
using System.Linq;
using GridSystem;
using DG.Tweening;

public class MetroManager : MonoBehaviour
{
    [Header("Mid vagon renkleri (sÄ±ralÄ±)")]
    public List<HyperCasualColor> midWagonColors = new List<HyperCasualColor> { HyperCasualColor.Blue, HyperCasualColor.Red, HyperCasualColor.Green, HyperCasualColor.Yellow, HyperCasualColor.Orange, HyperCasualColor.Purple, HyperCasualColor.Pink, HyperCasualColor.Cyan, HyperCasualColor.Lime, HyperCasualColor.White };
    [Header("Prefablar")]
    public GameObject headPrefab;
    public GameObject midPrefab;
    public GameObject endPrefab;

    [Header("Vagon ayarlarÄ±")]
    public int midCount = 10;
    [Tooltip("Vagonlar arasÄ± mesafe (birim)")]
    public float wagonSpacing = 1.5f;
    public MetroCheckpointPath checkpointPath;
    [Header("BaÄŸlantÄ±lar")]
    public PassengerGrid passengerGrid;


    private readonly List<MetroWagon> masterWagonList = new List<MetroWagon>();
    private List<MetroWagon> activeWagons = new List<MetroWagon>();
    
    private Dictionary<MetroWagon, float> originalWagonSpeeds = new Dictionary<MetroWagon, float>();
    private float currentSpeedMultiplier = 1f;
    public float PlaySpeed => currentSpeedMultiplier;
    private bool priming;
    public bool OpeningBoost { get; private set; }
    public int ManualSpeedChanges { get; private set; }

    public void GiftReachedCenter()
    {
        if (!OpeningBoost || priming || Time.timeScale <= 0f) return;
        OpeningBoost = false;
        ChangeSpeed(1f);
    }

    public static MetroManager Instance { get; private set; }

    public static event System.Action<bool> OnTrainAdjustmentStateChanged;
    public static event System.Action<string> OnSpeedMultiplierChanged;

    public static bool IsMovementStopped { get; private set; }
    private bool isAdjusting = false; 
    private List<Transform> pendingRemovedTransforms = new List<Transform>();
    private Coroutine pendingRemovalCoroutine = null;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);

        if(gameObject.scene.name=="AllLevel"){
            OpeningBoost=true;
            currentSpeedMultiplier=2f;
            priming=true;
        }
        WagonManager.Instance.OnWagonRemoved += HandleWagonRemoval;
    }

    void OnDestroy()
    {
        if (WagonManager.Instance != null)
        {
            WagonManager.Instance.OnWagonRemoved -= HandleWagonRemoval;
        }


    }



    public static void StopMovement()
    {
        if (IsMovementStopped) return;
        IsMovementStopped = true;
        /* Debug.Log("<color=red>TRAIN MOVEMENT STOPPED.</color>"); */
    }

    public static void StartMovement()
    {
        if (!IsMovementStopped) return;
        IsMovementStopped = false;
        /* Debug.Log("<color=green>TRAIN MOVEMENT RESTARTED.</color>"); */
    }

    public void SetSpeedMultiplier(float newMultiplier)
    {
        // A player's choice wins, including choosing 2x again before the midpoint.
        OpeningBoost=false;
        if (Mathf.Approximately(currentSpeedMultiplier,newMultiplier)) return;
        ManualSpeedChanges++;
        ChangeSpeed(newMultiplier);
    }

    void ChangeSpeed(float newMultiplier)
    {

        currentSpeedMultiplier = newMultiplier;
        ApplySpeedMultiplier();
        OnSpeedMultiplierChanged?.Invoke($"{currentSpeedMultiplier}x");
        /* Debug.Log($"[MetroManager] Speed explicitly set to {currentSpeedMultiplier}x."); */
    }

    public void ToggleSpeed()
    {
        float newSpeed;
        if (currentSpeedMultiplier == 1.0f)
        {
            newSpeed = 2.0f;
        }
        else
        {
            newSpeed = 1.0f;
        }
        SetSpeedMultiplier(newSpeed);
    }

    private void ApplySpeedMultiplier()
    {
        foreach (var wagon in masterWagonList)
        {
            if (wagon != null && originalWagonSpeeds.ContainsKey(wagon))
            {
                wagon.speed = originalWagonSpeeds[wagon] * (priming ? 4f : currentSpeedMultiplier);
            }
        }
        /* Debug.Log($"MetroManager: Wagon speeds set to {currentSpeedMultiplier}x."); */
    }

    public void PauseAllWagons()
    {
        foreach (var wagon in masterWagonList)
        {
            if (wagon != null)
            {
                wagon.enabled = false;
            }
        }
        /* Debug.Log("[MetroManager] All wagons paused"); */
    }

    public void ResumeAllWagons()
    {
        foreach (var wagon in masterWagonList)
        {
            if (wagon != null)
            {
                wagon.enabled = true;
            }
        }
        /* Debug.Log("[MetroManager] All wagons resumed"); */
    }

    void Start()
    {
        if (checkpointPath == null || checkpointPath.checkpoints == null || checkpointPath.checkpoints.Count == 0)
        {
            Debug.LogError("Checkpoint path atanmadÄ± veya boÅŸ!");
            return;
        }
        if (passengerGrid == null)
        {
            Debug.LogError("PassengerGrid referansÄ± MetroManager'a atanmadÄ±!");
            return;
        }



        // Reset adjustment state
        isAdjusting = false;
        pendingRemovedTransforms.Clear();
        pendingRemovalCoroutine = null;
        /* Debug.LogWarning($"🎬 <color=green>MetroManager START:</color> isAdjusting reset to FALSE, pending removals cleared"); */

        IsMovementStopped = false;
        masterWagonList.Clear();
        activeWagons.Clear();
        StartCoroutine(InitializeWagonsAfterDelay());
    }

    // Fill the invisible approach at the old feed rate, then honour the HUD setting.
    private void LateUpdate()
    {
        if (!priming || masterWagonList.Count == 0) return;
        var first = masterWagonList[0];
        if (first && first.GetCurrentCheckpointIndex() < checkpointPath.checkpoints.Count - ResourceManager.Instance.boardingStartIndex - 1) return;
        priming = false;
        ApplySpeedMultiplier();
    }

    private IEnumerator InitializeWagonsAfterDelay()
    {
        yield return null;

        if (checkpointPath == null)
        {
            Debug.LogError("FATAL HATA: MetroManager'daki 'Checkpoint Path' alanÄ± boÅŸ (None). LÃ¼tfen sahnedeki MetroManager objesine bir yol (MetroCheckpointPath) atayÄ±n.");
            yield break;
        }
        if (checkpointPath.checkpoints.Any(c => c == null))
        {
            Debug.LogError($"FATAL HATA: MetroManager'a atanan '{checkpointPath.name}' adlÄ± yolun 'Checkpoints' listesinde boÅŸ (None) veya yok edilmiÅŸ elemanlar var. LÃ¼tfen '{checkpointPath.name}' objesini seÃ§ip listeyi kontrol edin ve boÅŸ elemanlarÄ± silin veya dÃ¼zeltin.");
            yield break;
        }

        var wagonsFromManager = WagonManager.Instance.GetActiveWagons();
        masterWagonList.AddRange(wagonsFromManager);
        activeWagons.AddRange(wagonsFromManager);

        if (activeWagons.Count == 0)
        {
//             Debug.LogWarning("MetroManager, WagonManager'dan hiÃ§ vagon alamadÄ±. LevelSpawner'Ä±n Ã§alÄ±ÅŸtÄ±ÄŸÄ±ndan emin olun.");
            yield break;
        }

        /* Debug.Log($"MetroManager, {activeWagons.Count} adet vagonu WagonManager'dan aldÄ±."); */
        originalWagonSpeeds.Clear();

        for (int i = 0; i < activeWagons.Count; i++)
        {
            MetroWagon wagon = activeWagons[i];
            if (wagon == null) continue;

            if (i == 0) wagon.isHead = true;

            wagon.Init(checkpointPath, FindClosestCheckpointIndex(wagon.transform.position), wagon.wagonColor);
            originalWagonSpeeds[wagon] = wagon.speed;
        }



        ApplySpeedMultiplier();
        OnSpeedMultiplierChanged?.Invoke($"{currentSpeedMultiplier}x");
    }

    private void HandleWagonRemoval(MetroWagon removedWagon, Transform removedWagonTransform)
    {
        if (removedWagon != null && removedWagon.isHead)
        {
            MetroWagon newHead = masterWagonList.FirstOrDefault(w => w != null && w.gameObject.activeInHierarchy && w != removedWagon);
            if (newHead != null)
            {
                newHead.isHead = true;
//                 Debug.LogWarning($"HEAD DEÄÄ°ÅTÄ°! Yeni head vagon: {newHead.name}");
                StartMovement();
            }
            else
            {
                Debug.LogError("Last wagon removed! Train cannot move.");
                StopMovement();
            }
        }

        if (removedWagonTransform == null) return;

//         Debug.LogWarning($"MetroManager: OnWagonRemoved enqueued for transform '{removedWagonTransform.name}' at pos {removedWagonTransform.position}");
        pendingRemovedTransforms.Add(removedWagonTransform);

        if (pendingRemovalCoroutine == null)
        {
            pendingRemovalCoroutine = StartCoroutine(ProcessPendingRemovals());
        }
    }

    private System.Collections.IEnumerator ProcessPendingRemovals()
    {
        /* Debug.LogWarning($"🔧 <color=cyan>ProcessPendingRemovals STARTED:</color> isAdjusting={isAdjusting}, pendingCount={pendingRemovedTransforms.Count}"); */
        
        if (isAdjusting || pendingRemovedTransforms.Count == 0)
        {
            /* Debug.LogWarning($"⏭️ <color=yellow>ProcessPendingRemovals SKIPPED:</color> isAdjusting={isAdjusting}, pendingCount={pendingRemovedTransforms.Count}"); */
            pendingRemovalCoroutine = null;
            yield break;
        }

        isAdjusting = true;
        OnTrainAdjustmentStateChanged?.Invoke(true);
        /* Debug.LogWarning($"🚂 <color=orange>TRAIN ADJUSTMENT STARTED</color> (isAdjusting set to TRUE)"); */

        var removedTransform = pendingRemovedTransforms[0];
        pendingRemovedTransforms.RemoveAt(0);

        yield return null;

        activeWagons = WagonManager.Instance.GetActiveWagons();

        var items = new List<(Transform t, float progress)>();

        float GetPathProgress(Vector3 pos)
        {
            if (checkpointPath == null || checkpointPath.checkpoints == null || checkpointPath.checkpoints.Count < 2) return 0f;
            float bestDistSqr = float.MaxValue;
            float bestProgress = 0f;
            for (int si = 0; si < checkpointPath.checkpoints.Count - 1; si++)
            {
                Vector3 a = checkpointPath.checkpoints[si].position;
                Vector3 b = checkpointPath.checkpoints[si + 1].position;
                Vector3 ab = b - a;
                float len2 = ab.sqrMagnitude;
                float t = 0f;
                if (len2 > 0f) t = Mathf.Clamp01(Vector3.Dot(pos - a, ab) / len2);
                Vector3 proj = a + ab * t;
                float d2 = (pos - proj).sqrMagnitude;
                if (d2 < bestDistSqr)
                {
                    bestDistSqr = d2;
                    bestProgress = si + t;
                }
            }
            return bestProgress;
        }

        foreach (var w in activeWagons)
        {
            if (w == null) continue;
            float prog = 0f;
            int idx = w.GetCurrentCheckpointIndex();
            if (checkpointPath != null && checkpointPath.checkpoints != null && checkpointPath.checkpoints.Count > 1)
            {
                int seg = Mathf.Clamp(idx - 1, 0, checkpointPath.checkpoints.Count - 2);
                Vector3 a = checkpointPath.checkpoints[seg].position;
                Vector3 b = checkpointPath.checkpoints[seg + 1].position;
                Vector3 ab = b - a;
                float denom = ab.sqrMagnitude;
                float t = 0f;
                if (denom > 0f) t = Mathf.Clamp01(Vector3.Dot(w.transform.position - a, ab) / denom);
                prog = seg + t;
            }
            else
            {
                prog = GetPathProgress(w.transform.position);
            }
            items.Add((w.transform, prog));
        }
        items.Add((removedTransform, GetPathProgress(removedTransform.position)));

        items = items.OrderByDescending(i => i.progress).ToList();

        var rich = items.Select(i => (
            origTransform: i.t,
            pos: i.t != null ? i.t.position : Vector3.zero,
            rot: i.t != null ? i.t.rotation : Quaternion.identity,
            wagon: i.t != null ? i.t.GetComponent<MetroWagon>() : null
        )).ToList();

        var wagonTargetMap = new Dictionary<MetroWagon, (Vector3 pos, Quaternion rot)>();
        int removedIdx = rich.FindIndex(item => item.origTransform == removedTransform);

        if (removedIdx != -1)
        {
            for (int i = removedIdx - 1; i >= 0; i--)
            {
                var itemToMove = rich[i];
                var targetSlot = rich[i + 1];
                if (itemToMove.wagon != null)
                {
                    wagonTargetMap[itemToMove.wagon] = (targetSlot.pos, targetSlot.rot);
                }
            }
        }

        var movePairs = wagonTargetMap.Select(kv => (wagon: kv.Key, targetPos: kv.Value.pos, targetRot: kv.Value.rot)).ToList();

        if (movePairs.Count == 0)
        {
            /* Debug.LogWarning($"⚠️ <color=yellow>NO WAGONS TO MOVE:</color> Setting isAdjusting to FALSE"); */
            isAdjusting = false;
            if (pendingRemovedTransforms.Count > 0)
            {
                /* Debug.LogWarning($"📋 <color=cyan>More removals pending:</color> {pendingRemovedTransforms.Count}"); */
                pendingRemovalCoroutine = StartCoroutine(ProcessPendingRemovals());
            }
            else
            {
                /* Debug.LogWarning($"✅ <color=green>ALL REMOVALS COMPLETE:</color> Invoking OnTrainAdjustmentStateChanged(false)"); */
                pendingRemovalCoroutine = null;
                OnTrainAdjustmentStateChanged?.Invoke(false);
            }
            yield break;
        }

        float moveDuration = 0.5f;
        Sequence seq = DOTween.Sequence();

        foreach (var mp in movePairs)
        {
            if (mp.wagon == null) continue;
            seq.Join(mp.wagon.transform.DOMove(mp.targetPos, moveDuration).SetEase(Ease.InOutCubic));
            seq.Join(mp.wagon.transform.DORotateQuaternion(mp.targetRot, moveDuration).SetEase(Ease.InOutCubic));
        }

        seq.OnComplete(() => {
            /* Debug.LogWarning($"✅ <color=green>WAGON ADJUSTMENT ANIMATION COMPLETE:</color> {removedTransform.name}"); */
            foreach (var mp in movePairs)
            {
                if (mp.wagon == null) continue;
                mp.wagon.SetTargetCheckpoint(FindNearestCheckpointIndexExact(mp.targetPos));
            }

            isAdjusting = false;
            if (pendingRemovedTransforms.Count > 0)
            {
                /* Debug.LogWarning($"📋 <color=cyan>More removals pending:</color> {pendingRemovedTransforms.Count}, processing next."); */
                pendingRemovalCoroutine = StartCoroutine(ProcessPendingRemovals());
            }
            else
            {
                /* Debug.LogWarning($"✅ <color=green>ALL WAGON REMOVALS PROCESSED:</color> Invoking OnTrainAdjustmentStateChanged(false)"); */
                pendingRemovalCoroutine = null;
                OnTrainAdjustmentStateChanged?.Invoke(false);
            }
        });
    }

    private int FindClosestCheckpointIndex(Vector3 position)
    {
        int closestIndex = 0;
        float minDistance = float.MaxValue;

        for (int i = 0; i < checkpointPath.checkpoints.Count; i++)
        {
            float dist = Vector3.Distance(position, checkpointPath.checkpoints[i].position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closestIndex = i;
            }
        }

        return Mathf.Min(closestIndex + 1, checkpointPath.checkpoints.Count - 1);
    }

    private int FindNearestCheckpointIndexExact(Vector3 position)
    {
        int closestIndex = 0;
        float minDistance = float.MaxValue;

        if (checkpointPath == null || checkpointPath.checkpoints == null) return 0;

        for (int i = 0; i < checkpointPath.checkpoints.Count; i++)
        {
            float dist = Vector3.Distance(position, checkpointPath.checkpoints[i].position);
            if (dist < minDistance)
            {
                minDistance = dist;
                closestIndex = i;
            }
        }
        return closestIndex;
    }

    public bool IsAdjusting()
    {
        return isAdjusting;
    }

    public void ShuffleWagonColors()
    {
        if (isAdjusting) 
        {
//             Debug.LogWarning("[MetroManager] Cannot shuffle colors while another adjustment is in progress.");
            return;
        }
        
        StartCoroutine(ShuffleWagonColorsCoroutine());
    }

    private System.Collections.IEnumerator ShuffleWagonColorsCoroutine()
    {
        isAdjusting = true;
        OnTrainAdjustmentStateChanged?.Invoke(true);

        List<MetroWagon> wagonsToShuffle = masterWagonList.Where(w => w != null && w.gameObject.activeInHierarchy).ToList();

        if (wagonsToShuffle.Count < 2)
        {
//             Debug.LogWarning("[MetroManager] Not enough active wagons to shuffle.");
            isAdjusting = false;
            OnTrainAdjustmentStateChanged?.Invoke(false);
            yield break;
        }

        List<HyperCasualColor> originalColors = wagonsToShuffle.Select(w => w.wagonColor).ToList();
        List<Vector3> originalPositions = wagonsToShuffle.Select(w => w.transform.position).ToList();
        List<Renderer> wagonRenderers = wagonsToShuffle.Select(w => w.GetComponentInChildren<Renderer>()).ToList();
        List<HyperCasualColor> newColors = WagonManager.ShuffleColorGroups(originalColors);

        Sequence shuffleSequence = DOTween.Sequence();
        float animationDuration = 3f;
        float halfDuration = animationDuration / 2f;

        // Move up and fade to grey
        for (int i = 0; i < wagonsToShuffle.Count; i++)
        {
            shuffleSequence.Join(wagonsToShuffle[i].transform.DOMoveY(originalPositions[i].y + 2f, halfDuration).SetEase(Ease.OutQuad));
            if (wagonRenderers[i] != null)
            {
                // Fade to grey (still using color for animation)
                shuffleSequence.Join(wagonRenderers[i].material.DOColor(Color.grey, halfDuration));
            }
        }

        // Set the new color using the new material system at the peak
        shuffleSequence.AppendCallback(() => {
            for (int i = 0; i < wagonsToShuffle.Count; i++)
            {
                if (i < newColors.Count)
                {
                    // Use SetColor() which loads custom materials from Resources/Materials
                    wagonsToShuffle[i].SetColor(newColors[i]);
                }
            }
        });

        // Move down (color is already set by SetColor, no need to fade)
        for (int i = 0; i < wagonsToShuffle.Count; i++)
        {
            shuffleSequence.Join(wagonsToShuffle[i].transform.DOMoveY(originalPositions[i].y, halfDuration).SetEase(Ease.InQuad));
        }

        shuffleSequence.OnComplete(() =>
        {
            isAdjusting = false;
            OnTrainAdjustmentStateChanged?.Invoke(false);
            /* Debug.Log("[MetroManager] Wagon colors have been shuffled."); */
            
            // ✅ Animasyon bittikten sonra gap filling ve boarding kontrol et
            StartCoroutine(ProcessPendingRemovals());
        });

        yield return shuffleSequence.WaitForCompletion();
    }
}
