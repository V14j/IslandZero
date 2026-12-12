using UnityEngine;

namespace IslandZero
{
    public enum AircraftPartType
    {
        Engine,
        Propeller,
        FuelTank,
        NavigationSystem,
        LandingGear
    }

    public class AircraftPart : Collectible
    {
        [SerializeField] protected AircraftPartType partType;
        [SerializeField] Material highlightMaterial;

        Renderer objectRenderer;
        Material originalMaterial;

        public AircraftPartType PartType
        {
            get => partType;
            set => partType = value;
        }

        protected override void Start()
        {
            base.Start();

            switch (partType)
            {
                case AircraftPartType.Engine:
                    collectibleName = "Engine Component";
                    description = "A damaged but salvageable aircraft engine.";
                    break;
                case AircraftPartType.Propeller:
                    collectibleName = "Propeller Blade";
                    description = "A bent propeller blade. Needs straightening.";
                    break;
                case AircraftPartType.FuelTank:
                    collectibleName = "Fuel Tank";
                    description = "An auxiliary fuel tank. Empty but intact.";
                    break;
                case AircraftPartType.NavigationSystem:
                    collectibleName = "Navigation Computer";
                    description = "The aircraft's navigation system. Screen is cracked.";
                    break;
                case AircraftPartType.LandingGear:
                    collectibleName = "Landing Gear Strut";
                    description = "A hydraulic landing gear strut. Slightly bent.";
                    break;
            }

            InteractionPrompt = $"Press E to collect {collectibleName}";

            objectRenderer = GetComponentInChildren<Renderer>();
            if (objectRenderer != null)
                originalMaterial = objectRenderer.material;

            var collider = GetComponent<Collider>();
            if (collider == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = Vector3.one;
            }
        }

        protected override void Update()
        {
            base.Update();

            if (highlightMaterial != null && objectRenderer != null && !collected)
            {
                float emission = Mathf.PingPong(Time.time * 2f, 1f);
                objectRenderer.material.SetColor("_EmissionColor", Color.yellow * emission);
            }
        }

        protected override void Collect(PlayerController player)
        {
            base.Collect(player);
            GameManager.Instance?.OnAircraftPartCollected(partType);
        }

        void OnDestroy()
        {
            if (objectRenderer != null && originalMaterial != null)
                objectRenderer.material = originalMaterial;
        }
    }
}