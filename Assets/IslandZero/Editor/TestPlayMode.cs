using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

namespace IslandZero.Editor
{
    public static class TestPlayMode
    {
        [MenuItem("Island Zero/Test Play Mode")]
        public static void TestPlayModeScene()
        {
            string scenePath = "Assets/IslandZero/Scenes/IslandZero_Game.unity";

            // Add scene to build settings if not already there
            var scenes = EditorBuildSettings.scenes;
            bool sceneExists = false;
            foreach (var s in scenes)
            {
                if (s.path == scenePath)
                {
                    sceneExists = true;
                    break;
                }
            }

            if (!sceneExists)
            {
                var newScenes = new EditorBuildSettingsScene[scenes.Length + 1];
                scenes.CopyTo(newScenes, 0);
                newScenes[scenes.Length] = new EditorBuildSettingsScene(scenePath, true);
                EditorBuildSettings.scenes = newScenes;
                Debug.Log($"[IslandZero] Added {scenePath} to build settings");
            }

            // Open the scene
            EditorSceneManager.OpenScene(scenePath);

            // Enter play mode
            EditorApplication.isPlaying = true;
        }

        [MenuItem("Island Zero/Validate Scene")]
        public static void ValidateScene()
        {
            string scenePath = "Assets/IslandZero/Scenes/IslandZero_Game.unity";
            EditorSceneManager.OpenScene(scenePath);

            // Validate
            var terrain = GameObject.Find("IslandTerrain")?.GetComponent<Terrain>();
            var island = GameObject.Find("Island");
            var player = GameObject.Find("Player");
            var gameManager = GameObject.Find("GameManager")?.GetComponent<GameManager>();
            var hud = GameObject.Find("HUD_Canvas");
            var sun = GameObject.Find("Sun")?.GetComponent<Light>();

            bool allOk = true;

            if (terrain == null) { Debug.LogError("[Validate] IslandTerrain missing!"); allOk = false; }
            else Debug.Log($"[Validate] IslandTerrain: OK (size: {terrain.terrainData.size})");

            if (island == null) { Debug.LogError("[Validate] Island root missing!"); allOk = false; }
            else Debug.Log($"[Validate] Island root: OK ({island.transform.childCount} children)");

            if (player == null) { Debug.LogError("[Validate] Player missing!"); allOk = false; }
            else
            {
                var pc = player.GetComponent<PlayerController>();
                var cc = player.GetComponent<CharacterController>();
                var input = player.GetComponent<PlayerInput>();
                Debug.Log($"[Validate] Player: OK (pos: {player.transform.position}, PC: {pc != null}, CC: {cc != null}, Input: {input != null})");
            }

            if (gameManager == null) { Debug.LogError("[Validate] GameManager missing!"); allOk = false; }
            else Debug.Log("[Validate] GameManager: OK");

            if (hud == null) { Debug.LogError("[Validate] HUD_Canvas missing!"); allOk = false; }
            else Debug.Log($"[Validate] HUD_Canvas: OK");

            if (sun == null) { Debug.LogError("[Validate] Sun missing!"); allOk = false; }
            else Debug.Log($"[Validate] Sun: OK (intensity: {sun.intensity})");

            // Check for pink materials
            var renderers = Object.FindObjectsByType<Renderer>(FindObjectsInactive.Include);
            int pinkCount = 0;
            foreach (var r in renderers)
            {
                if (r.sharedMaterial != null && r.sharedMaterial.shader != null && r.sharedMaterial.shader.name.Contains("Hidden/InternalErrorShader"))
                {
                    pinkCount++;
                    Debug.LogError($"[Validate] PINK MATERIAL on {r.gameObject.name}: {r.sharedMaterial.name}");
                }
            }

            if (pinkCount == 0)
                Debug.Log("[Validate] No pink materials found!");
            else
                allOk = false;

            // Check terrain layers
            if (terrain != null && terrain.terrainData != null && terrain.terrainData.terrainLayers != null)
            {
                Debug.Log($"[Validate] Terrain layers: {terrain.terrainData.terrainLayers.Length}");
                foreach (var layer in terrain.terrainData.terrainLayers)
                {
                    if (layer != null && layer.diffuseTexture != null)
                        Debug.Log($"  - {layer.name}: {layer.diffuseTexture.name}");
                    else if (layer != null)
                        Debug.LogWarning($"  - {layer.name}: MISSING DIFFUSE TEXTURE");
                }
            }

            Debug.Log(allOk ? "[Validate] ALL CHECKS PASSED" : "[Validate] SOME CHECKS FAILED");
        }
    }
}