using System.Collections.Generic;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace IslandZero
{
    [NoAutoStaticsCleanup]
    public class GameManager : MonoBehaviour
    {
        static GameManager s_Instance;
        public static GameManager Instance => s_Instance;

        [Header("UI References")]
        [SerializeField] GameObject hudCanvas;
        [SerializeField] Text seedCountText;
        [SerializeField] Text[] partStatusTexts; // 5 texts for each part
        [SerializeField] Text objectiveText;
        [SerializeField] GameObject messagePanel;
        [SerializeField] Text messageText;
        [SerializeField] GameObject victoryScreen;
        [SerializeField] Text victoryTimeText;
        [SerializeField] Button victoryRestartButton;
        [SerializeField] Button victoryQuitButton;

        [Header("Game Settings")]
        [SerializeField] int totalSeedsToFind = 10;

        int seedsCollected = 0;
        bool[] partsCollected = new bool[5];
        bool isRepairing = false;
        int repairStep = 0;
        AircraftRepairStation activeStation;
        float gameStartTime;
        bool gameWon = false;

        AircraftPartType[] partOrder = new AircraftPartType[]
        {
            AircraftPartType.Engine,
            AircraftPartType.Propeller,
            AircraftPartType.FuelTank,
            AircraftPartType.NavigationSystem,
            AircraftPartType.LandingGear
        };

        void Awake()
        {
            if (s_Instance != null && s_Instance != this)
            {
                Destroy(gameObject);
                return;
            }
            s_Instance = this;
            

            gameStartTime = Time.time;
            EnsureURPPipelineAssigned();
        }

        void Start()
        {
            EnsureURPPipelineAssigned();
            UpdateUI();
            if (victoryScreen != null)
                victoryScreen.SetActive(false);
            if (messagePanel != null)
                messagePanel.SetActive(false);

            if (victoryRestartButton != null)
                victoryRestartButton.onClick.AddListener(RestartGame);
            if (victoryQuitButton != null)
                victoryQuitButton.onClick.AddListener(QuitGame);
        }

        /// <summary>
        /// Ensures URP pipeline is assigned at runtime (covers cases where GraphicsSettings lost reference).
        /// </summary>
        void EnsureURPPipelineAssigned()
        {
#if UNITY_EDITOR
            // In Editor, GraphicsSettings.defaultRenderPipeline is set by generator
            if (GraphicsSettings.defaultRenderPipeline != null) return;
#endif
            // At runtime, find URP asset in Resources or loaded assets
            var urpAssets = Resources.FindObjectsOfTypeAll<UniversalRenderPipelineAsset>();
            if (urpAssets.Length > 0 && GraphicsSettings.defaultRenderPipeline == null)
            {
                GraphicsSettings.defaultRenderPipeline = urpAssets[0];
                Debug.Log($"[GameManager] URP pipeline assigned at runtime: {urpAssets[0].name}");
            }
            else if (GraphicsSettings.defaultRenderPipeline == null)
            {
                Debug.LogWarning("[GameManager] No URP pipeline found at runtime!");
            }
        }

        public void OnCollectibleCollected(Collectible collectible)
        {
            if (collectible is GlowingSeed)
            {
                seedsCollected++;
                UpdateUI();
                ShowMessage($"Glowing Seed collected! ({seedsCollected}/{totalSeedsToFind})");
            }
        }

        public void OnAircraftPartCollected(AircraftPartType partType)
        {
            int index = System.Array.IndexOf(partOrder, partType);
            if (index >= 0 && !partsCollected[index])
            {
                partsCollected[index] = true;
                UpdateUI();
                ShowMessage($"Collected: {partType}!");
            }
        }

        public int Seeds => seedsCollected;
        public bool Won => gameWon;
        public bool Repairing => isRepairing;
        public string Notice {get; private set;}
        public float Until {get; private set;}
        public bool CanRepairAircraft()
        {
            return !gameWon && seedsCollected >= totalSeedsToFind && System.Array.TrueForAll(partsCollected, p => p);
        }

        public int GetMissingPartsCount()
        {
            int count = 0;
            foreach (bool collected in partsCollected)
                if (!collected) count++;
            return count;
        }

        public void StartRepairSequence(AircraftRepairStation station)
        {
            if (isRepairing) return;

            activeStation = station;
            isRepairing = true;
            repairStep = 0;
            ShowMessage("Starting aircraft repair...");
            InstallNextPart();
        }

        void InstallNextPart()
        {
            if (repairStep < partOrder.Length && activeStation != null)
            {
                activeStation.InstallPart(partOrder[repairStep], repairStep);
                repairStep++;
                if (repairStep < partOrder.Length)
                {
                    Invoke(nameof(InstallNextPart), 0.8f);
                }
                else
                {
                    Invoke(nameof(CompleteRepair), 1f);
                }
            }
        }

        void CompleteRepair()
        {
            if (activeStation != null)
                activeStation.CompleteRepair();

            isRepairing = false;
            OnAircraftRepaired();
        }

        public void OnAircraftRepaired()
        {
            gameWon = true;
            float totalTime = Time.time - gameStartTime;
            int minutes = Mathf.FloorToInt(totalTime / 60f);
            int seconds = Mathf.FloorToInt(totalTime % 60f);

            if (victoryScreen != null)
                victoryScreen.SetActive(true);
            if (victoryTimeText != null)
                victoryTimeText.text = $"Time: {minutes:00}:{seconds:00}\nSeeds Found: {seedsCollected}/{totalSeedsToFind}";

            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = true;
        }

        void UpdateUI()
        {
            if (seedCountText != null)
                seedCountText.text = $"Seeds: {seedsCollected}/{totalSeedsToFind}";

            string[] partNames = { "Engine", "Propeller", "Fuel Tank", "Navigation", "Landing Gear" };
            for (int i = 0; i < partStatusTexts.Length && i < partNames.Length; i++)
            {
                if (partStatusTexts[i] != null)
                {
                    partStatusTexts[i].text = $"{partNames[i]}: {(partsCollected[i] ? "✓" : "✗")}";
                    partStatusTexts[i].color = partsCollected[i] ? Color.green : Color.red;
                }
            }

            if (objectiveText != null)
            {
                if (gameWon)
                    objectiveText.text = "ESCAPED!";
                else if (CanRepairAircraft())
                    objectiveText.text = "All parts found! Return to aircraft and press E to repair.";
                else
                    objectiveText.text = $"Find {GetMissingPartsCount()} aircraft parts and {totalSeedsToFind - seedsCollected} glowing seeds.";
            }
        }

        public void ShowMessage(string msg, float duration = 3f)
        {
            Notice = msg; Until = Time.time + duration;
            if (messagePanel != null && messageText != null)
            {
                messageText.text = msg;
                messagePanel.SetActive(true);
                CancelInvoke(nameof(HideMessage));
                Invoke(nameof(HideMessage), duration);
            }
        }

        void HideMessage()
        {
            if (messagePanel != null)
                messagePanel.SetActive(false);
        }

        void RestartGame()
        {
            s_Instance = null;
            SceneManager.LoadScene(SceneManager.GetActiveScene().buildIndex);
        }

        void QuitGame()
        {
#if UNITY_EDITOR
            UnityEditor.EditorApplication.isPlaying = false;
#else
            Application.Quit();
#endif
        }
    }
}
