using System.Collections.Generic;
using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.Rendering.Universal;

namespace IslandZero
{
    public class IslandGenerator : MonoBehaviour
    {
        [Header("Island Settings (Expanded 250x250m)")]
        [SerializeField] int islandRadius = 125; // 250m diameter
        [SerializeField] int terrainResolution = 1025; // Higher resolution for detail
        [SerializeField] float terrainHeight = 50f; // Taller mountains
        [SerializeField] float noiseScale = 0.012f; // Larger features
        [SerializeField] int noiseOctaves = 6; // More detail
        [SerializeField] float noisePersistence = 0.5f;
        [SerializeField] float noiseLacunarity = 2.1f;
        [SerializeField] Vector2 noiseOffset;

        [Header("Biomes")]
        [SerializeField] float beachHeight = 3f;
        [SerializeField] float grassHeight = 12f;
        [SerializeField] float jungleHeight = 25f;
        [SerializeField] float rockHeight = 40f; // Upper bound for rock biome (used in GenerateTextures)

        [Header("Objects")]
        [SerializeField] GameObject treePrefab;
        [SerializeField] GameObject rockPrefab;
        [SerializeField] GameObject bushPrefab;
        [SerializeField] GameObject seedPrefab;
        [SerializeField] GameObject aircraftPartPrefab;
        [SerializeField] GameObject aircraftStationPrefab;
        [SerializeField] GameObject pathPrefab;
        [SerializeField] GameObject campStructurePrefab;
        [SerializeField] GameObject ancientRuinPrefab;
        [SerializeField] GameObject supplyCavePrefab;
        [SerializeField] GameObject seedShrinePrefab;
        [SerializeField] GameObject lakePrefab;

        [Header("Density (Expanded)")]
        [SerializeField] int treeCount = 300;
        [SerializeField] int rockCount = 120;
        [SerializeField] int bushCount = 250;
        [SerializeField] int seedCount = 10;
        [SerializeField] float minObjectDistance = 4f;

        [Header("Ocean")]
        [SerializeField] GameObject oceanPrefab;
        [SerializeField] float oceanLevel = 0f;
        [SerializeField] int oceanSize = 600; // Larger than island

        [Header("Landing Area")]
        [SerializeField] Vector3 landingAreaCenter = new Vector3(0, 8, 40);
        [SerializeField] float landingAreaRadius = 20f;

        [Header("Points of Interest (fixed positions for key landmarks)")]
        [SerializeField] Vector3 campPosition = new Vector3(-40, 0, -20);
        [SerializeField] Vector3 ruinPosition = new Vector3(60, 0, 30);
        [SerializeField] Vector3 cavePosition = new Vector3(-30, 0, 50);
        [SerializeField] Vector3 shrinePosition = new Vector3(20, 0, -45);
        [SerializeField] Vector3 lakePosition = new Vector3(-50, 0, 10);

        public GameObject TreePrefab { get => treePrefab; set => treePrefab = value; }
        public GameObject RockPrefab { get => rockPrefab; set => rockPrefab = value; }
        public GameObject BushPrefab { get => bushPrefab; set => bushPrefab = value; }
        public GameObject SeedPrefab { get => seedPrefab; set => seedPrefab = value; }
        public GameObject AircraftPartPrefab { get => aircraftPartPrefab; set => aircraftPartPrefab = value; }
        public GameObject AircraftStationPrefab { get => aircraftStationPrefab; set => aircraftStationPrefab = value; }
        public GameObject PathPrefab { get => pathPrefab; set => pathPrefab = value; }
        public GameObject CampStructurePrefab { get => campStructurePrefab; set => campStructurePrefab = value; }
        public GameObject AncientRuinPrefab { get => ancientRuinPrefab; set => ancientRuinPrefab = value; }
        public GameObject SupplyCavePrefab { get => supplyCavePrefab; set => supplyCavePrefab = value; }
        public GameObject SeedShrinePrefab { get => seedShrinePrefab; set => seedShrinePrefab = value; }
        public GameObject LakePrefab { get => lakePrefab; set => lakePrefab = value; }

        public Vector3 LandingAreaCenter => landingAreaCenter;
        public float LandingAreaRadius => landingAreaRadius;
        public Vector3 CampPosition => campPosition;
        public Vector3 RuinPosition => ruinPosition;
        public Vector3 CavePosition => cavePosition;
        public Vector3 ShrinePosition => shrinePosition;
        public Vector3 LakePosition => lakePosition;
        public float OceanLevel => oceanLevel;
        public int OceanSize => oceanSize;

        Terrain terrain;
        TerrainData terrainData;
        List<Vector3> placedPositions = new List<Vector3>();
        List<Vector3> poiPositions = new List<Vector3>();

        // Runtime pipeline assignment handled by GameManager
        // Editor-time assignment handled by IslandZeroGenerator.SetupURP()

        public void GenerateIsland()
        {
            CreateTerrain();
            GenerateHeightmap();
            GenerateTextures();
            CreateOcean();
            PlacePointsOfInterest(); // Place POIs first so objects avoid them
            PlaceObjects();
            PlaceSeeds();
            PlaceAircraftParts();
            PlaceAircraftStation();
            CreateLandingArea();
            CreateJunglePaths();
        }

        void CreateTerrain()
        {
            var terrainObj = GameObject.Find("IslandTerrain");
            if (terrainObj == null)
                terrainObj = new GameObject("IslandTerrain");
            terrainObj.transform.parent = transform;

            terrain = terrainObj.GetComponent<Terrain>();
            if (terrain == null)
                terrain = terrainObj.AddComponent<Terrain>();

            if (terrain.terrainData == null)
                terrainData = new TerrainData();
            else
                terrainData = terrain.terrainData;

            terrain.terrainData = terrainData;

            var collider = terrainObj.GetComponent<TerrainCollider>();
            if (collider == null)
                terrainObj.AddComponent<TerrainCollider>();

            terrainData.size = new Vector3(islandRadius * 2, terrainHeight, islandRadius * 2);
            terrainData.heightmapResolution = terrainResolution;
            terrainData.baseMapResolution = 1024;
            terrainData.alphamapResolution = 1024;
            terrainData.SetDetailResolution(1024, 16);

            terrain.transform.position = new Vector3(-islandRadius, 0, -islandRadius);
        }

        void GenerateHeightmap()
        {
            int res = terrainData.heightmapResolution;
            float[,] heights = new float[res, res];
            Vector2 center = new Vector2(res * 0.5f, res * 0.5f);
            float maxDist = res * 0.5f;

            // Fixed seed for deterministic generation
            var rng = new System.Random(noiseOffset.GetHashCode());
            float seedX = (float)rng.NextDouble() * 10000f;
            float seedY = (float)rng.NextDouble() * 10000f;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float nx = (x + seedX) * noiseScale;
                    float ny = (y + seedY) * noiseScale;

                    float noise = FractalNoise(nx, ny);

                    // Island shape - circular falloff with irregular coast
                    Vector2 pos = new Vector2(x, y);
                    float distFromCenter = Vector2.Distance(pos, center) / maxDist;

                    // Add coastal noise for natural shoreline
                    float coastNoise = Mathf.PerlinNoise(nx * 0.5f, ny * 0.5f) * 0.1f;
                    float islandShape = 1f - Mathf.SmoothStep(0.25f, 1f, distFromCenter - coastNoise);

                    // Create mountain ranges with ridge noise
                    float ridgeNoise = 1f - Mathf.Abs(Mathf.PerlinNoise(nx * 0.3f, ny * 0.3f) * 2f - 1f);
                    ridgeNoise = Mathf.Pow(ridgeNoise, 2f) * 0.3f;

                    float height = (noise + ridgeNoise) * islandShape;
                    heights[y, x] = Mathf.Clamp01(height);
                }
            }

            terrainData.SetHeights(0, 0, heights);
        }

        float FractalNoise(float x, float y)
        {
            float value = 0f;
            float amplitude = 1f;
            float frequency = 1f;
            float maxValue = 0f;

            for (int i = 0; i < noiseOctaves; i++)
            {
                value += Mathf.PerlinNoise(x * frequency, y * frequency) * amplitude;
                maxValue += amplitude;
                amplitude *= noisePersistence;
                frequency *= noiseLacunarity;
            }

            return value / maxValue;
        }

        void GenerateTextures()
        {
            // Create simple colored textures for terrain layers (no external assets needed)
            var beachTex = CreateSolidTexture(4, 4, new Color(0.9f, 0.85f, 0.6f));
            var grassTex = CreateSolidTexture(4, 4, new Color(0.28f, 0.5f, 0.18f));
            var jungleTex = CreateSolidTexture(4, 4, new Color(0.12f, 0.35f, 0.08f));
            var rockTex = CreateSolidTexture(4, 4, new Color(0.35f, 0.35f, 0.35f));

            var layers = new TerrainLayer[4];
            layers[0] = CreateTerrainLayer("Beach", beachTex, 15f, 15f);
            layers[1] = CreateTerrainLayer("Grass", grassTex, 30f, 30f);
            layers[2] = CreateTerrainLayer("Jungle", jungleTex, 25f, 25f);
            layers[3] = CreateTerrainLayer("Rock", rockTex, 20f, 20f);

            terrainData.terrainLayers = layers;

            // Paint layers based on height and slope
            int res = terrainData.alphamapResolution;
            float[,,] alphamap = new float[res, res, 4];

            float beachThreshold = beachHeight / terrainHeight;
            float grassThreshold = grassHeight / terrainHeight;
            float jungleThreshold = jungleHeight / terrainHeight;
            float rockThreshold = rockHeight / terrainHeight;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float height = terrainData.GetHeight(x, y) / terrainHeight;
                    float steepness = terrainData.GetSteepness((float)x / res, (float)y / res);

                    // Beach - near water level
                    if (height < beachThreshold)
                        alphamap[y, x, 0] = 1f;
                    // Grass - gentle slopes, low elevation
                    else if (height < grassThreshold && steepness < 25f)
                        alphamap[y, x, 1] = 1f;
                    // Jungle - moderate elevation
                    else if (height < jungleThreshold)
                        alphamap[y, x, 2] = 1f;
                    // Rock - high elevation or steep cliffs (uses rockHeight threshold)
                    else if (height < rockThreshold || steepness >= 35f)
                        alphamap[y, x, 3] = 1f;
                    else
                        alphamap[y, x, 2] = 1f; // Default to jungle
                }
            }

            terrainData.SetAlphamaps(0, 0, alphamap);
        }

        Texture2D CreateSolidTexture(int width, int height, Color color)
        {
            var tex = new Texture2D(width, height, TextureFormat.RGBA32, false);
            var pixels = new Color[width * height];
            for (int i = 0; i < pixels.Length; i++) pixels[i] = color;
            tex.SetPixels(pixels);
            tex.Apply();
            tex.filterMode = FilterMode.Bilinear;
            tex.wrapMode = TextureWrapMode.Repeat;
            return tex;
        }

        TerrainLayer CreateTerrainLayer(string name, Texture2D diffuseTexture, float tileX, float tileY)
        {
            var layer = new TerrainLayer();
            layer.name = name;
            layer.tileSize = new Vector2(tileX, tileY);
            layer.tileOffset = Vector2.zero;
            layer.diffuseTexture = diffuseTexture;
            return layer;
        }

        void CreateOcean()
        {
            if (oceanPrefab != null)
            {
                var ocean = Instantiate(oceanPrefab, transform);
                ocean.transform.position = new Vector3(0, oceanLevel, 0);
                ocean.transform.localScale = Vector3.one * oceanSize;
            }
            else
            {
                var oceanObj = GameObject.Find("Ocean");
                if (oceanObj == null)
                {
                    oceanObj = GameObject.CreatePrimitive(PrimitiveType.Plane);
                    oceanObj.name = "Ocean";
                    oceanObj.transform.parent = transform;
                }
                oceanObj.transform.position = new Vector3(0, oceanLevel, 0);
                oceanObj.transform.localScale = Vector3.one * oceanSize / 10f;

                // Use PROPER URP transparent material for ocean
                var mat = IslandZeroMaterials.CreateTransparentMaterial("OceanMat", new Color(0.08f, 0.25f, 0.55f, 0.85f));
                // Add subtle normal map effect via texture tiling
                mat.SetFloat("_Smoothness", 0.9f);
                mat.SetFloat("_Metallic", 0.02f);
                oceanObj.GetComponent<Renderer>().material = mat;

                var collider = oceanObj.GetComponent<Collider>();
                if (collider != null)
#if UNITY_EDITOR
                    UnityEngine.Object.DestroyImmediate(collider);
#else
                    Destroy(collider);
#endif
            }
        }

        void PlacePointsOfInterest()
        {
            poiPositions.Clear();

            // Camp - abandoned research camp
            if (campStructurePrefab != null)
            {
                var camp = Instantiate(campStructurePrefab, transform);
                Vector3 pos = campPosition + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.5f;
                camp.transform.position = pos;
                poiPositions.Add(pos);
            }

            // Ancient ruins
            if (ancientRuinPrefab != null)
            {
                var ruin = Instantiate(ancientRuinPrefab, transform);
                Vector3 pos = ruinPosition + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.5f;
                ruin.transform.position = pos;
                poiPositions.Add(pos);
            }

            // Supply cave
            if (supplyCavePrefab != null)
            {
                var cave = Instantiate(supplyCavePrefab, transform);
                Vector3 pos = cavePosition + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.5f;
                cave.transform.position = pos;
                poiPositions.Add(pos);
            }

            // Seed shrine
            if (seedShrinePrefab != null)
            {
                var shrine = Instantiate(seedShrinePrefab, transform);
                Vector3 pos = shrinePosition + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.5f;
                shrine.transform.position = pos;
                poiPositions.Add(pos);
            }

            // Lake
            if (lakePrefab != null)
            {
                var lake = Instantiate(lakePrefab, transform);
                Vector3 pos = lakePosition + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.1f;
                lake.transform.position = pos;
                poiPositions.Add(pos);
            }
        }

        void PlaceObjects()
        {
            placedPositions.Clear();
            placedPositions.AddRange(poiPositions); // Avoid placing objects on POIs

            // Reserve space around landing area
            Vector3 landingWorld = landingAreaCenter + terrain.transform.position;
            placedPositions.Add(landingWorld);

            PlaceObjectsOfType(treePrefab, treeCount, 0.25f, 0.85f, 2.5f, 6f);
            PlaceObjectsOfType(rockPrefab, rockCount, 0.1f, 0.95f, 1.2f, 5f);
            PlaceObjectsOfType(bushPrefab, bushCount, 0.1f, 0.9f, 0.6f, 2.5f);
        }

        void PlaceObjectsOfType(GameObject prefab, int count, float minHeight, float maxHeight, float minScale, float maxScale)
        {
            if (prefab == null) return;

            for (int i = 0; i < count; i++)
            {
                Vector3 pos = GetRandomValidPosition(minHeight, maxHeight, 6f); // Larger exclusion around POIs
                if (pos != Vector3.zero)
                {
                    var obj = Instantiate(prefab, transform);
                    obj.transform.position = pos;
                    obj.transform.rotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
                    obj.transform.localScale = Vector3.one * Random.Range(minScale, maxScale);
                    placedPositions.Add(pos);
                }
            }
        }

        Vector3 GetRandomValidPosition(float minHeight, float maxHeight, float poiExclusionRadius = 6f)
        {
            for (int attempts = 0; attempts < 100; attempts++)
            {
                float angle = Random.Range(0f, 360f);
                float dist = Random.Range(islandRadius * 0.08f, islandRadius * 0.92f);
                Vector3 pos = new Vector3(
                    Mathf.Cos(angle * Mathf.Deg2Rad) * dist,
                    0,
                    Mathf.Sin(angle * Mathf.Deg2Rad) * dist
                ) + terrain.transform.position;

                float height = terrain.SampleHeight(pos);
                float normHeight = height / terrainHeight;

                if (normHeight >= minHeight && normHeight <= maxHeight)
                {
                    bool tooClose = false;
                    foreach (var placed in placedPositions)
                    {
                        float checkDist = minObjectDistance;
                        // Larger exclusion for POIs
                        if (poiPositions.Contains(placed)) checkDist = poiExclusionRadius;

                        if (Vector3.Distance(pos, placed) < checkDist)
                        {
                            tooClose = true;
                            break;
                        }
                    }

                    if (!tooClose)
                    {
                        pos.y = height + 0.5f;
                        return pos;
                    }
                }
            }
            return Vector3.zero;
        }

        void PlaceSeeds()
        {
            if (seedPrefab == null) return;

            // Place seeds at specific interesting locations + some random
            Vector3[] seedLocations = new Vector3[]
            {
                campPosition + new Vector3(5, 0, 3),
                campPosition + new Vector3(-4, 0, -5),
                ruinPosition + new Vector3(3, 0, -4),
                ruinPosition + new Vector3(-2, 0, 6),
                shrinePosition + new Vector3(0, 0, 5),
                cavePosition + new Vector3(4, 0, 2),
                lakePosition + new Vector3(-6, 0, 3),
                landingAreaCenter + new Vector3(-15, 0, -10),
                landingAreaCenter + new Vector3(10, 0, 15),
                new Vector3(80, 0, -60) // Far exploration reward
            };

            for (int i = 0; i < seedCount && i < seedLocations.Length; i++)
            {
                Vector3 pos = seedLocations[i] + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.5f;

                var seed = Instantiate(seedPrefab, transform);
                seed.transform.position = pos;
                placedPositions.Add(pos);
            }
        }

        void PlaceAircraftParts()
        {
            if (aircraftPartPrefab == null) return;

            AircraftPartType[] types = System.Enum.GetValues(typeof(AircraftPartType)) as AircraftPartType[];

            // Strategic placement - each in a different biome/area
            Vector3[] partLocations = new Vector3[]
            {
                new Vector3(-20, 0, 15),   // Near camp (grass)
                new Vector3(40, 0, -30),   // Jungle area
                new Vector3(-55, 0, -10),  // Rocky coast
                new Vector3(15, 0, 55),    // Near cave (jungle)
                new Vector3(70, 0, -20)    // Distant exploration
            };

            for (int i = 0; i < types.Length && i < partLocations.Length; i++)
            {
                Vector3 pos = partLocations[i] + terrain.transform.position;
                pos.y = terrain.SampleHeight(pos) + 0.5f;

                var part = Instantiate(aircraftPartPrefab, transform);
                part.transform.position = pos;
                var aircraftPart = part.GetComponent<AircraftPart>();
                if (aircraftPart != null)
                    aircraftPart.PartType = types[i];
                placedPositions.Add(pos);
            }
        }

        void PlaceAircraftStation()
        {
            if (aircraftStationPrefab == null) return;

            Vector3 pos = landingAreaCenter + terrain.transform.position;
            pos.y = terrain.SampleHeight(pos) + 1f;

            var station = Instantiate(aircraftStationPrefab, transform);
            station.transform.position = pos;
        }

        void CreateLandingArea()
        {
            // Flatten terrain for landing area
            int res = terrainData.heightmapResolution;
            Vector3 worldCenter = landingAreaCenter + terrain.transform.position;
            Vector2 centerCoord = new Vector2(
                (worldCenter.x - terrain.transform.position.x) / (islandRadius * 2) * res,
                (worldCenter.z - terrain.transform.position.z) / (islandRadius * 2) * res
            );
            float radiusInPixels = landingAreaRadius / (islandRadius * 2) * res;

            float[,] heights = terrainData.GetHeights(0, 0, res, res);
            float targetHeight = landingAreaCenter.y / terrainHeight;

            for (int y = 0; y < res; y++)
            {
                for (int x = 0; x < res; x++)
                {
                    float dist = Vector2.Distance(new Vector2(x, y), centerCoord);
                    if (dist < radiusInPixels)
                    {
                        float t = Mathf.SmoothStep(1f, 0f, dist / radiusInPixels);
                        heights[y, x] = Mathf.Lerp(heights[y, x], targetHeight, t);
                    }
                }
            }

            terrainData.SetHeights(0, 0, heights);
        }

        void CreateJunglePaths()
        {
            if (pathPrefab == null) return;

            // Create connected trail network between POIs
            Vector3[] trailNodes = new Vector3[]
            {
                landingAreaCenter,
                campPosition,
                lakePosition,
                shrinePosition,
                cavePosition,
                ruinPosition
            };

            for (int i = 0; i < trailNodes.Length - 1; i++)
            {
                CreatePathBetween(trailNodes[i], trailNodes[i + 1]);
            }

            // Additional wandering paths
            int pathCount = 8;
            for (int p = 0; p < pathCount; p++)
            {
                Vector3 start = GetRandomValidPosition(0.2f, 0.65f);
                if (start == Vector3.zero) continue;

                int segments = Random.Range(12, 25);
                Vector3 current = start;
                Vector3 direction = Random.insideUnitSphere.normalized;
                direction.y = 0;

                for (int s = 0; s < segments; s++)
                {
                    direction = Vector3.RotateTowards(direction, Random.insideUnitSphere.normalized, 0.6f, 0f);
                    direction.y = 0;
                    direction.Normalize();

                    current += direction * Random.Range(6f, 12f);
                    current.y = terrain.SampleHeight(current) + 0.1f;

                    if (Vector3.Distance(current, terrain.transform.position) > islandRadius * 0.92f)
                        break;

                    var path = Instantiate(pathPrefab, transform);
                    path.transform.position = current;
                    path.transform.rotation = Quaternion.LookRotation(direction);
                }
            }
        }

        void CreatePathBetween(Vector3 start, Vector3 end)
        {
            Vector3 worldStart = start + terrain.transform.position;
            Vector3 worldEnd = end + terrain.transform.position;

            float distance = Vector3.Distance(worldStart, worldEnd);
            int segments = Mathf.CeilToInt(distance / 4f);
            Vector3 direction = (worldEnd - worldStart).normalized;

            Vector3 current = worldStart;
            for (int s = 0; s <= segments; s++)
            {
                float t = (float)s / segments;
                current = Vector3.Lerp(worldStart, worldEnd, t);
                current.y = terrain.SampleHeight(current) + 0.1f;

                // Add some natural variation
                current += new Vector3(
                    Mathf.PerlinNoise(current.x * 0.1f, current.z * 0.1f) * 0.5f - 0.25f,
                    0,
                    Mathf.PerlinNoise(current.x * 0.1f + 100f, current.z * 0.1f + 100f) * 0.5f - 0.25f
                );

                var path = Instantiate(pathPrefab, transform);
                path.transform.position = current;
                path.transform.rotation = Quaternion.LookRotation(direction);
            }
        }
    }
}