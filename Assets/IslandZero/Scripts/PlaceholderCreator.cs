using UnityEngine;
using UnityEngine.Rendering.Universal;

namespace IslandZero
{
    public static class PlaceholderCreator
    {
        // Density constants for expanded 250x250m island
        public const int TREE_COUNT = 300;
        public const int ROCK_COUNT = 120;
        public const int BUSH_COUNT = 250;
        public const int SEED_COUNT = 10;
        public const int AIRCRAFT_PART_COUNT = 5;
        public const float MIN_OBJECT_DISTANCE = 4f;

        public static GameObject CreateTree()
        {
            var tree = new GameObject("Tree_Placeholder");
            tree.tag = "Environment";

            // Trunk - taller for tropical feel
            var trunk = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            trunk.name = "Trunk";
            trunk.transform.parent = tree.transform;
            trunk.transform.localPosition = new Vector3(0, 3f, 0);
            trunk.transform.localScale = new Vector3(0.6f, 6f, 0.6f);
            trunk.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("TreeTrunkMat", new Color(0.35f, 0.2f, 0.1f));

            // Foliage - palm-like fronds
            for (int i = 0; i < 4; i++)
            {
                var foliage = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                foliage.name = $"Foliage_{i}";
                foliage.transform.parent = tree.transform;
                foliage.transform.localPosition = new Vector3(0, 6.5f + i * 1.5f, 0);
                foliage.transform.localScale = new Vector3(3.5f - i * 0.6f, 2f, 3.5f - i * 0.6f);
                foliage.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial($"FoliageMat_{i}", new Color(0.08f, 0.45f + i * 0.05f, 0.08f));
            }

            var collider = tree.AddComponent<CapsuleCollider>();
            collider.center = new Vector3(0, 3.5f, 0);
            collider.height = 7f;
            collider.radius = 2f;

            return tree;
        }

        public static GameObject CreateRock()
        {
            var rock = new GameObject("Rock_Placeholder");
            rock.tag = "Environment";

            int pieces = Random.Range(4, 7);
            for (int i = 0; i < pieces; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Cube);
                piece.name = $"RockPiece_{i}";
                piece.transform.parent = rock.transform;
                piece.transform.localPosition = new Vector3(
                    Random.Range(-0.7f, 0.7f),
                    Random.Range(-0.4f, 0.4f),
                    Random.Range(-0.7f, 0.7f)
                );
                piece.transform.localScale = Vector3.one * Random.Range(0.7f, 2f);
                piece.transform.localRotation = Random.rotation;
                piece.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("RockMat", new Color(0.3f, 0.3f, 0.32f));
            }

            var collider = rock.AddComponent<BoxCollider>();
            collider.size = Vector3.one * 3f;
            collider.center = Vector3.up * 0.7f;

            return rock;
        }

        public static GameObject CreateBush()
        {
            var bush = new GameObject("Bush_Placeholder");
            bush.tag = "Environment";

            int pieces = Random.Range(3, 6);
            for (int i = 0; i < pieces; i++)
            {
                var piece = GameObject.CreatePrimitive(PrimitiveType.Sphere);
                piece.name = $"BushPiece_{i}";
                piece.transform.parent = bush.transform;
                piece.transform.localPosition = new Vector3(
                    Random.Range(-0.6f, 0.6f),
                    Random.Range(0f, 0.4f),
                    Random.Range(-0.6f, 0.6f)
                );
                piece.transform.localScale = Vector3.one * Random.Range(0.7f, 1.2f);
                piece.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("BushMat", new Color(0.12f, 0.35f, 0.1f));
            }

            var collider = bush.AddComponent<SphereCollider>();
            collider.radius = 1.2f;
            collider.center = Vector3.up * 0.6f;

            return bush;
        }

        public static GameObject CreateGlowingSeed()
        {
            var seed = new GameObject("GlowingSeed");
            seed.tag = "Collectible";

            var sphere = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            sphere.name = "SeedCore";
            sphere.transform.parent = seed.transform;
            sphere.transform.localScale = Vector3.one * 0.35f;

            // Emissive material for glow effect
            var mat = IslandZeroMaterials.CreateEmissiveMaterial("SeedMat", new Color(0.2f, 1f, 0.4f), new Color(0.2f, 1f, 0.4f), 4f);
            sphere.GetComponent<Renderer>().material = mat;

            // Add glow light
            var light = seed.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 1f, 0.4f);
            light.range = 4f;
            light.intensity = 2.5f;

            // Add particle system
            var ps = seed.AddComponent<ParticleSystem>();
            var main = ps.main;
            main.duration = 1f;
            main.loop = true;
            main.startLifetime = 1.5f;
            main.startSpeed = 0.3f;
            main.startSize = 0.15f;
            main.startColor = new Color(0.2f, 1f, 0.4f, 0.6f);
            main.gravityModifier = -0.15f;

            var emission = ps.emission;
            emission.rateOverTime = 15f;

            var shape = ps.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.25f;

            // Assign particle material to avoid pink rendering in URP
            var psRenderer = ps.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.material = IslandZeroMaterials.CreateParticleMaterial("SeedParticleMat", new Color(0.2f, 1f, 0.4f, 0.6f));
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            }

            var glow = seed.AddComponent<GlowingSeed>();
            glow.glowLight = light;
            glow.particles = ps;

            var collider = seed.AddComponent<SphereCollider>();
            collider.isTrigger = true;
            collider.radius = 0.6f;

            return seed;
        }

        public static GameObject CreateAircraftPart(AircraftPartType type)
        {
            var part = new GameObject($"AircraftPart_{type}");
            part.tag = "Collectible";

            GameObject model = null;
            switch (type)
            {
                case AircraftPartType.Engine:
                    model = CreateEngineModel();
                    break;
                case AircraftPartType.Propeller:
                    model = CreatePropellerModel();
                    break;
                case AircraftPartType.FuelTank:
                    model = CreateFuelTankModel();
                    break;
                case AircraftPartType.NavigationSystem:
                    model = CreateNavigationModel();
                    break;
                case AircraftPartType.LandingGear:
                    model = CreateLandingGearModel();
                    break;
            }

            if (model != null)
            {
                model.transform.parent = part.transform;
                model.transform.localPosition = Vector3.zero;
            }

            var aircraftPart = part.AddComponent<AircraftPart>();
            aircraftPart.PartType = type;

            var collider = part.AddComponent<BoxCollider>();
            collider.isTrigger = true;
            collider.size = Vector3.one * 1.2f;

            return part;
        }

        static GameObject CreateEngineModel()
        {
            var engine = new GameObject("EngineModel");

            var block = GameObject.CreatePrimitive(PrimitiveType.Cube);
            block.name = "Block";
            block.transform.parent = engine.transform;
            block.transform.localScale = new Vector3(1.5f, 1f, 1.8f);
            block.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("EngineMat", new Color(0.25f, 0.25f, 0.3f));

            var cyl1 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl1.name = "Cylinder1";
            cyl1.transform.parent = engine.transform;
            cyl1.transform.localPosition = new Vector3(-0.6f, 0, 0);
            cyl1.transform.localScale = new Vector3(0.4f, 0.6f, 0.4f);
            cyl1.transform.localRotation = Quaternion.Euler(90, 0, 0);
            cyl1.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("EngineDetailMat", new Color(0.18f, 0.18f, 0.22f));

            var cyl2 = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            cyl2.name = "Cylinder2";
            cyl2.transform.parent = engine.transform;
            cyl2.transform.localPosition = new Vector3(0.6f, 0, 0);
            cyl2.transform.localScale = new Vector3(0.4f, 0.6f, 0.4f);
            cyl2.transform.localRotation = Quaternion.Euler(90, 0, 0);
            cyl2.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("EngineDetailMat", new Color(0.18f, 0.18f, 0.22f));

            return engine;
        }

        static GameObject CreatePropellerModel()
        {
            var prop = new GameObject("PropellerModel");

            var hub = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            hub.name = "Hub";
            hub.transform.parent = prop.transform;
            hub.transform.localScale = new Vector3(0.5f, 0.25f, 0.5f);
            hub.transform.localRotation = Quaternion.Euler(90, 0, 0);
            hub.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("PropHubMat", new Color(0.35f, 0.35f, 0.4f));

            for (int i = 0; i < 3; i++)
            {
                var blade = GameObject.CreatePrimitive(PrimitiveType.Cube);
                blade.name = $"Blade_{i}";
                blade.transform.parent = prop.transform;
                float angle = i * 120f;
                blade.transform.localRotation = Quaternion.Euler(0, 0, angle);
                blade.transform.localPosition = new Vector3(0, 0, 0);
                blade.transform.localScale = new Vector3(2.5f, 0.06f, 0.35f);
                blade.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("PropBladeMat", new Color(0.15f, 0.15f, 0.2f));
            }

            return prop;
        }

        static GameObject CreateFuelTankModel()
        {
            var tank = new GameObject("FuelTankModel");

            var body = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            body.name = "Body";
            body.transform.parent = tank.transform;
            body.transform.localScale = new Vector3(0.8f, 2f, 0.8f);
            body.transform.localRotation = Quaternion.Euler(90, 0, 0);
            body.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("FuelTankMat", new Color(0.45f, 0.35f, 0.18f));

            var cap = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            cap.name = "Cap";
            cap.transform.parent = tank.transform;
            cap.transform.localPosition = new Vector3(0, 1.3f, 0);
            cap.transform.localScale = new Vector3(0.6f, 0.4f, 0.6f);
            cap.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("FuelCapMat", new Color(0.25f, 0.25f, 0.3f));

            return tank;
        }

        static GameObject CreateNavigationModel()
        {
            var nav = new GameObject("NavigationModel");

            var screen = GameObject.CreatePrimitive(PrimitiveType.Cube);
            screen.name = "Screen";
            screen.transform.parent = nav.transform;
            screen.transform.localScale = new Vector3(1.2f, 0.8f, 0.15f);
            screen.GetComponent<Renderer>().material = IslandZeroMaterials.CreateEmissiveMaterial("NavScreenMat", new Color(0.02f, 0.12f, 0.02f), new Color(0.1f, 0.8f, 0.2f), 2f);

            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "Body";
            body.transform.parent = nav.transform;
            body.transform.localPosition = new Vector3(0, -0.4f, 0);
            body.transform.localScale = new Vector3(1.2f, 0.5f, 0.6f);
            body.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("NavBodyMat", new Color(0.18f, 0.18f, 0.22f));

            return nav;
        }

        static GameObject CreateLandingGearModel()
        {
            var gear = new GameObject("LandingGearModel");

            var strut = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            strut.name = "Strut";
            strut.transform.parent = gear.transform;
            strut.transform.localScale = new Vector3(0.25f, 2f, 0.25f);
            strut.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("GearStrutMat", new Color(0.35f, 0.35f, 0.4f));

            var wheel = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            wheel.name = "Wheel";
            wheel.transform.parent = gear.transform;
            wheel.transform.localPosition = new Vector3(0, -2f, 0);
            wheel.transform.localScale = new Vector3(0.6f, 0.2f, 0.6f);
            wheel.transform.localRotation = Quaternion.Euler(90, 0, 0);
            wheel.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("GearWheelMat", new Color(0.08f, 0.08f, 0.08f));

            return gear;
        }

        public static GameObject CreateAircraftStation()
        {
            var station = new GameObject("AircraftRepairStation");
            station.tag = "Interactable";

            // Aircraft body - larger for expanded map
            var body = GameObject.CreatePrimitive(PrimitiveType.Cube);
            body.name = "AircraftBody";
            body.transform.parent = station.transform;
            body.transform.localPosition = new Vector3(0, 2.5f, 0);
            body.transform.localScale = new Vector3(4f, 2f, 12f);
            body.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("AircraftBodyMat", new Color(0.68f, 0.68f, 0.72f));

            // Wings
            var wing = GameObject.CreatePrimitive(PrimitiveType.Cube);
            wing.name = "Wing";
            wing.transform.parent = station.transform;
            wing.transform.localPosition = new Vector3(0, 2.7f, 0);
            wing.transform.localScale = new Vector3(14f, 0.25f, 5f);
            wing.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("AircraftWingMat", new Color(0.62f, 0.62f, 0.67f));

            // Tail
            var tail = GameObject.CreatePrimitive(PrimitiveType.Cube);
            tail.name = "Tail";
            tail.transform.parent = station.transform;
            tail.transform.localPosition = new Vector3(0, 4f, -6f);
            tail.transform.localScale = new Vector3(2f, 3f, 0.6f);
            tail.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("AircraftTailMat", new Color(0.62f, 0.62f, 0.67f));

            // Part visual slots (initially hidden)
            var stationScript = station.AddComponent<AircraftRepairStation>();
            stationScript.PartVisuals = new GameObject[5];

            AircraftPartType[] types = System.Enum.GetValues(typeof(AircraftPartType)) as AircraftPartType[];
            for (int i = 0; i < types.Length; i++)
            {
                var visual = CreateAircraftPart(types[i]);
                visual.name = $"InstalledPart_{types[i]}";
                visual.transform.parent = station.transform;
                visual.transform.localPosition = GetPartInstallPosition(types[i]);
                visual.transform.localRotation = GetPartInstallRotation(types[i]);
                visual.SetActive(false);
                stationScript.PartVisuals[i] = visual;

                // Remove the AircraftPart script from installed visuals
                var ap = visual.GetComponent<AircraftPart>();
                if (ap != null) UnityEngine.Object.DestroyImmediate(ap);
                var visualCollider = visual.GetComponent<Collider>();
                if (visualCollider != null) UnityEngine.Object.DestroyImmediate(visualCollider);
            }

            stationScript.RepairPoint = station.transform.Find("AircraftBody")?.transform ?? station.transform;

            // Add repair particle effect
            var repairEffectObj = new GameObject("RepairEffect");
            repairEffectObj.transform.parent = station.transform;
            repairEffectObj.transform.localPosition = Vector3.zero;
            var repairPS = repairEffectObj.AddComponent<ParticleSystem>();
            var main = repairPS.main;
            main.duration = 1f;
            main.loop = false;
            main.startLifetime = 0.8f;
            main.startSpeed = 2f;
            main.startSize = 0.2f;
            main.startColor = new Color(1f, 0.8f, 0.2f, 0.8f);
            main.gravityModifier = 0f;
            var emission = repairPS.emission;
            emission.rateOverTime = 0f;
            var burst = new ParticleSystem.Burst { count = 30, probability = 1f };
            emission.SetBursts(new[] { burst });
            var shape = repairPS.shape;
            shape.shapeType = ParticleSystemShapeType.Sphere;
            shape.radius = 0.5f;
            var vel = repairPS.velocityOverLifetime;
            vel.enabled = true;
            vel.radial = new ParticleSystem.MinMaxCurve(3f);
            var psRenderer = repairPS.GetComponent<ParticleSystemRenderer>();
            if (psRenderer != null)
            {
                psRenderer.material = IslandZeroMaterials.CreateParticleMaterial("RepairEffectMat", new Color(1f, 0.8f, 0.2f, 0.8f));
                psRenderer.renderMode = ParticleSystemRenderMode.Billboard;
            }
            stationScript.GetType().GetField("repairEffect", System.Reflection.BindingFlags.NonPublic | System.Reflection.BindingFlags.Instance)
                .SetValue(stationScript, repairPS);

            var stationCollider = station.AddComponent<BoxCollider>();
            stationCollider.isTrigger = true;
            stationCollider.size = new Vector3(8f, 5f, 16f);
            stationCollider.center = Vector3.up * 2.5f;

            return station;
        }

        static Vector3 GetPartInstallPosition(AircraftPartType type)
        {
            switch (type)
            {
                case AircraftPartType.Engine: return new Vector3(2.5f, 2f, 1.5f);
                case AircraftPartType.Propeller: return new Vector3(0, 3f, 6f);
                case AircraftPartType.FuelTank: return new Vector3(-2.5f, 2f, 0f);
                case AircraftPartType.NavigationSystem: return new Vector3(0, 4.5f, 3f);
                case AircraftPartType.LandingGear: return new Vector3(0, 0.5f, -2f);
                default: return Vector3.zero;
            }
        }

        static Quaternion GetPartInstallRotation(AircraftPartType type)
        {
            switch (type)
            {
                case AircraftPartType.Engine: return Quaternion.Euler(0, 90, 0);
                case AircraftPartType.Propeller: return Quaternion.Euler(0, 0, 0);
                case AircraftPartType.FuelTank: return Quaternion.Euler(90, 0, 0);
                case AircraftPartType.NavigationSystem: return Quaternion.Euler(0, 180, 0);
                case AircraftPartType.LandingGear: return Quaternion.Euler(0, 0, 0);
                default: return Quaternion.identity;
            }
        }

        public static GameObject CreatePathMarker()
        {
            var path = new GameObject("PathMarker");
            path.tag = "Environment";

            var stones = new GameObject("Stones");
            stones.transform.parent = path.transform;

            for (int i = 0; i < 7; i++)
            {
                var stone = GameObject.CreatePrimitive(PrimitiveType.Cube);
                stone.name = $"Stone_{i}";
                stone.transform.parent = stones.transform;
                stone.transform.localPosition = new Vector3(
                    Random.Range(-0.6f, 0.6f),
                    0.05f,
                    (i - 3) * 1f
                );
                stone.transform.localScale = new Vector3(0.5f, 0.12f, 0.5f);
                stone.transform.localRotation = Quaternion.Euler(0, Random.Range(0, 360), 0);
                stone.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("PathStoneMat", new Color(0.45f, 0.4f, 0.35f));
            }

            return path;
        }

        /// <summary>
        /// Creates a simple camp structure (tent, crate, firepit) for abandoned research camp.
        /// </summary>
        public static GameObject CreateCampStructure()
        {
            var camp = new GameObject("CampStructure");
            camp.tag = "Environment";

            // Tent
            var tent = GameObject.CreatePrimitive(PrimitiveType.Capsule);
            tent.name = "Tent";
            tent.transform.parent = camp.transform;
            tent.transform.localPosition = new Vector3(0, 1.2f, 0);
            tent.transform.localScale = new Vector3(2.5f, 2.4f, 2.5f);
            tent.transform.localRotation = Quaternion.Euler(90, 0, 0);
            tent.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("TentMat", new Color(0.5f, 0.4f, 0.3f));

            // Crate
            var crate = GameObject.CreatePrimitive(PrimitiveType.Cube);
            crate.name = "Crate";
            crate.transform.parent = camp.transform;
            crate.transform.localPosition = new Vector3(2f, 0.4f, 0);
            crate.transform.localScale = new Vector3(0.8f, 0.8f, 0.8f);
            crate.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("CrateMat", new Color(0.4f, 0.3f, 0.2f));

            // Firepit
            var firepit = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            firepit.name = "Firepit";
            firepit.transform.parent = camp.transform;
            firepit.transform.localPosition = new Vector3(-2f, 0.1f, 0);
            firepit.transform.localScale = new Vector3(1f, 0.1f, 1f);
            firepit.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("FirepitMat", new Color(0.15f, 0.1f, 0.05f));

            var collider = camp.AddComponent<BoxCollider>();
            collider.size = new Vector3(5f, 3f, 5f);
            collider.center = Vector3.up * 1.5f;

            return camp;
        }

        /// <summary>
        /// Creates ancient ruin structure (stone pillars, archway).
        /// </summary>
        public static GameObject CreateAncientRuin()
        {
            var ruin = new GameObject("AncientRuin");
            ruin.tag = "Environment";

            // Central pillar
            var pillar = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pillar.name = "Pillar";
            pillar.transform.parent = ruin.transform;
            pillar.transform.localPosition = new Vector3(0, 2.5f, 0);
            pillar.transform.localScale = new Vector3(1f, 5f, 1f);
            pillar.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("RuinStoneMat", new Color(0.4f, 0.38f, 0.35f));

            // Archway pieces
            for (int i = 0; i < 3; i++)
            {
                var arch = GameObject.CreatePrimitive(PrimitiveType.Cube);
                arch.name = $"Arch_{i}";
                arch.transform.parent = ruin.transform;
                if (i == 0)
                {
                    arch.transform.localPosition = new Vector3(-2.5f, 2.5f, 0);
                    arch.transform.localScale = new Vector3(0.6f, 3f, 2f);
                }
                else if (i == 1)
                {
                    arch.transform.localPosition = new Vector3(2.5f, 2.5f, 0);
                    arch.transform.localScale = new Vector3(0.6f, 3f, 2f);
                }
                else
                {
                    arch.transform.localPosition = new Vector3(0, 4.5f, 0);
                    arch.transform.localScale = new Vector3(5.5f, 0.6f, 2f);
                }
                arch.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("RuinStoneMat", new Color(0.38f, 0.36f, 0.33f));
            }

            var collider = ruin.AddComponent<BoxCollider>();
            collider.size = new Vector3(6f, 5f, 4f);
            collider.center = Vector3.up * 2.5f;

            return ruin;
        }

        /// <summary>
        /// Creates supply cave entrance.
        /// </summary>
        public static GameObject CreateSupplyCave()
        {
            var cave = new GameObject("SupplyCave");
            cave.tag = "Environment";

            // Cave entrance arch
            var entrance = GameObject.CreatePrimitive(PrimitiveType.Cube);
            entrance.name = "Entrance";
            entrance.transform.parent = cave.transform;
            entrance.transform.localPosition = new Vector3(0, 2.5f, 0);
            entrance.transform.localScale = new Vector3(4f, 3.5f, 1f);
            entrance.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("CaveRockMat", new Color(0.25f, 0.22f, 0.2f));

            // Interior hint (darkness)
            var interior = GameObject.CreatePrimitive(PrimitiveType.Cube);
            interior.name = "Interior";
            interior.transform.parent = cave.transform;
            interior.transform.localPosition = new Vector3(0, 1.5f, 2f);
            interior.transform.localScale = new Vector3(3f, 2.5f, 4f);
            interior.GetComponent<Renderer>().material = IslandZeroMaterials.CreateUnlitMaterial("CaveDarkMat", new Color(0.02f, 0.02f, 0.03f));

            var collider = cave.AddComponent<BoxCollider>();
            collider.size = new Vector3(5f, 4f, 6f);
            collider.center = new Vector3(0, 2f, 1.5f);

            return cave;
        }

        /// <summary>
        /// Creates mysterious glowing seed shrine.
        /// </summary>
        public static GameObject CreateSeedShrine()
        {
            var shrine = new GameObject("SeedShrine");
            shrine.tag = "Environment";

            // Base platform
            var baseObj = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            baseObj.name = "Base";
            baseObj.transform.parent = shrine.transform;
            baseObj.transform.localPosition = new Vector3(0, 0.2f, 0);
            baseObj.transform.localScale = new Vector3(3f, 0.4f, 3f);
            baseObj.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("ShrineBaseMat", new Color(0.3f, 0.28f, 0.25f));

            // Central pedestal
            var pedestal = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
            pedestal.name = "Pedestal";
            pedestal.transform.parent = shrine.transform;
            pedestal.transform.localPosition = new Vector3(0, 1.2f, 0);
            pedestal.transform.localScale = new Vector3(0.8f, 2f, 0.8f);
            pedestal.GetComponent<Renderer>().material = IslandZeroMaterials.CreateLitMaterial("ShrinePedestalMat", new Color(0.25f, 0.23f, 0.2f));

            // Glowing orb on top (visual only, not collectible)
            var orb = GameObject.CreatePrimitive(PrimitiveType.Sphere);
            orb.name = "ShrineOrb";
            orb.transform.parent = shrine.transform;
            orb.transform.localPosition = new Vector3(0, 2.5f, 0);
            orb.transform.localScale = Vector3.one * 0.6f;
            var orbMat = IslandZeroMaterials.CreateEmissiveMaterial("ShrineOrbMat", new Color(0.2f, 1f, 0.4f), new Color(0.2f, 1f, 0.4f), 5f);
            orb.GetComponent<Renderer>().material = orbMat;

            // Add subtle light
            var light = orb.AddComponent<Light>();
            light.type = LightType.Point;
            light.color = new Color(0.2f, 1f, 0.4f);
            light.range = 5f;
            light.intensity = 1.5f;

            var collider = shrine.AddComponent<SphereCollider>();
            collider.radius = 3.5f;
            collider.center = Vector3.up * 1.5f;

            return shrine;
        }

        /// <summary>
        /// Creates a small lake with water plane.
        /// </summary>
        public static GameObject CreateLake()
        {
            var lake = new GameObject("Lake");
            lake.tag = "Environment";

            var waterPlane = GameObject.CreatePrimitive(PrimitiveType.Plane);
            waterPlane.name = "WaterSurface";
            waterPlane.transform.parent = lake.transform;
            waterPlane.transform.localPosition = new Vector3(0, 0.1f, 0);
            waterPlane.transform.localScale = new Vector3(1.5f, 1f, 1.5f); // ~15m diameter

            var mat = IslandZeroMaterials.CreateTransparentMaterial("LakeWaterMat", new Color(0.1f, 0.3f, 0.55f, 0.7f));
            waterPlane.GetComponent<Renderer>().material = mat;

            // Remove collider from water
            var wc = waterPlane.GetComponent<Collider>();
            if (wc != null) UnityEngine.Object.DestroyImmediate(wc);

            var collider = lake.AddComponent<MeshCollider>();
            collider.convex = false;

            return lake;
        }
    }
}