
using UnityEngine;

public class SparkEffect : MonoBehaviour
{
    [Header("âŒâ‘ÇÃParticle System")]
    [SerializeField] private ParticleSystem sparkParticle;

    [Header("âŒâ‘ÇÃê›íË")]
    [SerializeField] private int sparkCount = 30;
    [SerializeField] private float startLifetime = 0.2f;
    [SerializeField] private float startSpeed = 2f;
    [SerializeField] private float startSize = 0.01f;

    [Header("êF")]
    [SerializeField] private Color sparkColor = new Color(1f, 0.45f, 0.05f);

    [Header("í‚é~Ç‹Ç≈ÇÃéûä‘")]
    [SerializeField] private float stopDelay = 2f;

    private void Awake()
    {
        SetupParticle();
    }

    private void SetupParticle()
    {

        sparkParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);

        var main = sparkParticle.main;
        main.playOnAwake = false;
        main.loop = false;
        main.duration = 0.1f;
        main.startLifetime = startLifetime;
        main.startSpeed = startSpeed;
        main.startSize = startSize;
        main.startColor = sparkColor;
        main.simulationSpace = ParticleSystemSimulationSpace.World;

        var emission = sparkParticle.emission;
        emission.rateOverTime = 0f;
        emission.SetBursts(new ParticleSystem.Burst[]
        {
            new ParticleSystem.Burst(0f, (short)sparkCount)
        });

        var shape = sparkParticle.shape;
        shape.enabled = true;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = 0.0001f;

        var trails = sparkParticle.trails;
        trails.enabled = true;
        trails.lifetime = 0.2f;

        var renderer = sparkParticle.GetComponent<ParticleSystemRenderer>();
        renderer.renderMode = ParticleSystemRenderMode.None;

    }

    // âŒâ‘Ççƒê∂
    public void Play()
    {
        if (sparkParticle == null) return;

        CancelInvoke(nameof(Stop));

        sparkParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
        sparkParticle.Play(true);

        Invoke(nameof(Stop), stopDelay);
    }

    // âŒâ‘Çí‚é~
    public void Stop()
    {
        if (sparkParticle == null) return;

        CancelInvoke(nameof(Stop));

        sparkParticle.Stop(true, ParticleSystemStopBehavior.StopEmittingAndClear);
    }
}
