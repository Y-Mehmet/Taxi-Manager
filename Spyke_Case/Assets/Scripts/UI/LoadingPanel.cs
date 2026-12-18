using UnityEngine;
using UnityEngine.UI;

using System.Collections;
using System.Collections.Generic;
using UnityEngine.SceneManagement;

public class LoadingPanel : MonoBehaviour
{
    public static LoadingPanel Instance { get; private set; }
    
    [Header("UI References")]
    [SerializeField] private GameObject panelContainer; // The visible panel
    private Text tipText, loadingText;
    private readonly List<string> gameTips = new List<string>()
    {
        "Match the sleigh to the gifts on the belt.",
        "Check the arrows before you send a sleigh.",
        "Leave a bay free for the next gift color.",
        "Replay a level to earn more stars."
    };
    [Header("Loading Configuration")]
    [SerializeField] private float loadingDuration = 5f;
    
    private void Awake()
    {
        // Singleton pattern with DontDestroyOnLoad
        if (Instance == null)
        {
            Instance = this;
            DontDestroyOnLoad(gameObject);
        }
        else
        {
            Destroy(gameObject);
            return;
        }
        
        // Hide panel initially
        if (panelContainer != null)
        {
            panelContainer.SetActive(false);
        }
    }
    
    private void OnEnable()
    {
        // Subscribe to scene loaded event
        UnityEngine.SceneManagement.SceneManager.sceneLoaded += OnSceneLoaded;
    }
    
    private void OnDisable()
    {
        // Unsubscribe from scene loaded event
        UnityEngine.SceneManagement.SceneManager.sceneLoaded -= OnSceneLoaded;
    }
    
    private bool isFirstLoad = true;
    
    private void OnSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        // Skip the first scene load (game opening)
        if (isFirstLoad)
        {
            isFirstLoad = false;
            return;
        }
        
        // Only show for AllLevel scene (build index 2) or ability tutorial scene (build index 3)
        if (scene.buildIndex == 2)
        {
            ShowLoadingScreen();
        }

    }
    
    /// <summary>
    /// Shows the loading screen with a random tip
    /// </summary>
    public void ShowLoadingScreen()
    {
        // Show random tip
        if (panelContainer != null)
        {
            if (!tipText)
            {
                var canvas = (RectTransform)panelContainer.GetComponentInParent<Canvas>(true).rootCanvas.transform;
                var area = YuleUI.ScreenArt(canvas,"Workshop loading");
                panelContainer = area.parent.gameObject;
                YuleUI.Brand(area);
                var panel = YuleUI.Pic(area,"Night",0,-387,631,193);
                loadingText = YuleUI.Label(panel.transform,"Loading",0,47,40,540);
                tipText = YuleUI.Label(panel.transform,"",0,-23,30,536);
            }
            panelContainer.SetActive(true);
        }
        
        // Reset tap state
        if (tipText != null && gameTips.Count > 0)
        {
            int randomIndex = Random.Range(0, gameTips.Count);
            tipText.text = gameTips[randomIndex];
        }
        
        // Show panel
        waitingForTap = false;
        
        // Pause the game while loading
        Time.timeScale = 0f;
        if (InputManager.Instance != null)
        {
            InputManager.Instance.DisableInput();
        }
        
        // Start countdown then wait for tap
        StartCoroutine(LoadingSequence());
    }
    
    private bool waitingForTap = false;
    
    private IEnumerator LoadingSequence()
    {
        float elapsed = 0f;
        
        // Phase 1: Loading countdown (5 seconds) - using unscaled time since timeScale is 0
        while (elapsed < loadingDuration)
        {
            elapsed += Time.unscaledDeltaTime;
            
            // Update loading text with animation
            if (loadingText != null)
            {
                int dotCount = Mathf.FloorToInt(elapsed * 2f) % 4;
                loadingText.text = "Loading" + new string('.', dotCount);
            }
            
            yield return null;
        }
        
        // Phase 2: Hide loading panel and show floating text
        if (panelContainer != null)
        {
            panelContainer.SetActive(false);
        }
        
        // Show "Tap to start" as floating text in level (at screen center)
        if (UIManager.Instance != null)
        {
            Vector3 screenCenter = Camera.main.ViewportToWorldPoint(new Vector3(0.5f, 0.5f, 10f));
            UIManager.Instance.ShowFloatingText("Tap to start", screenCenter);
        }
        
        waitingForTap = true;
        
        // Wait until player taps
        while (waitingForTap)
        {
            yield return null;
        }
        
        // Resume the game
        Time.timeScale = 1f;
        if (InputManager.Instance != null)
        {
            InputManager.Instance.EnableInput();
        }
    }

    
    private void Update()
    {
        // Check for tap input when waiting
        if (waitingForTap)
        {
            // Touch input
            if (Input.touchCount > 0 && Input.GetTouch(0).phase == TouchPhase.Began)
            {
                waitingForTap = false;
            }
            
            // Mouse input (for editor testing)
            #if UNITY_EDITOR || UNITY_STANDALONE
            if (Input.GetMouseButtonDown(0))
            {
                waitingForTap = false;
            }
            #endif
        }
    }
}
