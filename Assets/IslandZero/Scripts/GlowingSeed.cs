using UnityEngine;

namespace IslandZero
{
    public class GlowingSeed : Collectible
    {
        [SerializeField] public Light glowLight;
        [SerializeField] public ParticleSystem particles;
        [SerializeField] Color glowColor = new Color(0.2f, 1f, 0.4f);
        [SerializeField] float pulseSpeed = 3f;
        [SerializeField] float minIntensity = 1f;
        [SerializeField] float maxIntensity = 3f;

        protected override void Start()
        {
            base.Start();
            collectibleName = "Glowing Seed";
            description = "A mysterious pulsating seed. It feels warm to the touch.";

            if (glowLight == null)
                glowLight = GetComponentInChildren<Light>();

            if (glowLight != null)
            {
                glowLight.color = glowColor;
                glowLight.type = LightType.Point;
                glowLight.range = 3f;
            }

            if (particles == null)
                particles = GetComponentInChildren<ParticleSystem>();

            var collider = GetComponent<Collider>();
            if (collider == null)
            {
                var sphere = gameObject.AddComponent<SphereCollider>();
                sphere.isTrigger = true;
                sphere.radius = 0.5f;
            }
        }

        protected override void Update()
        {
            base.Update();

            if (glowLight != null && !collected)
            {
                float intensity = Mathf.Lerp(minIntensity, maxIntensity, (Mathf.Sin(Time.time * pulseSpeed) + 1f) * 0.5f);
                glowLight.intensity = intensity;
            }
        }
    }
}