using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;
using Unity.Scripting.LifecycleManagement;

namespace IslandZero
{
    /// <summary>
    /// Centralized material and shader management for URP.
    /// NO fallback to Built-in RP shaders - they cause magenta in URP.
    /// </summary>
    [NoAutoStaticsCleanup]
    public static class IslandZeroMaterials
    {
        // URP Shader names only - no Built-in fallbacks
        private const string URP_LIT = "Universal Render Pipeline/Lit";
        private const string URP_UNLIT = "Universal Render Pipeline/Unlit";
        private const string URP_SKYBOX_CUBEMAP = "Universal Render Pipeline/Skybox/Cubemap";
        private const string URP_SKYBOX_PANORAMIC = "Universal Render Pipeline/Skybox/Panoramic";
        private const string URP_PARTICLES_UNLIT = "Universal Render Pipeline/Particles/Unlit";
        private const string URP_PARTICLES_LIT = "Universal Render Pipeline/Particles/Lit";

        // Cached shader references
        private static Shader s_litShader;
        private static Shader s_unlitShader;
        private static Shader s_skyboxCubemapShader;
        private static Shader s_skyboxPanoramicShader;
        private static Shader s_particlesUnlitShader;
        private static Shader s_particlesLitShader;
        private static bool s_initialized = false;

        /// <summary>
        /// Forces re-initialization of shader references.
        /// </summary>
        public static void Reinitialize()
        {
            s_initialized = false;
            InitializeShaders();
        }

        private static void InitializeShaders()
        {
            if (s_initialized) return;
            s_initialized = true;

            // ONLY URP shaders - no Built-in fallbacks (they cause magenta)
            s_litShader = Shader.Find(URP_LIT);
            s_unlitShader = Shader.Find(URP_UNLIT);
            s_skyboxCubemapShader = Shader.Find(URP_SKYBOX_CUBEMAP);
            s_skyboxPanoramicShader = Shader.Find(URP_SKYBOX_PANORAMIC);
            s_particlesUnlitShader = Shader.Find(URP_PARTICLES_UNLIT);
            s_particlesLitShader = Shader.Find(URP_PARTICLES_LIT);

            // Debug log which shaders were found
            Debug.Log($"[IslandZeroMaterials] Lit shader: {(s_litShader != null ? s_litShader.name : "NULL - MAGENTA WILL RESULT")}");
            Debug.Log($"[IslandZeroMaterials] Unlit shader: {(s_unlitShader != null ? s_unlitShader.name : "NULL - MAGENTA WILL RESULT")}");
            Debug.Log($"[IslandZeroMaterials] Skybox Cubemap shader: {(s_skyboxCubemapShader != null ? s_skyboxCubemapShader.name : "NULL")}");
            Debug.Log($"[IslandZeroMaterials] Skybox Panoramic shader: {(s_skyboxPanoramicShader != null ? s_skyboxPanoramicShader.name : "NULL")}");
            Debug.Log($"[IslandZeroMaterials] Particles Unlit shader: {(s_particlesUnlitShader != null ? s_particlesUnlitShader.name : "NULL")}");
            Debug.Log($"[IslandZeroMaterials] Particles Lit shader: {(s_particlesLitShader != null ? s_particlesLitShader.name : "NULL")}");

            if (s_litShader == null || s_unlitShader == null)
            {
                Debug.LogError("[IslandZeroMaterials] CRITICAL: URP shaders missing! Check URP package installation and Graphics Settings.");
            }
        }

        /// <summary>
        /// Ensures shaders are initialized before material creation.
        /// </summary>
        private static void EnsureInitialized()
        {
            if (!s_initialized) InitializeShaders();
        }

        /// <summary>
        /// Creates a URP Lit material with proper default configuration.
        /// </summary>
        public static Material CreateLitMaterial(string name, Color color)
        {
            EnsureInitialized();
            if (s_litShader == null)
            {
                Debug.LogError($"[IslandZeroMaterials] Cannot create Lit material '{name}' - URP Lit shader missing!");
                return new Material(Shader.Find("Hidden/InternalErrorShader"));
            }
            var mat = new Material(s_litShader);
            mat.name = name;
            mat.color = color;
            // Ensure proper URP defaults
            mat.SetFloat("_SurfaceType", 0); // Opaque
            mat.SetFloat("_BlendMode", 0);
            mat.DisableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.DisableKeyword("_ALPHATEST_ON");
            mat.DisableKeyword("_ALPHABLEND_ON");
            mat.DisableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Geometry;
            return mat;
        }

        /// <summary>
        /// Creates a URP Unlit material with proper default configuration.
        /// </summary>
        public static Material CreateUnlitMaterial(string name, Color color)
        {
            EnsureInitialized();
            if (s_unlitShader == null)
            {
                Debug.LogError($"[IslandZeroMaterials] Cannot create Unlit material '{name}' - URP Unlit shader missing!");
                return new Material(Shader.Find("Hidden/InternalErrorShader"));
            }
            var mat = new Material(s_unlitShader);
            mat.name = name;
            mat.color = color;
            mat.renderQueue = (int)RenderQueue.Geometry;
            return mat;
        }

        /// <summary>
        /// Creates a transparent URP Lit material (for ocean/water).
        /// </summary>
        public static Material CreateTransparentMaterial(string name, Color color)
        {
            var mat = CreateLitMaterial(name, color);
            mat.SetFloat("_SurfaceType", 1); // Transparent
            mat.SetFloat("_BlendMode", 0);   // Alpha
            mat.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
            mat.EnableKeyword("_ALPHAPREMULTIPLY_ON");
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        /// <summary>
        /// Creates an emissive URP Lit material (for glowing seed).
        /// </summary>
        public static Material CreateEmissiveMaterial(string name, Color baseColor, Color emissionColor, float emissionIntensity = 1f)
        {
            var mat = CreateLitMaterial(name, baseColor);
            mat.EnableKeyword("_EMISSION");
            mat.SetColor("_EmissionColor", emissionColor * emissionIntensity);
            // Ensure emission is visible
            mat.globalIlluminationFlags = MaterialGlobalIlluminationFlags.BakedEmissive;
            return mat;
        }

        /// <summary>
        /// Creates a particle system material (URP Particles/Unlit preferred).
        /// </summary>
        public static Material CreateParticleMaterial(string name, Color color)
        {
            EnsureInitialized();

            Shader shader = s_particlesUnlitShader ?? s_particlesLitShader ?? s_unlitShader;
            if (shader == null)
            {
                Debug.LogError("[IslandZeroMaterials] No particle shader available!");
                return new Material(Shader.Find("Hidden/InternalErrorShader"));
            }

            var mat = new Material(shader);
            mat.name = name;
            if (shader.name.Contains("Particles"))
            {
                mat.SetColor("_BaseColor", color);
            }
            else
            {
                mat.color = color;
            }
            mat.renderQueue = (int)RenderQueue.Transparent;
            return mat;
        }

        /// <summary>
        /// Validates all critical shaders are available.
        /// Call during pre-generation validation.
        /// </summary>
        public static bool ValidateShaders()
        {
            EnsureInitialized();
            bool ok = true;

            // Only Lit and Unlit are critical for basic rendering
            if (s_litShader == null) { Debug.LogError("[IslandZeroMaterials] URP Lit shader missing - materials will be MAGENTA!"); ok = false; }
            if (s_unlitShader == null) { Debug.LogError("[IslandZeroMaterials] URP Unlit shader missing - materials will be MAGENTA!"); ok = false; }

            // Skybox and Particles are optional - warn but don't fail validation
            if (s_skyboxCubemapShader == null && s_skyboxPanoramicShader == null) { Debug.LogWarning("[IslandZeroMaterials] No Skybox shader found (Cubemap or Panoramic)."); }
            if (s_particlesUnlitShader == null && s_particlesLitShader == null) { Debug.LogWarning("[IslandZeroMaterials] No Particles shader found."); }

            return ok;
        }

        /// <summary>
        /// Creates a skybox material - tries Cubemap first, then Panoramic, then creates procedural gradient.
        /// </summary>
        public static Material CreateSkyboxCubemapMaterial()
        {
            EnsureInitialized();

            // Try Cubemap skybox first
            if (s_skyboxCubemapShader != null)
            {
                return new Material(s_skyboxCubemapShader);
            }

            // Try Panoramic skybox
            if (s_skyboxPanoramicShader != null)
            {
                var mat = new Material(s_skyboxPanoramicShader);
                mat.name = "IslandZero_ProceduralSkybox_Panoramic";
                return mat;
            }

            // Last resort: procedural skybox using a sphere with gradient (not a true skybox but visible)
            Debug.LogWarning("[IslandZeroMaterials] No Skybox shader found, creating procedural sky sphere instead.");
            return null; // Caller should handle null by creating sky sphere
        }

        /// <summary>
        /// Creates a procedural sky sphere as fallback when no skybox shader available.
        /// </summary>
        public static GameObject CreateProceduralSkySphere()
        {
            EnsureInitialized();
            if (s_unlitShader == null) return null;

            var skySphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            skySphere.name = "ProceduralSkySphere";
            skySphere.transform.localScale = Vector3.one * 1000f;
            var mat = new Material(s_unlitShader);
            mat.name = "ProceduralSkyMat";
            // Create gradient texture for sky
            var tex = new Texture2D(256, 1, TextureFormat.RGBA32, false);
            for (int x = 0; x < 256; x++)
            {
                float t = x / 255f;
                Color c = Color.Lerp(new Color(0.2f, 0.3f, 0.6f), new Color(0.5f, 0.7f, 0.9f), t);
                tex.SetPixel(x, 0, c);
            }
            tex.Apply();
            mat.SetTexture("_BaseMap", tex);
            mat.SetColor("_BaseColor", Color.white);
            mat.renderQueue = (int)RenderQueue.Background;
            skySphere.GetComponent<Renderer>().material = mat;
            // Remove collider
            var col = skySphere.GetComponent<Collider>();
            if (col != null) UnityEngine.Object.DestroyImmediate(col);
            // Flip normals inward
            var mesh = skySphere.GetComponent<MeshFilter>().sharedMesh;
            var normals = mesh.normals;
            for (int i = 0; i < normals.Length; i++) normals[i] = -normals[i];
            mesh.normals = normals;
            return skySphere;
        }
    }
}