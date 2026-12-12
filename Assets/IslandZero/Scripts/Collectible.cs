using UnityEngine;

namespace IslandZero
{
    public abstract class Collectible : MonoBehaviour, IInteractable
    {
        [SerializeField] protected string collectibleName;
        [SerializeField] protected string description;
        [SerializeField] protected AudioClip collectSound;
        [SerializeField] protected float rotationSpeed = 90f;
        [SerializeField] protected float bobHeight = 0.2f;
        [SerializeField] protected float bobSpeed = 1.5f;

        protected Vector3 startPosition;
        protected bool collected = false;

        public string CollectibleName => collectibleName;
        public string Description => description;
        public bool IsCollected => collected;

        public virtual string InteractionPrompt { get; protected set; } = "";

        protected virtual void Start()
        {
            startPosition = transform.position;
            var collider = GetComponent<Collider>();
            if (collider != null)
                collider.isTrigger = true;

            if (string.IsNullOrEmpty(InteractionPrompt))
                InteractionPrompt = $"Press E to collect {collectibleName}";
        }

        protected virtual void Update()
        {
            if (collected) return;

            transform.Rotate(0f, rotationSpeed * Time.deltaTime, 0f);
            transform.position = startPosition + Vector3.up * Mathf.Sin(Time.time * bobSpeed) * bobHeight;
        }

        public virtual void Interact(PlayerController player)
        {
            if (collected) return;
            Collect(player);
        }

        protected virtual void Collect(PlayerController player)
        {
            collected = true;
            if (collectSound != null)
                AudioSource.PlayClipAtPoint(collectSound, transform.position);

            GameManager.Instance?.OnCollectibleCollected(this);
            gameObject.SetActive(false);
        }
    }
}