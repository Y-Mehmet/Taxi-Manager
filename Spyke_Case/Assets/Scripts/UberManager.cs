using UnityEngine;
using System;
using System.Collections;
using System.Collections.Generic;
using DG.Tweening;

/// <summary>
/// YolculuÄŸunu tamamlayan vagonlarÄ±, sÄ±ralÄ± bir havuz sistemiyle yÃ¶netir.
/// Her vagon iÃ§in bir Uber gÃ¶nderir ve Uber'ler arasÄ±nda dÃ¶ngÃ¼sel bir animasyon mantÄ±ÄŸÄ± uygular.
/// </summary>
public class UberManager : MonoBehaviour
{
    public static UberManager Instance { get; private set; }

    [Header("Uber Pool Settings")]
    [Tooltip("Sahneye spawn edilecek Uber arabasÄ± prefabÄ±.")]
    public GameObject uberPrefab;
    [Tooltip("Havuzdaki toplam Uber sayÄ±sÄ±. Bu sistem 3 iÃ§in tasarlanmÄ±ÅŸtÄ±r.")]
    public int poolSize = 3;
    [Tooltip("Uber'lerin oyun baÅŸÄ±nda duracaÄŸÄ± park noktalarÄ± (SÄ±rayla atanmalÄ±: 1, 2, 3).")]
    public List<Transform> parkingSpots;
    [Tooltip("SÄ±radaki Uber'in gelip bekleyeceÄŸi nokta.")]
    public Transform waitingPoint;

    [Header("Gameplay")]
    [Tooltip("Bu sayÄ±ya ulaÅŸÄ±ldÄ±ÄŸÄ±nda oyun biter.")]
    public int maxUberCount = 10;
    public int UberCount { get; private set; } = 1;

    [Header("Animation Settings")]
    [SerializeField] private float targetZOffset = 10f;
    [SerializeField] private float animationDuration = 2.5f;
    [SerializeField] private Ease animationEase = Ease.InQuad;

    private Queue<MetroWagon> wagonQueue = new Queue<MetroWagon>();
    private LinkedList<GameObject> uberPool = new LinkedList<GameObject>();
    private bool isSequenceRunning = false;
    private RejectGate gate;

    public static event Action<int> OnUberCountChanged;
    public static event Action OnGameOver;

    void Awake()
    {
        if (Instance == null) Instance = this;
        else Destroy(gameObject);
    }

    // One shield per rescue stage. Misses reset only an unfinished streak.
    public static int TargetFor(int level)
    {
        if (level < 10 || level > 100 || level % 10 != 0) return 0;
        return level <= 30 ? 3 : level <= 70 ? 4 : 5;
    }
    public int RescueTarget { get; private set; }
    public int RescueStreak { get; private set; }
    public bool ShieldReady => RescueTarget > 0 && RescueStreak >= RescueTarget && !ShieldUsed;
    public bool ShieldUsed { get; private set; }
    public int MissedGifts { get; private set; }

    public void RecordFullSleigh()
    {
        if (RescueTarget > 0 && RescueStreak < RescueTarget) RescueStreak++;
    }

    void RecordMiss()
    {
        MissedGifts++;
        var invoice=GameManager.Instance ? GameManager.Instance.CurrentInvoice : null;
        if(invoice!=null && invoice.startShield){invoice.startShield=false;return;}
        if (ShieldReady)
        {
            ShieldUsed = true;
            return;
        }
        if (!ShieldUsed) RescueStreak = 0;
        UberCount++;
        OnUberCountChanged?.Invoke(UberCount);
        if (GameManager.Instance != null && GameManager.Instance.CurrentInvoice != null)
            GameManager.Instance.CurrentInvoice.OnUberPickup();
    }

    void Start()
    {
        int level = ResourceManager.Instance ? ResourceManager.Instance.CurrentLevel + 1 : 0;
        RescueTarget = TargetFor(level);

        if (uberPrefab == null || waitingPoint == null || poolSize < 3 || parkingSpots == null || parkingSpots.Count < poolSize || parkingSpots.Exists(spot => !spot))
        {
            Debug.LogError("UberManager is not configured correctly! Assign Uber Prefab, Waiting Point, and all Parking Spots.");
            this.enabled = false;
            return;
        }

        // Uber havuzunu oluÅŸtur ve park noktalarÄ±na yerleÅŸtir.
        for (int i = 0; i < poolSize; i++)
        {
            GameObject uber = Instantiate(uberPrefab, parkingSpots[i].position, parkingSpots[i].rotation, this.transform);
            WinterModels.Rival(uber);
            uberPool.AddLast(uber);
        }

        // BaÅŸlangÄ±Ã§ durumu: 1. ve 2. aktif, 3. pasif.
        if(gameObject.scene.name=="AllLevel" && FactoryArt.FinishMaterial())gate=new RejectGate(waitingPoint);
        var first = uberPool.First;
        var second = first.Next;
        var third = second.Next;
        
        first.Value.SetActive(true);
        second.Value.SetActive(true);
        third.Value.SetActive(false);

        // Ä°lk Uber'i bekleme noktasÄ±na taÅŸÄ±.
        first.Value.transform.DOMove(waitingPoint.position, 1.5f).SetEase(Ease.OutQuad);
        if (wagonQueue.Count > 0 && !isSequenceRunning) StartCoroutine(ProcessUberSequence());
    }

    public void ProcessFinishedWagon(MetroWagon wagon)
    {
        if (!isActiveAndEnabled || wagon == null || wagonQueue.Contains(wagon)) return;
        // A wagon may finish before Start populates the pool.

        /* Debug.Log($"<color=magenta>UBER:</color> Wagon '{wagon.name}' requested an Uber and is now in queue."); */
        SoundManager.instance.PlaySfx(SoundType.Slurp);
        wagonQueue.Enqueue(wagon);

        if (!isSequenceRunning && uberPool.Count >= 3)
        {
            StartCoroutine(ProcessUberSequence());
        }
    }

    private IEnumerator ProcessUberSequence()
    {
        isSequenceRunning = true;

        while (wagonQueue.Count > 0)
        {
            // Kuyruktan bir sonraki vagonu al
            MetroWagon wagonToCollect = wagonQueue.Dequeue();
            if (wagonToCollect == null) continue;

            RecordMiss();

            bool isLastMission = UberCount >= maxUberCount;

            // GÃ¶revdeki Uber'i ve sÄ±radakini (varsa) al
            GameObject uber1_mission = uberPool.First.Value;
            GameObject uber2_waiting = isLastMission ? null : uberPool.First.Next.Value;

            // Trenin kendini ayarlamasÄ± iÃ§in vagonun kaldÄ±rÄ±ldÄ±ÄŸÄ±nÄ± bildir
            if (WagonManager.Instance != null)
            {
                WagonManager.Instance.DeregisterWagon(wagonToCollect);
                WagonManager.Instance.TriggerWagonRemovalEvent(wagonToCollect, wagonToCollect.transform);
            }

            // Vagonu deaktif et
            // wagonToCollect.gameObject.SetActive(false); // Replaced with animation

            // STOP METRO WAGONS
            if (MetroManager.Instance != null)
            {
                MetroManager.Instance.PauseAllWagons();
                MetroManager.StopMovement();
            }

            // Animate the wagon moving to the Uber, then deactivate it.
            Transform wagonTransform = wagonToCollect.transform;
            Transform uberTransform = uber1_mission.transform;

            // Unparent the wagon so it can move freely in world space
            wagonTransform.SetParent(null); 

            Sequence collectSequence = DOTween.Sequence().SetLink(gameObject);
            collectSequence.Append(wagonTransform.DOMove(uberTransform.position, 0.5f).SetEase(Ease.InQuad));
            collectSequence.Join(wagonTransform.DOScale(Vector3.zero, 0.5f).SetEase(Ease.InQuad));
            collectSequence.OnComplete(() => {
                wagonToCollect.gameObject.SetActive(false);
            });

            // Wait for the animation to complete before continuing the Uber sequence
            yield return collectSequence.WaitForCompletion();

            // RESUME METRO WAGONS
            if (!isLastMission && MetroManager.Instance != null)
            {
                MetroManager.Instance.ResumeAllWagons();
                MetroManager.StartMovement();
            }

            // AnimasyonlarÄ± oluÅŸtur
            Sequence sequence = DOTween.Sequence().SetLink(gameObject);
            Vector3 uber1_startPos = uber1_mission.transform.position;
            Vector3 targetPos1 = new Vector3(uber1_startPos.x, uber1_startPos.y, uber1_startPos.z + targetZOffset);
            sequence.Append(uber1_mission.transform.DOMove(targetPos1, animationDuration).SetEase(animationEase));

            if (uber2_waiting != null)
            {
                // NORMAL GÃ–REV: SÄ±radaki Uber'i bekleme noktasÄ±na getir.
                sequence.Join(uber2_waiting.transform.DOMove(waitingPoint.position, animationDuration).SetEase(Ease.InOutSine));
            }
            else
            {
                // SON GÃ–REV: DiÄŸer tÃ¼m Uber'leri deaktif et.
                if(uberPool.First.Next != null) uberPool.First.Next.Value.SetActive(false);
                if(uberPool.Last != null) uberPool.Last.Value.SetActive(false);
            }

            // Animasyonun bitmesini bekle
            gate?.Dispatch(uber1_mission.transform,wagonToCollect.wagonColor,sequence);
            yield return sequence.WaitForCompletion();

            // --- Animasyon SonrasÄ± MantÄ±k ---
            uber1_mission.SetActive(false); // GÃ¶revdeki Uber her zaman pasif olur

            var bill=GameManager.Instance ? GameManager.Instance.CurrentInvoice : null;
            if(isLastMission && bill!=null && !bill.offered && WagonManager.Instance.GetActiveWagons().Count>0){
                var hud=GameObject.Find("PauseBtn");
                if(hud && (NorthPole.Gold>=400 || SnowShop.Available("continue"))){
                    bill.offered=true;
                    float scale=Time.timeScale;Time.timeScale=0;
                    bool? accept=null;
                    SnowShop.ContinueOffer(hud.transform,ok=>accept=ok);
                    yield return new WaitUntil(()=>accept.HasValue);
                    Time.timeScale=scale;
                    if(accept==true){
                        bill.continued=true;
                        if(MetroManager.Instance != null){MetroManager.Instance.ResumeAllWagons(); MetroManager.StartMovement();}
                        UberCount=Mathf.Max(1,UberCount-3);
                        OnUberCountChanged?.Invoke(UberCount);
                        isLastMission=false;
                        var next=uberPool.First.Next.Value;
                        next.transform.position=waitingPoint.position;
                        next.SetActive(true);
                    }
                }
            }
            if (isLastMission)
            {
                // SON GÃ–REV TAMAMLANDI: Oyunu bitir.
                OnGameOver?.Invoke();
                Debug.Log("GAME OVER: Last Uber has completed its mission!");
                isSequenceRunning = false;
                yield break; // Coroutine'i tamamen sonlandÄ±r.
            }
            else
            {
                // NORMAL GÃ–REV: Uber havuzunu bir sonraki tura hazÄ±rla.
                uberPool.RemoveFirst();
                uberPool.AddLast(uber1_mission);
                uber1_mission.transform.position = parkingSpots[parkingSpots.Count - 1].position;
                uberPool.First.Next.Value.SetActive(true);
            }
        }

        isSequenceRunning = false;
    }
}
