using UnityEngine;
using System.Collections;
using System.Collections.Generic;
using GridSystem;
using GridSystem.Data;
using DG.Tweening;
public class PassengerGroup : MonoBehaviour
{
    public event System.Action<PassengerGroup> OnGroupDeparted;
    public static event System.Action OnGroupClicked;
    public event System.Action<int> OnGroupSizeDecreased;
    public event System.Action<int> OnAvailableSlotsChanged;
    public event System.Action<int> OnCapacityChanged;
    [Header("Slot Event/Capacity")]
    public int maxGroupSize = 4; 
    private int _groupSize = 4;
    private int _lastAvailableSlots = -1;
    public int GroupSize
    {
        get => _groupSize;
        set
        {
            if (_groupSize == value) return; // Prevent firing events if the value hasn't changed.

            int oldGroupSize = _groupSize;
            _groupSize = value;

            // This is the new, clear event for capacity changes.
            /* Debug.Log($"[PassengerGroup] {name} GroupSize changed from {oldGroupSize} to {_groupSize}. Invoking OnCapacityChanged."); */
            OnCapacityChanged?.Invoke(_groupSize);

            // --- Keep old events for compatibility with other systems that might be using them ---
            // This event fires only on decrease.
            if (_groupSize < oldGroupSize)
            {
                OnGroupSizeDecreased?.Invoke(_groupSize);
            }

            // This event is for the 'filled slots' logic, which seems to be inverted.
            int oldSlots = Mathf.Max(0, maxGroupSize - oldGroupSize);
            int newSlots = AvailableSlots;
            if (newSlots != oldSlots && gameObject.activeInHierarchy)
            {
                OnAvailableSlotsChanged?.Invoke(newSlots);
            }
            _lastAvailableSlots = newSlots;
        }
    }
    public int AvailableSlots => Mathf.Max(0, maxGroupSize - GroupSize);
    public Vector2Int moveDirection = Vector2Int.up;
    public HyperCasualColor groupColor = HyperCasualColor.Yellow;
    public Vector3 originalPosition;
    public Vector2Int homeGridPos;

    // Origin tracking for abilities
    public UnderpassController OriginUnderpass { get; set; }
    public bool fromConveyor = false;
    [SerializeField]
     float moveSpeed = 10f; 
    public Transform modelTransform;
    public Vector2Int gridPos; 

    [Header("Initialization")]
    [Tooltip("If true, this object will be placed at `gridPos` on Start(). Leave false for manual placement.")]
    public bool useGridPosition = false;
    [Header("YÃ¶n GÃ¶stergesi")]
    public Transform directionIndicator;

    [Header("Effects")]
    public ParticleSystem exhaustParticles;

    [Header("Convoy (train) settings")]
    public PassengerGroup followTarget = null;
    [Tooltip("Number of steps of delay behind the leader (1 = directly into leader's previous cell)")]
    public int followStepDelay = 1;

    private static List<PassengerGroup> allGroups = new List<PassengerGroup>();

    [Header("Rail mode")]
    public bool railMode = true;
    private static Dictionary<PassengerGroup, List<Vector2Int>> leaderRoutes = new Dictionary<PassengerGroup, List<Vector2Int>>();
    private int lastRailIndex = -1;
    public bool isRailHead = false;
    private static List<Vector2Int> globalRailRoute = new List<Vector2Int>();
    private Queue<Vector2Int> followQueue = new Queue<Vector2Int>();
    private bool processingFollowQueue = false;
    private Queue<int> checkpointQueue = new Queue<int>();
    private bool processingCheckpointQueue = false; // Renamed to avoid conflict
    public bool Moving => isMoving || settling;
    private bool isMoving = false;
    private bool settling;
    private Tween bump;
    private Quaternion beforeBump;
    private void StopBump(){
        if(bump==null)return;
        bump.Kill();
        bump=null;
        if(modelTransform)modelTransform.rotation=beforeBump;
    }
    private void Bump(){
        if(!modelTransform||isMoving||settling)return;
        StopBump();
        beforeBump=modelTransform.rotation;
        bump=modelTransform.DOShakeRotation(.29f,new Vector3(0,15,0),7,80,true)
            .OnComplete(()=>{modelTransform.rotation=beforeBump;bump=null;});
    }
    private Tween activeMovementTween = null;
    private float activeTweenBaseSpeed = 1f;
    private enum MovementType { None, Path, Move, Jump }
    private MovementType activeMovementType = MovementType.None;
    private Vector3[] activeMovementPathPoints = null;
    private Vector3 activeMovementTarget = Vector3.zero; 

    
    private void OnEnable()
    {
        if (exhaustParticles)
        {
            exhaustParticles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
            var settings = exhaustParticles.main;
            settings.playOnAwake = false;
        }
        InputManager.OnPassengerGroupTapped += HandleTap;
    }

    private SleighFlight activeFlight;
    private void EndFlight()
    {
        activeFlight?.Finish();
        activeFlight = null;
    }

    private void OnDisable()
    {
        EndFlight();
        InputManager.OnPassengerGroupTapped -= HandleTap; // Renamed to avoid conflict

        if (PassengerGrid.Instance != null)
        {
            PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
        }
    }

    public bool onConveyorBelt = false;
    void Start()
    {
        moveSpeed *= 1.5f;
        originalPosition = transform.position;
        OnAvailableSlotsChanged += (slots) => /* Debug.Log($"[PassengerGroup] {name} kalan slot: {slots}"); */
        _lastAvailableSlots = AvailableSlots;
        OnAvailableSlotsChanged?.Invoke(_lastAvailableSlots);

        FactoryArt.Sleigh(this);
        SetGroupColor(groupColor);

        if (useGridPosition && PassengerGrid.Instance != null)
        {
            transform.position = PassengerGrid.Instance.GetWorldPosition(gridPos);
            PassengerGrid.Instance.RegisterOccupant(gridPos, this);
        }
        else if (!useGridPosition && PassengerGrid.Instance != null)
        {
            var gd = PassengerGrid.Instance.gridData;
            if (gd != null)
            {
                Vector3 relative = transform.position - PassengerGrid.Instance.transform.position - gd.worldOffset;
                int gx = Mathf.RoundToInt(relative.x / gd.cellSize);
                int gy = Mathf.RoundToInt(relative.z / gd.cellSize);
                gx = Mathf.Clamp(gx, 0, gd.width - 1);
                gy = Mathf.Clamp(gy, 0, gd.height - 1);
                Vector2Int inferred = new Vector2Int(gx, gy);
                gridPos = inferred;
                if (PassengerGrid.Instance.IsOccupied(gridPos))
                {
//                     Debug.LogWarning($"Passenger '{name}' manual placement at {gridPos} conflicts with existing occupant.");
                }
                PassengerGrid.Instance.RegisterOccupant(gridPos, this);
            }
        }
        homeGridPos = gridPos;
        WinterCover.Attach(this);

        if (!allGroups.Contains(this)) allGroups.Add(this); // Renamed to avoid conflict
    }
    private void HandleTap(PassengerGroup tappedGroup)
    {
        if (tappedGroup != this) return;

        if (AbilityManager.Instance && AbilityManager.Instance.LassoActive) return;
        if (onConveyorBelt)
        {
            TryMoveToWaitingArea();
            return;
        }

        if (AbilityManager.Instance != null && AbilityManager.Instance.IsAbilityModeActive)
        {
            // The tap will be handled by the AbilityManager's subscriber. Do nothing here.
            /* Debug.Log($"[PassengerGroup] Tap on {name} is being handled by an active ability."); */
            return;
        }

        // If the passenger is already at a stop, do not allow it to move again.
        if (StopManager.Instance != null && StopManager.Instance.GetOccupiedStops().ContainsValue(this))
        {
            /* Debug.Log($"[PassengerGroup] Tap on {name} ignored because it is already at a stop."); */
            return;
        }

        /* Debug.Log($"[PassengerGroup] Tap detected on {name} via event, initiating normal move."); */
        OnGroupClicked?.Invoke();
        TryMoveForwardWithLog();
    }

    void Update()
    {
        UpdateFollowQueue();
        UpdateCheckpointQueue();

    }

    public void TryMoveForwardWithLog()
    {
        if(Moving || WinterCover.Locked(this))return;
        StopBump();
        if (isMoving)
        {
//             Debug.LogWarning($"Yolcu '{name}' zaten hareket halinde olduÄŸu iÃ§in yeni hareket baÅŸlatÄ±lamadÄ±.");
            return;
        }

        if (StopManager.Instance != null && !StopManager.Instance.HasAvailableStops())
        {
//             Debug.LogWarning($"TÃ¼m duraklar dolu veya rezerve edilmiÅŸ. '{name}' iÃ§in hareket baÅŸlatÄ±lamadÄ±.");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowFloatingText("All Stops Full", transform.position);
            }
            return;
        }

        Vector2Int nextPos = gridPos + moveDirection;
        var cell = PassengerGrid.Instance.GetCell(nextPos.x, nextPos.y);
        if (cell == null || cell.cellType == GridCellType.Blocked || cell.cellType == GridCellType.Empty)
        {
            /* Debug.Log($"PassengerGroup hareket edemedi. Engel veya grid dÄ±ÅŸÄ±: {nextPos}"); */
            StartCoroutine(BounceVisual());
            return;
        }

//         Debug.LogWarning($"[MoveStart] Passenger '{name}' at {gridPos} moving {moveDirection}");

        List<Vector2Int> straightVec = new List<Vector2Int>();
        Vector2Int pathfindingStartPoint = gridPos;
        Vector2Int tempCursor = gridPos + moveDirection;
        while (PassengerGrid.Instance.GetCell(tempCursor.x, tempCursor.y) != null)
        {
            var currentCell = PassengerGrid.Instance.GetCell(tempCursor.x, tempCursor.y);
            if (currentCell.cellType == GridCellType.Blocked || currentCell.cellType == GridCellType.Empty) break;
            straightVec.Add(tempCursor);
            if (currentCell.cellType == GridCellType.Walkable || currentCell.cellType == GridCellType.Stop) { pathfindingStartPoint = tempCursor; break; }
            tempCursor += moveDirection;
        }

        AttemptPathfinding(pathfindingStartPoint, straightVec);
    }

    public void TryUniversalMove()
{
        if(Moving || WinterCover.Locked(this))return;
        StopBump();
    if (isMoving)
    {
//             Debug.LogWarning($"[UniversalMove] Yolcu '{name}' zaten hareket halinde olduğu için yeni hareket başlatılamadı.");
        return;
    }

    if (StopManager.Instance == null || !StopManager.Instance.HasAvailableStops())
    {
//             Debug.LogWarning($"[UniversalMove] Tüm duraklar dolu veya rezerve edilmiş. '{name}' için hareket başlatılamadı.");
        if (UIManager.Instance != null)
        {
            UIManager.Instance.ShowFloatingText("All Stops Full", transform.position);
        }
        return;
    }

    // Check if we're in WaitingArea - if so, use pathfinding to find nearest Walkable
    var currentCell = PassengerGrid.Instance.GetCell(gridPos.x, gridPos.y);
    List<Vector2Int> initialPathSegment = new List<Vector2Int>();
    Vector2Int pathfindingStartPoint = gridPos;
    
    if (currentCell != null && currentCell.cellType == GridCellType.WaitingArea)
    {
        // Use pathfinding to find ALL Walkable cells, then pick the nearest one
        List<Vector2Int> walkableCells = new List<Vector2Int>();
        
        for (int y = 0; y < PassengerGrid.Instance.gridData.height; y++)
        {
            for (int x = 0; x < PassengerGrid.Instance.gridData.width; x++)
            {
                var cell = PassengerGrid.Instance.GetCell(x, y);
                if (cell != null && cell.cellType == GridCellType.Walkable)
                {
                    walkableCells.Add(new Vector2Int(x, y));
                }
            }
        }
        
        if (walkableCells.Count == 0)
        {
            Debug.LogError($"[UniversalMove] No Walkable cells found in grid");
            StartCoroutine(BounceVisual());
            return;
        }
        
        // Find shortest path to any Walkable (allowing WaitingArea in path)
        List<Vector2Int> bestPath = null;
        int bestLength = int.MaxValue;
        
        foreach (var walkablePos in walkableCells)
        {
            var path = PassengerGrid.Instance.FindPathToTarget(
                gridPos, 
                walkablePos, 
                this, 
                new List<GridCellType> { GridCellType.WaitingArea, GridCellType.Walkable }
            );
            
            if (path != null && path.Count > 0 && path.Count < bestLength)
            {
                bestLength = path.Count;
                bestPath = path;
            }
        }
        
        if (bestPath == null || bestPath.Count == 0)
        {
            Debug.LogError($"[UniversalMove] No path to Walkable found from WaitingArea at {gridPos}");
            StartCoroutine(BounceVisual());
            return;
        }
        
        // Use the path to Walkable as initial segment
        initialPathSegment = bestPath;
        pathfindingStartPoint = bestPath[bestPath.Count - 1];
        
        /* Debug.LogWarning($"[UniversalMove] Found path to Walkable at {pathfindingStartPoint}, length: {bestPath.Count}"); */
    }

    AttemptPathfinding(pathfindingStartPoint, initialPathSegment, true);
}

    private void AttemptPathfinding(Vector2Int pathfindingStartPoint, List<Vector2Int> initialPathSegment, bool fly = false)
    {
        var reservation = StopManager.Instance.ReserveFirstFreeStop(this);
        if (reservation == null)
        {
//             Debug.LogWarning($"[PathPlan] Could not reserve a stop for {name}. Pathfinding aborted.");
            StartCoroutine(BounceVisual());
            return;
        }

        var (stopWorldPos, stopIndex) = reservation.Value;

        // Get the grid position of the reserved stop
        Vector2Int reservedStopGridPos = PassengerGrid.Instance.gridData.stopSlots[stopIndex];

        // Find path directly to the reserved stop
       List<Vector2Int> path = PassengerGrid.Instance.FindPathToTarget(pathfindingStartPoint, reservedStopGridPos, this, new List<GridCellType> { GridCellType.Walkable, GridCellType.Stop });

        if (path != null)
        {
            List<Vector2Int> fullPath = new List<Vector2Int>(initialPathSegment);
            fullPath.AddRange(path);
//             Debug.LogWarning($"[PathPlan] Path found for {name}. Length: {fullPath.Count}. Starting movement.");
            StartCoroutine(ExecuteContinuousPath(fullPath, stopIndex, stopWorldPos, fly: fly));
        }
        else
        {
            Debug.LogError($"[PathPlan] FAILED. No path found for {name} from {pathfindingStartPoint} to any destination.");
            StopManager.Instance.CancelReservation(stopIndex, this);
            StartCoroutine(BounceVisual());
        }
    }

    private List<Vector2Int> FindPathToHighestWalkableCell(Vector2Int from)
    {
        int maxY = int.MinValue;
        List<Vector2Int> candidates = new List<Vector2Int>();
        for (int y = 0; y < PassengerGrid.Instance.gridData.height; y++)
        {
            for (int x = 0; x < PassengerGrid.Instance.gridData.width; x++)
            {
                var c = PassengerGrid.Instance.GetCell(x, y);
                if (c != null && c.cellType == GridCellType.Walkable)
                {
                    if (y > maxY) { maxY = y; candidates.Clear(); candidates.Add(new Vector2Int(x, y)); }
                    else if (y == maxY) { candidates.Add(new Vector2Int(x, y)); }
                }
            }
        }

        List<Vector2Int> bestPath = null;
        int bestLen = int.MaxValue;
        foreach (var cand in candidates)
        {
            var p = PassengerGrid.Instance.FindPathToTarget(from, cand, this, new List<GridCellType> { GridCellType.Walkable, GridCellType.Stop });
            if (p != null && p.Count > 0 && p.Count < bestLen)
            {
                bestLen = p.Count;
                bestPath = p;
            }
        }
        return bestPath;
    }

   

    void OnDestroy()
    {
        if (allGroups.Contains(this)) allGroups.Remove(this);
    }

    public void SetGroupColor(HyperCasualColor color)
    {
        // Update the property so it holds the correct value
        this.groupColor = color;
        FactoryArt.Repaint(this);

        // Try to load a material from Resources/Materials folder matching the color name
        string materialPath = $"Materials/{color.ToString()}";
        Material colorMaterial = Resources.Load<Material>(materialPath);
        
        if (colorMaterial != null)
        {
            // Material found in Resources/Materials - use it
            /* Debug.Log($"[PassengerGroup] Using custom material from Resources: {materialPath}"); */
            
            foreach (Transform child in transform)
            {
                if (directionIndicator != null && child == directionIndicator) continue;

                var renderer = child.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    // Assign the custom material
                    renderer.material = colorMaterial;
                }
            }
        }
        else
        {
            // No custom material found - use old system (set color property)
            /* Debug.Log($"[PassengerGroup] No custom material found for {color}, using color property"); */
            
            foreach (Transform child in transform)
            {
                if (directionIndicator != null && child == directionIndicator) continue;

                var renderer = child.GetComponentInChildren<Renderer>();
                if (renderer != null)
                {
                    // Use the newly set property to change the material color
                    renderer.material.color = this.groupColor.ToColor();
                }
            }
        }
    }

    void UpdateFollowQueue()
    {
        if (railMode && followTarget != null)
        {
            if (!leaderRoutes.ContainsKey(followTarget)) return;
            var route = leaderRoutes[followTarget];
            int targetIdx = route.Count - followStepDelay - 1;
            if (targetIdx > lastRailIndex && targetIdx >= 0)
            {
                Vector2Int targetPos = route[targetIdx];
                if (!isMoving) { StartCoroutine(MoveToCoroutine(targetPos)); lastRailIndex = targetIdx; }
            }
            return;
        }

        if (processingFollowQueue) return;
        if (followQueue.Count == 0) return;
        StartCoroutine(ProcessFollowQueue());
    }

    void UpdateCheckpointQueue()
    {
        if (processingCheckpointQueue) return;
        if (checkpointQueue.Count == 0) return;
        StartCoroutine(ProcessCheckpointQueue());
    }

    System.Collections.IEnumerator ProcessFollowQueue()
    {
        processingFollowQueue = true;
        while (followQueue.Count < Mathf.Max(1, followStepDelay)) yield return null;

        while (followQueue.Count > 0)
        {
            if (isMoving) { yield return null; continue; }
            Vector2Int target = followQueue.Dequeue();
            var cell = PassengerGrid.Instance.GetCell(target.x, target.y);
            if (cell == null) { continue; }
            yield return StartCoroutine(MoveToCoroutine(target));
        }
        processingFollowQueue = false;
    }

    System.Collections.IEnumerator ProcessCheckpointQueue()
    {
        processingCheckpointQueue = true;
        while (checkpointQueue.Count > 0)
        {
            if (isMoving) { yield return null; continue; }
            int stopIndex = checkpointQueue.Dequeue();
            if (PassengerGrid.Instance == null || PassengerGrid.Instance.gridData == null) continue;
            if (stopIndex < 0) continue;
            var stopWorldPos = StopManager.Instance.GetStopWorldPosition(stopIndex);
            var path = PassengerGrid.Instance.FindPathToTarget(gridPos, PassengerGrid.Instance.gridData.stopSlots[Mathf.Clamp(stopIndex,0,PassengerGrid.Instance.gridData.stopSlots.Count-1)], this);
            if (path != null && path.Count > 0)
            {
                StartCoroutine(ExecuteContinuousPath(path, stopIndex, stopWorldPos));
            }
            else
            {
                yield return new WaitForSeconds(0.15f);
            }
        }
        processingCheckpointQueue = false;
    }

    System.Collections.IEnumerator MoveToCoroutine(Vector2Int newGridPos)
    {
        if (PassengerGrid.Instance == null) yield break;
        var cell = PassengerGrid.Instance.GetCell(newGridPos.x, newGridPos.y);
        if (cell == null) yield break;
        if (!(cell.cellType == GridCellType.Walkable || cell.cellType == GridCellType.WaitingArea || cell.cellType == GridCellType.Stop)) yield break;

        Vector3 worldTarget = cell.cellTransform != null ? cell.cellTransform.position : PassengerGrid.Instance.GetWorldPosition(newGridPos);
        PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
        PassengerGrid.Instance.RegisterOccupant(newGridPos, this);
        isMoving = true;
        yield return StartCoroutine(MoveToWorld(worldTarget, newGridPos));
        gridPos = newGridPos;
        var arrivedCell = PassengerGrid.Instance.GetCell(gridPos.x, gridPos.y);
        if (arrivedCell != null && arrivedCell.cellType == GridCellType.Stop && arrivedCell.stopIndex >= 0)
        {
            BroadcastCheckpointToFollowers(arrivedCell.stopIndex);
        }
        isMoving = false;
    }

    void BroadcastCheckpointToFollowers(int stopIndex)
    {
        foreach (var g in allGroups)
        {
            if (g != null && g.followTarget == this) g.checkpointQueue.Enqueue(stopIndex);
        }
    }

    System.Collections.IEnumerator ExecuteContinuousPath(List<Vector2Int> fullPath, int stopIndex, Vector3 stopWorldPos, int ascendIndex = -1, bool fly = false)
    {
        // Check for Corner Exits (Shortcuts)
        // If the path touches the top-left (0, maxY) or top-right (maxX, maxY) corners, 
        // we force the grid movement to end there and fly directly to the stop.
        if (stopIndex != -1 && PassengerGrid.Instance != null && PassengerGrid.Instance.gridData != null)
        {
            int gridH = PassengerGrid.Instance.gridData.height;
            int gridW = PassengerGrid.Instance.gridData.width;
            int maxY = gridH - 1;
            
            for (int i = 0; i < fullPath.Count; i++)
            {
                Vector2Int pos = fullPath[i];
                // Check if this position is a top-left or top-right corner
                if (pos.y == maxY && (pos.x == 0 || pos.x == gridW - 1))
                {
                    // Found a corner exit point!
                    // If the path continues beyond this point, truncate it.
                    if (i < fullPath.Count - 1)
                    {
                        // Debug.Log($"[ExecuteContinuousPath] Shortcut detected! Truncated path at {pos}.");
                        fullPath.RemoveRange(i + 1, fullPath.Count - (i + 1));
                    }
                    break; 
                }
            }
        }

        isMoving = true;
        Vector2Int overallOrigin = gridPos;
        int pathIdx = 0;

        while (pathIdx < fullPath.Count)
        {
            int segmentEndIdx = -1;
            PassengerGroup obstacle = null;

            for (int i = pathIdx; i < fullPath.Count; i++)
            {
                var step = fullPath[i];
                var cell = PassengerGrid.Instance.GetCell(step.x, step.y);
                if (cell == null || cell.cellType == GridCellType.Blocked || cell.cellType == GridCellType.Empty)
                {
                    if (fromConveyor) { yield return StartCoroutine(ReturnToConveyor()); }
                    else { yield return StartCoroutine(GoHome()); }
                    isMoving = false;
                    yield break;
                }

                var occupant = PassengerGrid.Instance.GetOccupant(step);
                if (occupant != null && occupant != this)
                {
                    if (occupant.fromConveyor) { continue; }
                    if (ascendIndex >= 0 && i > ascendIndex)
                    {
                        var c = cell;
                        bool isJumpable = (c.cellType == GridCellType.Stop || c.cellType == GridCellType.Walkable);
                        if (isJumpable && !occupant.isMoving) continue;
                    }
                    segmentEndIdx = i;
                    obstacle = occupant;
                    break;
                }
            }

            List<Vector2Int> gridSegment;
            if (segmentEndIdx != -1) gridSegment = fullPath.GetRange(pathIdx, segmentEndIdx - pathIdx);
            else gridSegment = fullPath.GetRange(pathIdx, fullPath.Count - pathIdx);

            if (gridSegment.Count > 0)
            {
                List<Vector3> worldSegment = gridSegment.ConvertAll(p => PassengerGrid.Instance.GetWorldPosition(p));
                Vector2Int endOfSegmentPos = gridSegment[gridSegment.Count - 1];
                bool isFinalSegment = (segmentEndIdx == -1 && stopIndex != -1);

                PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
                PassengerGrid.Instance.RegisterOccupant(endOfSegmentPos, this);

                float duration = (worldSegment.Count * PassengerGrid.Instance.gridData.cellSize) / moveSpeed;

                var segmentLog = new List<string>();
                foreach(var pos in gridSegment) segmentLog.Add($"{pos}:{PassengerGrid.Instance.GetCell(pos.x, pos.y)?.cellType}");
                /* Debug.Log("[ContinuousPath] Segment: " + string.Join(" -> ", segmentLog.ToArray())); */
                /* Debug.Log($"[ContinuousPath] Moving along segment of {worldSegment.Count} world points."); */
                
                Transform transformToRotate = modelTransform != null ? modelTransform : transform;

                activeFlight = fly && isFinalSegment ? SleighFlight.Begin(modelTransform, stopWorldPos, worldSegment[worldSegment.Count-1], duration, moveSpeed) : null;
                if(fromConveyor) SleighHop.ReadLane(modelTransform,worldSegment);
                SleighSparkles.Track(modelTransform);
                var pathTween = transform.DOPath(worldSegment.ToArray(), duration, PathType.Linear).SetEase(Ease.InQuad);
                activeMovementTween = pathTween;
                activeTweenBaseSpeed = moveSpeed;
                activeMovementType = MovementType.Path;
                activeMovementPathPoints = worldSegment.ToArray();
                
                // Keep cell occupancy and tween timing on the root. Only the rig rounds corners.
                var rig = modelTransform ? modelTransform.GetComponentInChildren<ReindeerStride>() : null;
                Vector3 rest = rig ? rig.transform.localPosition : Vector3.zero;
                float reach = .44f / worldSegment.Count;
                pathTween.OnUpdate(() =>
                {
                    if (activeFlight != null) activeFlight.Travel(pathTween.ElapsedPercentage());
                    // InQuad distance, not elapsed time, locates the hitch on this linear path.
                    float t = pathTween.ElapsedPercentage();
                    float s = t * t;
                    float radius = Mathf.Min(reach, Mathf.Min(s, 1f - s));
                    if (radius < .00001f) return;
                    Vector3 rear = pathTween.PathGetPoint(s - radius);
                    Vector3 lead = pathTween.PathGetPoint(s + radius);
                    Vector3 tangent = Vector3.ProjectOnPlane(lead - rear, Vector3.up);
                    if (tangent.sqrMagnitude < .000001f) return;
                    transformToRotate.rotation = Quaternion.LookRotation(tangent);
                    if (rig && activeFlight == null)
                    {
                        Vector3 bend = (rear + lead - 2f * transform.position) * .25f;
                        bend.y = 0;
                        rig.transform.localPosition = rest + transformToRotate.InverseTransformVector(bend);
                        rig.Steer(Vector3.SignedAngle(tangent, lead - transform.position, Vector3.up));
                    }
                });
                pathTween.OnKill(() => {
                    if (rig && activeFlight == null) { rig.transform.localPosition = rest; rig.Steer(0); }
                });
                pathTween.OnComplete(() => {
                    if (activeMovementTween == pathTween) { activeMovementTween = null; activeMovementType = MovementType.None; activeMovementPathPoints = null; }
                });

                yield return pathTween.WaitForCompletion();
                
                gridPos = endOfSegmentPos;
                pathIdx += gridSegment.Count;

                if (isFinalSegment)
                {
                    // Move to the stop position
                    float finalMoveDuration = (Vector3.Distance(transform.position, stopWorldPos) / moveSpeed) * 0.5f;
                    if(activeFlight==null) SleighHop.Begin(modelTransform,true,stopWorldPos,finalMoveDuration+.295f);
                    Sequence finalMoveSequence = DOTween.Sequence();
                    Vector3 directionToStop = (stopWorldPos - transform.position).normalized;
                    directionToStop.y = 0;
                    Quaternion lookAtStopRotation = transform.rotation;
                    if (directionToStop != Vector3.zero)
                    {
                        lookAtStopRotation = Quaternion.LookRotation(directionToStop);
                    }
                    finalMoveSequence.Join(transform.DOMove(stopWorldPos, finalMoveDuration).SetEase(Ease.InQuad));
                    finalMoveSequence.Join(transformToRotate.DORotateQuaternion(lookAtStopRotation, finalMoveDuration * 0.8f).SetEase(Ease.InOutSine));
                    if (activeFlight != null) finalMoveSequence.OnUpdate(() => activeFlight?.Land(finalMoveSequence.ElapsedPercentage()));
                    yield return finalMoveSequence.WaitForCompletion();
                    EndFlight();

                    // Arrived at stop: Trigger checkpoint logic here
                    StopManager.Instance.ConfirmArrivalAtStop(stopIndex, this);

                    // Park the passenger
                    Quaternion finalParkingRotation = Quaternion.LookRotation(Vector3.right); // Changed to (1,0) direction
                    var parkingTween = transformToRotate.DORotateQuaternion(finalParkingRotation, 0.3f).SetEase(Ease.InOutSine);

                    parkingTween.OnComplete(() => {
                        PassengerGrid.Instance.UnregisterOccupant(endOfSegmentPos, this);
                        OnGroupDeparted?.Invoke(this);
                        isMoving = false;
                    });

                    yield return parkingTween.WaitForCompletion();
                    
                    yield break;
                }
            }

            if (obstacle != null)
            {
                var step = fullPath[segmentEndIdx];
                if (obstacle.isMoving)
                {
//                     Debug.LogWarning($"[ContinuousPath] Path at {step} is blocked by moving passenger '{obstacle.name}'. Waiting.");
                    yield return new WaitUntil(() => PassengerGrid.Instance.GetOccupant(step) != obstacle || !obstacle.isMoving);
                    continue;
                }
                var occupiedCell = PassengerGrid.Instance.GetCell(step.x, step.y);
                bool isJumpable = (occupiedCell.cellType == GridCellType.Stop || occupiedCell.cellType == GridCellType.Walkable);
                if (isJumpable)
                {
//                     Debug.LogWarning($"[ContinuousPath] Occupant '{obstacle.name}' is stationary on a jumpable tile. Waiting 0.5s.");
                    yield return new WaitForSeconds(0.5f);
                    if (PassengerGrid.Instance.GetOccupant(step) == obstacle)
                    {
//                         Debug.LogWarning($"[ContinuousPath] Occupant '{obstacle.name}' is still there. Aborting path.");
                        if(obstacle != null)
                        {
                            obstacle.Bump();
                        }
                        if (stopIndex != -1) StopManager.Instance.CancelReservation(stopIndex, this);
                        if (fromConveyor) { yield return StartCoroutine(ReturnToConveyor()); }
                        else { yield return StartCoroutine(GoHome()); }
                        isMoving = false;
                        yield break;
                    }
                    continue;
                }
//                 Debug.LogWarning($"[ContinuousPath] Path at {step} is blocked by non-jumpable obstacle '{obstacle.name}'. Returning to origin.");
                if(obstacle != null)
                { 
                    if(SoundManager.instance)SoundManager.instance.AntlerBump();
                    obstacle.Bump();
                    if (GameManager.Instance != null && GameManager.Instance.CurrentInvoice != null)
                        {
                            GameManager.Instance.CurrentInvoice.OnCrashOccurred();
//                             Debug.LogWarning($"<color=red>CRASH!</color> {name} collided with {obstacle.name}");
                            
                            if (UIManager.Instance != null)
                            {
                                UIManager.Instance.ShowFloatingText("Oops!", transform.position);
                            }
                        }
                }
                if (stopIndex != -1) StopManager.Instance.CancelReservation(stopIndex, this);
                if (fromConveyor) { yield return StartCoroutine(ReturnToConveyor()); }
                else { yield return StartCoroutine(GoHome()); }
                isMoving = false;
                yield break;
            }
        }
        
        isMoving = false;
    }

    System.Collections.IEnumerator GoHome()
    {
        settling=true; StopBump();
        Vector2Int targetPos = homeGridPos;
        if (OriginUnderpass != null)
        {
            targetPos = OriginUnderpass.GetWaitingSpotGridPosition();
        }

        /* Debug.Log($"[GoHome] {name} returning to homeGridPos: {targetPos}"); */
        isMoving = true;
        yield return StartCoroutine(MoveToCoroutine(targetPos));
        Vector3 finalDirVector = new Vector3(moveDirection.x, 0, moveDirection.y);
        Quaternion finalRotation = transform.rotation;
        if (finalDirVector != Vector3.zero)
        {
            var rot = Quaternion.LookRotation(finalDirVector);
            finalRotation = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
        }

        float settleDuration = 0.5f;
        Transform transformToRotate = modelTransform != null ? modelTransform : transform;
        
        yield return transformToRotate.DORotateQuaternion(finalRotation, settleDuration)
            .SetEase(Ease.InOutSine)
            .WaitForCompletion();

        transformToRotate.rotation = finalRotation;
        var homeCell=PassengerGrid.Instance.GetCell(targetPos.x,targetPos.y);
        if(gridPos==targetPos && homeCell!=null)
            transform.position=homeCell.cellTransform ? homeCell.cellTransform.position : PassengerGrid.Instance.GetWorldPosition(targetPos);
        settling=false;
        isMoving = false;
    }

    System.Collections.IEnumerator ReturnToConveyor()
    {
        isMoving = true;
        // Unregister from the grid
        if (PassengerGrid.Instance != null)
        {
            PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
        }

        // Tell the manager to put us back on the belt
        if (ConveyorManager.Instance != null)
        {
            ConveyorManager.Instance.ReturnPassengerToBelt(this);
        }
        
        // Wait a frame to ensure managers can process
        yield return null; 
        
        isMoving = false;
    }

    System.Collections.IEnumerator JumpToCoroutine(Vector2Int landingGridPos)
    {
        if (PassengerGrid.Instance == null) yield break;
        var landCell = PassengerGrid.Instance.GetCell(landingGridPos.x, landingGridPos.y);
        if (landCell == null) yield break;
        PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
        PassengerGrid.Instance.RegisterOccupant(landingGridPos, this);

        Vector3 landWorld = landCell.cellTransform != null ? landCell.cellTransform.position : PassengerGrid.Instance.GetWorldPosition(landingGridPos);
        float jumpPower = 1f;
        float duration = 0.45f;
        Vector3 target = new Vector3(landWorld.x, transform.position.y, landWorld.z);
    Tween t = transform.DOJump(target, jumpPower, 1, duration).SetEase(Ease.OutQuad);
    activeMovementTween = t;
    activeTweenBaseSpeed = moveSpeed;
    activeMovementType = MovementType.Jump;
    activeMovementTarget = target;
    t.OnComplete(() => { if (activeMovementTween == t) { activeMovementTween = null; activeMovementType = MovementType.None; } });
    yield return t.WaitForCompletion();
        gridPos = landingGridPos;
    }

    System.Collections.IEnumerator BounceVisual()
    {
        if(Moving)yield break;
        settling=true;
        Vector3 original = transform.position;
        Vector3 back = original - new Vector3(moveDirection.x * 0.2f, 0, moveDirection.y * 0.2f);
        float t = 0f;
        while (t < 0.1f) { transform.position = Vector3.Lerp(original, back, t / 0.1f); t += Time.deltaTime; yield return null; }
        t = 0f;
        while (t < 0.1f) { transform.position = Vector3.Lerp(back, original, t / 0.1f); t += Time.deltaTime; yield return null; }
        transform.position = original;
        settling=false;
    }

    System.Collections.IEnumerator MoveToWorld(Vector3 target, Vector2Int finalGridPos)
    {
        Vector3 startPos = transform.position;
        Vector3 direction = target - startPos;
        direction.y = 0;

        Quaternion targetRotation = transform.rotation;
        if (direction.sqrMagnitude > 0.01f)
        {
            var rot = Quaternion.LookRotation(direction);
            targetRotation = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
        }

        float moveDuration = Vector3.Distance(startPos, target) / moveSpeed;
        float rotationDuration = moveDuration * 0.8f;

        Transform transformToRotate = modelTransform != null ? modelTransform : transform;

        Sequence sequence = DOTween.Sequence();
        
        sequence.Join(transformToRotate.DORotateQuaternion(targetRotation, rotationDuration).SetEase(Ease.OutQuad));
        sequence.Join(transform.DOMove(target, moveDuration).SetEase(Ease.InOutSine));

    activeMovementTween = sequence;
    activeTweenBaseSpeed = moveSpeed;
    activeMovementType = MovementType.Move;
    activeMovementTarget = target;
    sequence.OnComplete(() => { if (activeMovementTween == sequence) { activeMovementTween = null; activeMovementType = MovementType.None; } });

        yield return sequence.WaitForCompletion();
    }

    public void SetMoveSpeed(float newSpeed)
    {
        if (newSpeed <= 0f) return;
        float old = moveSpeed;
        moveSpeed = newSpeed;

        if (activeMovementTween != null && activeMovementTween.IsActive() && activeMovementTween.active)
        {
            try { activeMovementTween.Kill(); } catch { }

            if (activeMovementType == MovementType.Move)
            {
                Vector3 currPos = transform.position;
                float remaining = Vector3.Distance(currPos, activeMovementTarget);
                if (remaining > 0.001f)
                {
                    float newDur = remaining / moveSpeed;
                    Sequence seq = DOTween.Sequence();
                    Transform transformToRotate = modelTransform != null ? modelTransform : transform;
                    Quaternion rot = transformToRotate.rotation; 
                    seq.Join(transform.DOMove(activeMovementTarget, newDur).SetEase(Ease.InOutSine));
                    activeMovementTween = seq;
                    activeTweenBaseSpeed = moveSpeed;
                    activeMovementType = MovementType.Move;
                    seq.OnComplete(() => { if (activeMovementTween == seq) { activeMovementTween = null; activeMovementType = MovementType.None; } });
                }
                else { activeMovementTween = null; activeMovementType = MovementType.None; }
            }
            else if (activeMovementType == MovementType.Path && activeMovementPathPoints != null && activeMovementPathPoints.Length > 0)
            {
                Vector3 currPos = transform.position;
                int startIdx = 0;
                float bestDist = float.MaxValue;
                for (int i = 0; i < activeMovementPathPoints.Length; i++)
                {
                    float d = Vector3.Distance(currPos, activeMovementPathPoints[i]);
                    if (d < bestDist) { bestDist = d; startIdx = i; }
                }
                List<Vector3> remaining = new List<Vector3>();
                for (int i = startIdx; i < activeMovementPathPoints.Length; i++) remaining.Add(activeMovementPathPoints[i]);
                if (remaining.Count > 0)
                {
                    float totalDist = 0f;
                    Vector3 prev = currPos;
                    foreach (var p in remaining) { totalDist += Vector3.Distance(prev, p); prev = p; }
                    float newDur = totalDist / moveSpeed;
                    var pathTween = transform.DOPath(remaining.ToArray(), newDur, PathType.CatmullRom).SetEase(Ease.InOutSine);
                    activeMovementTween = pathTween;
                    activeTweenBaseSpeed = moveSpeed;
                    activeMovementPathPoints = remaining.ToArray();
                    activeMovementType = MovementType.Path;
                    pathTween.OnComplete(() => { if (activeMovementTween == pathTween) { activeMovementTween = null; activeMovementType = MovementType.None; activeMovementPathPoints = null; } });
                }
                else { activeMovementTween = null; activeMovementType = MovementType.None; }
            }
            else if (activeMovementType == MovementType.Jump)
            {
                Vector3 currPos = transform.position;
                float remaining = Vector3.Distance(currPos, activeMovementTarget);
                if (remaining > 0.001f)
                {
                    float estDur = remaining / moveSpeed;
                    var t = transform.DOMove(activeMovementTarget, estDur).SetEase(Ease.OutQuad);
                    activeMovementTween = t;
                    activeTweenBaseSpeed = moveSpeed;
                    activeMovementType = MovementType.Move;
                    t.OnComplete(() => { if (activeMovementTween == t) { activeMovementTween = null; activeMovementType = MovementType.None; } });
                }
                else { activeMovementTween = null; activeMovementType = MovementType.None; }
            }
            else { activeMovementTween = null; activeMovementType = MovementType.None; }
        }
    }

    public void DoubleMoveSpeed()
    {
        SetMoveSpeed(moveSpeed * 2f);
    }

    public void ReturnToOrigin()
    {
        /* Debug.Log($"[PassengerGroup] {name} is being recalled to origin."); */

        // Stop any current movement to avoid conflicts
        if (isMoving && activeMovementTween != null && activeMovementTween.IsActive())
        {
            activeMovementTween.Kill();
        }
        EndFlight();
        StopAllCoroutines(); // Resets all movement logic
        isMoving = false;

        // Free up the stop this passenger might be on
        if (StopManager.Instance != null)
        {
            StopManager.Instance.EvictPassenger(this);
        }

        // Pathfind back to the start
        StartCoroutine(ReturnToOriginCoroutine());
    }

    private System.Collections.IEnumerator ReturnToOriginCoroutine()
    {
        // Convert originalPosition (Vector3) to originalGridPos (Vector2Int)
        if (PassengerGrid.Instance == null || PassengerGrid.Instance.gridData == null)
        {
            Debug.LogError($"[ReturnToOrigin] Grid or GridData is null for {name}. Cannot pathfind.");
            yield break;
        }
        var gd = PassengerGrid.Instance.gridData;
        Vector3 relative = originalPosition - PassengerGrid.Instance.transform.position - gd.worldOffset;
        int gx = Mathf.RoundToInt(relative.x / gd.cellSize);
        int gy = Mathf.RoundToInt(relative.z / gd.cellSize);
        Vector2Int originGridPos = new Vector2Int(gx, gy);

        // Find a path from the current grid position to the origin
        List<Vector2Int> path = PassengerGrid.Instance.FindPathToTarget(gridPos, originGridPos, this, new List<GridCellType> { GridCellType.Walkable, GridCellType.WaitingArea, GridCellType.Stop });

        if (path != null && path.Count > 0)
        {
            // Use the existing path execution logic, but tell it we are not ending at a stop.
            yield return StartCoroutine(ExecuteContinuousPath(path, -1, Vector3.zero));

            // Add the final rotation animation from the GoHome coroutine
            Vector3 finalDirVector = new Vector3(moveDirection.x, 0, moveDirection.y);
            Quaternion finalRotation = transform.rotation;
            if (finalDirVector != Vector3.zero)
            {
                var rot = Quaternion.LookRotation(finalDirVector);
                finalRotation = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
            }

            float settleDuration = 0.5f;
            Transform transformToRotate = modelTransform != null ? modelTransform : transform;
            
            yield return transformToRotate.DORotateQuaternion(finalRotation, settleDuration)
                .SetEase(Ease.InOutSine)
                .WaitForCompletion();

            transformToRotate.rotation = finalRotation;

            /* Debug.Log($"[PassengerGroup] {name} has successfully returned to its origin point and reoriented."); */
        }
        else
        {
            // If no path, teleport and also apply the final rotation.
//             Debug.LogWarning($"[ReturnToOrigin] No path found for {name} to return home from {gridPos} to {originGridPos}. Teleporting as fallback.");
            transform.position = originalPosition;
            PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
            gridPos = originGridPos;
            PassengerGrid.Instance.RegisterOccupant(gridPos, this);

            Vector3 finalDirVector = new Vector3(moveDirection.x, 0, moveDirection.y);
            Quaternion finalRotation = transform.rotation;
            if (finalDirVector != Vector3.zero)
            {
                var rot = Quaternion.LookRotation(finalDirVector);
                finalRotation = Quaternion.Euler(0f, rot.eulerAngles.y, 0f);
            }
            Transform transformToRotate = modelTransform != null ? modelTransform : transform;
            transformToRotate.rotation = finalRotation;
        }
    }

    private void LogPathNotFound()
    {
        /* Debug.Log("Yol bulunamadÄ±"); */
        // We can add a visual feedback for the player here later.
    }

    public void PlayDepartureAnimation()
    {
        // This is a "show" animation. The passenger is already considered "gone" by the game logic.
        // Unregister from the grid so it doesn't block pathfinding during its departure.
        if (PassengerGrid.Instance != null)
        {
            PassengerGrid.Instance.UnregisterOccupant(gridPos, this);
        }
        // Disable its collider to prevent any further interaction.
        var col = GetComponent<Collider>();
        if(col != null) col.enabled = false;

        Sequence departureSequence = DOTween.Sequence().SetLink(gameObject);


        // 1. Wait for 0.5 seconds.
        departureSequence.AppendInterval(0.5f);

        // 2. Animate departure with a smooth curve
        Vector3 startPos = transform.position;
        // Intermediate point to define the curve: 1 unit down (Z) and 1 unit right (X)
        Vector3 curvePoint = new Vector3(startPos.x + 1f, startPos.y, startPos.z - 1f);
        // Final point off-screen
        Vector3 finalPos = new Vector3(10f, startPos.y, startPos.z - 1f);

        Vector3[] path = { curvePoint, finalPos };

        // Append the path animation. The total duration can be adjusted.
        // We'll use a consistent ease for the whole path. Ease.InOutSine gives a nice feel.
        departureSequence.Append(transform.DOPath(path, 1.8f, PathType.CatmullRom).SetEase(Ease.InOutSine));

        // 3. Deactivate on complete.
        WinterModels.TakeOff(this,departureSequence);
        departureSequence.OnComplete(() => {
            gameObject.SetActive(false);
        });
    }

    private void TryMoveToWaitingArea()
    {
        if (StopManager.Instance != null && !StopManager.Instance.HasAvailableStops())
        {
//             Debug.LogWarning($"[{name}] Cannot move from conveyor: All stops are full or reserved.");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowFloatingText("All Stops Full", transform.position);
            }
            return;
        }

//         Debug.LogWarning($"[{name}] Attempting to move from conveyor to waiting area.");
        if (isMoving) 
        {
//             Debug.LogWarning($"[{name}] Aborting move: Already moving.");
            return;
        }
        if (PassengerGrid.Instance == null || PassengerGrid.Instance.gridData == null) 
        {
            Debug.LogError($"[{name}] Aborting move: PassengerGrid or its data is null.");
            LogPathNotFound();
            return;
        }

        // Phase 1: Find the single, absolute closest y=1 WaitingArea cell
        GridCell closestCell = null;
        float minDistance = float.MaxValue;
        foreach (var cell in PassengerGrid.Instance.gridData.cells)
        {
            if (cell.position.y == 1 && cell.cellType == GridCellType.WaitingArea)
            {
                float distance = Vector3.Distance(transform.position, PassengerGrid.Instance.GetWorldPosition(cell.position));
                if (distance < minDistance)
                {
                    minDistance = distance;
                    closestCell = cell;
                }
            }
        }

        // Phase 2: Check only that cell
        if (closestCell == null)
        {
            Debug.LogError($"[{name}] Failed to find any waiting area cell at y=1.");
            LogPathNotFound();
            return;
        }

        if (PassengerGrid.Instance.IsOccupied(closestCell.position))
        {
//             Debug.LogWarning($"[{name}] Aborting move: The closest waiting area cell {closestCell.position} is occupied by another group.");
            if (UIManager.Instance != null)
            {
                UIManager.Instance.ShowFloatingText("Path blocked!", transform.position);
            }
            if (modelTransform != null) modelTransform.DOShakePosition(0.3f, 0.15f);
            return;
        }


        // Physics-based pre-check: Use BoxCast to detect obstacles in the exit path
        
        // X-axis boundary check: Only process if within grid columns 1-5 (with 1.0 padding)
        float cellSize = PassengerGrid.Instance.gridData.cellSize;
        Vector3 grid1WorldPos = PassengerGrid.Instance.GetWorldPosition(new Vector2Int(1, 0));
        Vector3 grid5WorldPos = PassengerGrid.Instance.GetWorldPosition(new Vector2Int(5, 0));
        
        float minX = grid1WorldPos.x - 1.0f;
        float maxX = grid5WorldPos.x + 1.0f;
        float currentX = transform.position.x;
        
        if (currentX < minX || currentX > maxX)
        {
            /* Debug.LogWarning($"[{name}] Outside valid X range ({minX} to {maxX}). Current X: {currentX}"); */
            return;
        }
        
        // Calculate the cast parameters
        Vector3 startPos = transform.position;
        Vector3 direction = Vector3.forward; // +Z direction (assuming grid layout)
        
        // Calculate max distance based on grid height
        int gridHeight = PassengerGrid.Instance.gridData.height;
        float maxDistance = (gridHeight - closestCell.position.y) * cellSize;
        
        // BoxCast dimensions (adjust to match vehicle size)
        Vector3 boxHalfExtents = new Vector3(0.4f, 0.5f, 0.4f);
        
        // Visualize the BoxCast in Scene view
        Debug.DrawRay(startPos, direction * maxDistance, Color.red, 2f);
        Debug.DrawRay(startPos + new Vector3(boxHalfExtents.x, 0, 0), direction * maxDistance, Color.yellow, 2f);
        Debug.DrawRay(startPos - new Vector3(boxHalfExtents.x, 0, 0), direction * maxDistance, Color.yellow, 2f);
        Debug.DrawRay(startPos + new Vector3(0, boxHalfExtents.y, 0), direction * maxDistance, Color.green, 2f);
        Debug.DrawRay(startPos - new Vector3(0, boxHalfExtents.y, 0), direction * maxDistance, Color.green, 2f);
        
        // Perform the BoxCast
        // The belt moves transforms in Update. Query this frame's colliders, not the previous physics step.
        Physics.SyncTransforms();
        RaycastHit[] hits = Physics.BoxCastAll(startPos, boxHalfExtents, direction, Quaternion.identity, maxDistance);
        
        // Check if we hit any PassengerGroup obstacles
        foreach (var hit in hits)
        {
            if (hit.collider != null)
            {
                PassengerGroup obstacle = hit.collider.GetComponent<PassengerGroup>();
                if (obstacle != null && obstacle != this)
                {
//                     Debug.LogWarning($"[{name}] Aborting move from conveyor: Path is blocked by '{obstacle.name}' at distance {hit.distance}.");
                    if (UIManager.Instance != null)
                    {
                        UIManager.Instance.ShowFloatingText("Path blocked!", transform.position);
                    }
                    if (modelTransform != null) modelTransform.DOShakePosition(0.3f, 0.15f);
                    return;
                }
            }
        }



//         Debug.LogWarning($"[{name}] Closest waiting area cell {closestCell.position} is free. Teleporting and starting pathfind.");

        // Step 3: Teleport to the candidate cell and remove from conveyor
        gridPos = closestCell.position;
        SleighHop.Begin(modelTransform,false,PassengerGrid.Instance.GetWorldPosition(gridPos),.30f);
        SleighSparkles.Track(modelTransform);
        transform.position = PassengerGrid.Instance.GetWorldPosition(gridPos);
        PassengerGrid.Instance.RegisterOccupant(gridPos, this);
        if (ConveyorManager.Instance != null)
        {
            ConveyorManager.Instance.RemovePassenger(this);
        }
        onConveyorBelt = false;

        // Step 4: Use the same logic as grid-based passengers (AttemptPathfinding)
        AttemptPathfinding(gridPos, new List<Vector2Int>());
    }
}
