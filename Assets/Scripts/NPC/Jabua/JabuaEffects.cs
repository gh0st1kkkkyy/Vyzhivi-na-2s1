using UnityEngine;
using UnityEngine.Rendering;
using UnityEngine.AI;

[RequireComponent(typeof(AudioSource))]
[RequireComponent(typeof(NavMeshAgent))]
public class JabuaEffects : MonoBehaviour
{
    [Header("Sound Clips")]
    [SerializeField] private AudioClip creeperSound;
    [SerializeField] private AudioClip jabuaShoutSound;
    [SerializeField] private AudioClip fartSound;
    [SerializeField] private AudioClip stepsSound;
    [SerializeField] private AudioClip smellSound;

    [Header("Audio Volume")]
    [Range(0f, 1f)]
    [SerializeField] private float audioVolume = 1f;

    [SerializeField] private float shoutVolume = 1.5f;

    [Header("Footsteps")]
    [SerializeField] private float stepInterval = 0.55f;
    [SerializeField] private float movementThreshold = 0.15f;

    [Header("Random Events")]
    [SerializeField] private float minCreeperInterval = 35f;
    [SerializeField] private float maxCreeperInterval = 75f;

    [SerializeField] private float minShoutInterval = 60f;
    [SerializeField] private float maxShoutInterval = 120f;

    [SerializeField] private float minFartInterval = 30f;
    [SerializeField] private float maxFartInterval = 65f;

    [Header("Smell")]
    [SerializeField]
    private Color smellColor =
        new Color(0.35f, 0.8f, 0.12f, 0.35f);

    [SerializeField] private float normalSmellRadius = 0.65f;
    [SerializeField] private float strongSmellRadius = 1.8f;
    [SerializeField] private float normalEmission = 5f;
    [SerializeField] private float strongEmission = 24f;
    [SerializeField] private float strongSmellDuration = 9f;

    [Header("Particles")]
    [SerializeField] private int particleCount = 18;
    [SerializeField] private float particleLifetime = 3f;
    [SerializeField] private float particleSpeed = 0.18f;

    private AudioSource audioSource;
    private NavMeshAgent agent;

    private ParticleSystem smellParticles;
    private Material particleMaterial;
    private Texture2D particleTexture;

    private float stepTimer;
    private float creeperTimer;
    private float shoutTimer;
    private float fartTimer;
    private float strongSmellTimer;

    private bool wasMoving;

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        agent = GetComponent<NavMeshAgent>();

        audioSource.playOnAwake = false;
        audioSource.spatialBlend = 1f;
        audioSource.volume = audioVolume;
        audioSource.minDistance = 2f;
        audioSource.maxDistance = 12f;

        CreateSmellParticles();

        ResetCreeperTimer();
        ResetShoutTimer();
        ResetFartTimer();
    }

    private void Update()
    {
        UpdateFootsteps();
        UpdateRandomEvents();

        if (strongSmellTimer > 0f)
            strongSmellTimer -= Time.deltaTime;

        UpdateSmell();
    }

    // -------------------------
    // FOOTSTEPS
    // -------------------------

    private void UpdateFootsteps()
    {
        if (agent == null || stepsSound == null)
            return;

        bool moving =
            !agent.isStopped &&
            agent.velocity.sqrMagnitude >
            movementThreshold * movementThreshold;

        if (!moving)
        {
            stepTimer = 0f;
            wasMoving = false;
            return;
        }

        if (!wasMoving)
        {
            stepTimer = 0f;
            wasMoving = true;
        }

        stepTimer -= Time.deltaTime;

        if (stepTimer <= 0f)
        {
            audioSource.PlayOneShot(stepsSound);
            stepTimer = stepInterval;
        }
    }

    // -------------------------
    // RANDOM EVENTS
    // -------------------------

    private void UpdateRandomEvents()
    {
        creeperTimer -= Time.deltaTime;

        if (creeperTimer <= 0f)
        {
            PlayCreeperSound();
            ResetCreeperTimer();
        }

        shoutTimer -= Time.deltaTime;

        if (shoutTimer <= 0f)
        {
            PlayJabuaShout();
            ResetShoutTimer();
        }

        fartTimer -= Time.deltaTime;

        if (fartTimer <= 0f)
        {
            PlayFart();
            ResetFartTimer();
        }
    }

    private void ResetCreeperTimer()
    {
        creeperTimer = Random.Range(
            minCreeperInterval,
            maxCreeperInterval
        );
    }

    private void ResetShoutTimer()
    {
        shoutTimer = Random.Range(
            minShoutInterval,
            maxShoutInterval
        );
    }

    private void ResetFartTimer()
    {
        fartTimer = Random.Range(
            minFartInterval,
            maxFartInterval
        );
    }

    private void PlayCreeperSound()
    {
        if (creeperSound != null)
            audioSource.PlayOneShot(creeperSound);
    }

    private void PlayJabuaShout()
    {
        if (jabuaShoutSound != null)
        {
            audioSource.PlayOneShot(
                jabuaShoutSound,
                shoutVolume
            );
        }
    }

    // -------------------------
    // FART AND STRONG SMELL
    // -------------------------

    private void PlayFart()
    {
        if (fartSound != null)
            audioSource.PlayOneShot(fartSound);

        PlayStrongSmell();
    }

    private void PlayStrongSmell()
    {
        strongSmellTimer = strongSmellDuration;

        if (smellSound != null)
            audioSource.PlayOneShot(smellSound);

        if (smellParticles != null)
            smellParticles.Emit(particleCount);
    }

    // Можно вызвать вручную из другого скрипта.
    public void PlayFartManually()
    {
        PlayFart();
    }

    // -------------------------
    // PARTICLES
    // -------------------------

    private void CreateSmellParticles()
    {
        GameObject particleObject =
            new GameObject("Jabua_Smell_Effect");

        particleObject.transform.SetParent(transform, false);
        particleObject.transform.localPosition =
            new Vector3(0f, 0.65f, 0f);

        smellParticles =
            particleObject.AddComponent<ParticleSystem>();

        var main = smellParticles.main;
        main.loop = true;
        main.playOnAwake = true;
        main.startLifetime = particleLifetime;
        main.startSpeed = particleSpeed;
        main.startSize =
            new ParticleSystem.MinMaxCurve(0.15f, 0.4f);

        main.startColor = Color.white;
        main.simulationSpace =
            ParticleSystemSimulationSpace.World;

        main.maxParticles = Mathf.Max(1, particleCount) * 8;

        var emission = smellParticles.emission;
        emission.rateOverTime = normalEmission;

        var shape = smellParticles.shape;
        shape.shapeType = ParticleSystemShapeType.Sphere;
        shape.radius = normalSmellRadius;

        var velocity = smellParticles.velocityOverLifetime;
        velocity.enabled = true;
        velocity.x = new ParticleSystem.MinMaxCurve(0f);
        velocity.y = new ParticleSystem.MinMaxCurve(0.2f);
        velocity.z = new ParticleSystem.MinMaxCurve(0f);

        var color = smellParticles.colorOverLifetime;
        color.enabled = true;

        Gradient gradient = new Gradient();

        gradient.SetKeys(
            new[]
            {
                new GradientColorKey(smellColor, 0f),
                new GradientColorKey(smellColor, 1f)
            },
            new[]
            {
                new GradientAlphaKey(0f, 0f),
                new GradientAlphaKey(0.35f, 0.2f),
                new GradientAlphaKey(0f, 1f)
            }
        );

        color.color = gradient;

        var renderer =
            particleObject.GetComponent<ParticleSystemRenderer>();

        CreateSoftParticleMaterial();

        if (particleMaterial != null)
            renderer.sharedMaterial = particleMaterial;

        renderer.renderMode =
            ParticleSystemRenderMode.Billboard;

        renderer.sortMode =
            ParticleSystemSortMode.Distance;

        smellParticles.Play();
    }

    private void CreateSoftParticleMaterial()
    {
        const int textureSize = 64;

        particleTexture = new Texture2D(
            textureSize,
            textureSize,
            TextureFormat.RGBA32,
            false,
            true
        );

        particleTexture.name = "Jabua_Soft_Smell_Texture";
        particleTexture.wrapMode = TextureWrapMode.Clamp;
        particleTexture.filterMode = FilterMode.Bilinear;
        particleTexture.anisoLevel = 1;

        Color[] pixels = new Color[textureSize * textureSize];

        for (int y = 0; y < textureSize; y++)
        {
            for (int x = 0; x < textureSize; x++)
            {
                float u = (x + 0.5f) / textureSize * 2f - 1f;
                float v = (y + 0.5f) / textureSize * 2f - 1f;
                float distance = Mathf.Sqrt(u * u + v * v);

                // Плавное затухание от центра к краям.
                float edge = Mathf.Clamp01(1f - distance);
                float alpha = edge * edge * (3f - 2f * edge);
                alpha *= 0.85f;

                pixels[y * textureSize + x] =
                    new Color(1f, 1f, 1f, alpha);
            }
        }

        particleTexture.SetPixels(pixels);
        particleTexture.Apply(false, false);

        Shader shader = Shader.Find(
            "Universal Render Pipeline/Particles/Unlit"
        );

        if (shader == null)
        {
            Debug.LogError(
                "JabuaEffects: URP Particles Unlit shader is unavailable.",
                this
            );

            return;
        }

        particleMaterial = new Material(shader)
        {
            name = "Jabua_Smell_Material",
            renderQueue = (int)RenderQueue.Transparent
        };

        if (particleMaterial.HasProperty("_BaseMap"))
            particleMaterial.SetTexture("_BaseMap", particleTexture);

        if (particleMaterial.HasProperty("_MainTex"))
            particleMaterial.SetTexture("_MainTex", particleTexture);

        if (particleMaterial.HasProperty("_BaseColor"))
            particleMaterial.SetColor("_BaseColor", Color.white);

        if (particleMaterial.HasProperty("_Color"))
            particleMaterial.SetColor("_Color", Color.white);

        // Прозрачное смешивание Alpha Blending.
        SetMaterialFloat("_Surface", 1f);
        SetMaterialFloat("_Blend", 0f);
        SetMaterialFloat("_BlendOp", (float)BlendOp.Add);
        SetMaterialFloat("_SrcBlend", (float)BlendMode.SrcAlpha);
        SetMaterialFloat("_DstBlend", (float)BlendMode.OneMinusSrcAlpha);
        SetMaterialFloat("_SrcBlendAlpha", (float)BlendMode.One);
        SetMaterialFloat("_DstBlendAlpha", (float)BlendMode.OneMinusSrcAlpha);
        SetMaterialFloat("_ZWrite", 0f);
        SetMaterialFloat("_AlphaClip", 0f);

        particleMaterial.SetOverrideTag(
            "RenderType",
            "Transparent"
        );

        particleMaterial.EnableKeyword(
            "_SURFACE_TYPE_TRANSPARENT"
        );

        particleMaterial.DisableKeyword("_ALPHATEST_ON");
        particleMaterial.DisableKeyword("_ALPHAPREMULTIPLY_ON");

        particleMaterial.renderQueue =
            (int)RenderQueue.Transparent;
    }

    private void SetMaterialFloat(
        string propertyName,
        float value)
    {
        if (particleMaterial != null &&
            particleMaterial.HasProperty(propertyName))
        {
            particleMaterial.SetFloat(propertyName, value);
        }
    }

    // -------------------------
    // SMELL UPDATE
    // -------------------------

    private void UpdateSmell()
    {
        if (smellParticles == null)
            return;

        bool strong = strongSmellTimer > 0f;

        float targetRadius = strong
            ? strongSmellRadius
            : normalSmellRadius;

        float targetEmission = strong
            ? strongEmission
            : normalEmission;

        var shape = smellParticles.shape;

        shape.radius = Mathf.Lerp(
            shape.radius,
            targetRadius,
            Time.deltaTime * 2f
        );

        var emission = smellParticles.emission;

        emission.rateOverTime = Mathf.Lerp(
            emission.rateOverTime.constant,
            targetEmission,
            Time.deltaTime * 2f
        );
    }

    private void OnDestroy()
    {
        if (particleMaterial != null)
            Destroy(particleMaterial);

        if (particleTexture != null)
            Destroy(particleTexture);
    }
}