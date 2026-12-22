using UnityEngine;
using UnityEngine.Rendering;

public class AmbienceParticles : MonoBehaviour
{
    [SerializeField] TableAmbience ambience;
    [SerializeField] Camera cam;
    [SerializeField] Material material;
    [SerializeField] float height = 0.3f;
    [SerializeField] int maxParticles = 120;
    [SerializeField] float dayRate = 4f;
    [SerializeField] float nightRate = 10f;
    [SerializeField] float sizePerZoom = 0.012f;
    [SerializeField] float driftPerZoom = 0.015f;
    [SerializeField] Color dayColor = new Color(1f, 0.95f, 0.75f, 0.35f);
    [SerializeField] Color nightColor = new Color(0.45f, 1f, 0.75f, 0.8f);

    ParticleSystem particles;
    float shownBlend = -1f;
    float shownZoom = -1f;
    float shownAspect = -1f;
    bool emitting;

    void Awake()
    {
        var go = new GameObject("Partículas no ar");
        go.transform.SetParent(transform, false);
        particles = go.AddComponent<ParticleSystem>();
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        ParticleSystem.MainModule main = particles.main;
        main.loop = true;
        main.playOnAwake = false;
        main.maxParticles = maxParticles;
        main.simulationSpace = ParticleSystemSimulationSpace.World;
        main.startLifetime = new ParticleSystem.MinMaxCurve(6f, 10f);
        main.startSpeed = 0f;

        ParticleSystem.ShapeModule shape = particles.shape;
        shape.shapeType = ParticleSystemShapeType.Box;

        ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.space = ParticleSystemSimulationSpace.World;
        velocity.x = new ParticleSystem.MinMaxCurve(-1f, 1f);
        velocity.y = new ParticleSystem.MinMaxCurve(0f, 0f);
        velocity.z = new ParticleSystem.MinMaxCurve(-1f, 1f);

        var fade = new Gradient();
        fade.SetKeys(
            new[] { new GradientColorKey(Color.white, 0f), new GradientColorKey(Color.white, 1f) },
            new[] { new GradientAlphaKey(0f, 0f), new GradientAlphaKey(1f, 0.25f), new GradientAlphaKey(1f, 0.75f), new GradientAlphaKey(0f, 1f) });
        ParticleSystem.ColorOverLifetimeModule colorOverLifetime = particles.colorOverLifetime;
        colorOverLifetime.enabled = true;
        colorOverLifetime.color = fade;

        var particleRenderer = go.GetComponent<ParticleSystemRenderer>();
        particleRenderer.sharedMaterial = material;
        particleRenderer.renderMode = ParticleSystemRenderMode.Billboard;
        particleRenderer.shadowCastingMode = ShadowCastingMode.Off;
        particleRenderer.receiveShadows = false;
    }

    void OnDisable()
    {
        particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        emitting = false;
    }

    void LateUpdate()
    {
        bool show = ambience.Active;
        if (show != emitting)
        {
            emitting = show;
            if (show) particles.Play();
            else particles.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        }
        if (!show) return;

        Vector3 center = cam.transform.position;
        particles.transform.position = new Vector3(center.x, height, center.z);

        float zoom = cam.orthographicSize;
        float aspect = cam.aspect;
        if (zoom != shownZoom || aspect != shownAspect)
        {
            shownZoom = zoom;
            shownAspect = aspect;
            float viewHeight = zoom * 2f;

            ParticleSystem.ShapeModule shape = particles.shape;
            shape.scale = new Vector3(viewHeight * aspect * 1.1f, 0.01f, viewHeight * 1.1f);

            ParticleSystem.MainModule main = particles.main;
            float size = viewHeight * sizePerZoom;
            main.startSize = new ParticleSystem.MinMaxCurve(size * 0.6f, size * 1.4f);

            ParticleSystem.VelocityOverLifetimeModule velocity = particles.velocityOverLifetime;
            velocity.xMultiplier = viewHeight * driftPerZoom;
            velocity.zMultiplier = viewHeight * driftPerZoom;
        }

        float blend = ambience.Blend;
        if (blend != shownBlend)
        {
            shownBlend = blend;
            ParticleSystem.MainModule main = particles.main;
            main.startColor = Color.Lerp(dayColor, nightColor, blend);
            ParticleSystem.EmissionModule emission = particles.emission;
            emission.rateOverTime = Mathf.Lerp(dayRate, nightRate, blend);
        }
    }
}
