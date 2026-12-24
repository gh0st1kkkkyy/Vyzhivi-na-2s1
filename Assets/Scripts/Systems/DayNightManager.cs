
using UnityEngine;

public class DayNightManager : MonoBehaviour
{
    [Header("References")]
    public GameClock gameClock;
    public Light sun;

    [Header("Moon Objects")]
    public GameObject bloodMoon;
    public GameObject bloodMoonVolume;

    [Header("Skyboxes")]
    public Material daySkybox;
    public Material nightSkybox;

    [Header("Day Settings")]
    public Color dayLightColor = new Color(1f, 0.88f, 0.7f);
    public float dayIntensity = 1f;
    public float dayAmbientIntensity = 1f;
    public Vector3 dayRotation = new Vector3(50f, -30f, 0f);

    [Header("Sunrise and Sunset Settings")]
    public Color transitionLightColor = new Color(1f, 0.55f, 0.32f);
    public float transitionIntensity = 0.65f;
    public float transitionAmbientIntensity = 0.65f;
    public Vector3 transitionRotation = new Vector3(8f, -30f, 0f);

    [Header("Night Settings")]
    public Color nightLightColor = new Color(0.35f, 0.12f, 0.2f);
    public float nightIntensity = 0.03f;
    public float nightAmbientIntensity = 0.08f;
    public Vector3 nightRotation = new Vector3(8f, -30f, 0f);

    private void Start()
    {
        if (gameClock == null || sun == null)
        {
            Debug.LogError("DayNightManager: не назначены ссылки!");
            enabled = false;
            return;
        }

        gameClock.OnMinuteChanged += UpdateLighting;

        UpdateLighting(
            gameClock.CurrentHour,
            gameClock.CurrentMinute
        );
    }

    private void OnDestroy()
    {
        if (gameClock != null)
            gameClock.OnMinuteChanged -= UpdateLighting;
    }

    private void UpdateLighting(int hour, int minute)
    {
        bool isTransition = hour == 8 || hour == 20;
        bool isDay = hour >= 9 && hour < 20;
        bool isNight = !isDay && !isTransition;

        if (isDay)
        {
            ApplyLighting(
                dayLightColor,
                dayIntensity,
                dayAmbientIntensity,
                dayRotation,
                daySkybox
            );
        }
        else if (isTransition)
        {
            ApplyLighting(
                transitionLightColor,
                transitionIntensity,
                transitionAmbientIntensity,
                transitionRotation,
                daySkybox
            );
        }
        else
        {
            ApplyLighting(
                nightLightColor,
                nightIntensity,
                nightAmbientIntensity,
                nightRotation,
                nightSkybox
            );
        }

        sun.enabled = !isNight;

        if (bloodMoon != null)
            bloodMoon.SetActive(isNight);

        if (bloodMoonVolume != null)
            bloodMoonVolume.SetActive(isNight);

        DynamicGI.UpdateEnvironment();
    }

    private void ApplyLighting(
        Color lightColor,
        float intensity,
        float ambientIntensity,
        Vector3 rotation,
        Material skybox)
    {
        sun.color = lightColor;
        sun.intensity = intensity;
        sun.transform.rotation = Quaternion.Euler(rotation);

        RenderSettings.skybox = skybox;
        RenderSettings.ambientIntensity = ambientIntensity;
    }
}
