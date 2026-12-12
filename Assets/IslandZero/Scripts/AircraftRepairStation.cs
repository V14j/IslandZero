using UnityEngine;

namespace IslandZero
{
    public class AircraftRepairStation : MonoBehaviour, IInteractable
    {
        [SerializeField] Transform repairPoint;
        [SerializeField] GameObject aircraftModel;
        [SerializeField] protected GameObject[] partVisuals; // 5 parts in order: Engine, Propeller, FuelTank, NavigationSystem, LandingGear
        [SerializeField] ParticleSystem repairEffect;
        [SerializeField] AudioClip repairSound;
        [SerializeField] AudioClip completeSound;

        public Transform RepairPoint
        {
            get => repairPoint;
            set => repairPoint = value;
        }

        public GameObject[] PartVisuals
        {
            get => partVisuals;
            set => partVisuals = value;
        }

        public string InteractionPrompt => "Press E to repair aircraft";

        void Start()
        {
            if (repairPoint == null)
                repairPoint = transform;

            // Hide all part visuals initially
            if (partVisuals != null)
            {
                foreach (var visual in partVisuals)
                {
                    if (visual != null)
                        visual.SetActive(false);
                }
            }

            var collider = GetComponent<Collider>();
            if (collider == null)
            {
                var box = gameObject.AddComponent<BoxCollider>();
                box.isTrigger = true;
                box.size = new Vector3(5f, 3f, 5f);
                box.center = Vector3.up * 1.5f;
            }
        }

        public void Interact(PlayerController player)
        {
            var manager = GameManager.Instance;
            if (manager == null) return;

            if (manager.CanRepairAircraft())
            {
                StartRepairSequence();
            }
            else
            {
                manager.ShowMessage($"Still needed  /  {manager.GetMissingPartsCount()} parts    {10-manager.Seeds} seeds");
            }
        }

        void StartRepairSequence()
        {
            var manager = GameManager.Instance;
            manager.StartRepairSequence(this);
        }

        public void InstallPart(AircraftPartType partType, int index)
        {
            if (partVisuals != null && index >= 0 && index < partVisuals.Length && partVisuals[index] != null)
            {
                partVisuals[index].SetActive(true);
                if (repairEffect != null)
                {
                    repairEffect.transform.position = partVisuals[index].transform.position;
                    repairEffect.Play();
                }
                if (repairSound != null)
                    AudioSource.PlayClipAtPoint(repairSound, transform.position);
            }
        }

        public void CompleteRepair()
        {
            if (completeSound != null)
                AudioSource.PlayClipAtPoint(completeSound, transform.position);

            if (repairEffect != null)
            {
                repairEffect.transform.position = repairPoint.position;
                repairEffect.Play();
            }

            GameManager.Instance?.OnAircraftRepaired();
        }
    }
}
