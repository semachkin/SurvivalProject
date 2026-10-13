using System.Collections;
using System.Collections.Generic;
using UnityEngine;

[ExecuteAlways]
public class SunBehaviour : MonoBehaviour
{
    public Light Sun;
    public Light Moon;

    public float sunTime, nightTime;

    public float lightFadeTime;

    [Range(0, 2)]
    public float maxSunIntensity;
    [Range(0, 2)]
    public float maxMoonIntensity;

    public float dayTime => sunTime + nightTime;

    public Color daySkyColor, nightSkyColor;
    public Color dayEquatorColor, nightEquatorColor;

    [Range(0, 1)]
    public float localTime;
    public float timeSpeed = 1;

    public float sunAngle;

    public bool isDay;

    float dayCount;
    public float DayCount => dayCount;

    void Start()
    {

    }

    void Update()
    {
        if (Application.isPlaying)
        {
            localTime += Time.deltaTime * timeSpeed/dayTime;
            if (localTime > 1)
            {
                dayCount += Mathf.Floor(localTime);

                localTime = localTime % 1;
            }
        }

        isDay = localTime <= (sunTime/dayTime);

        if (Sun == null || Moon == null) return;

        float angle;
        float realTime = localTime * dayTime;

        if (isDay)
        {
            angle = (realTime / sunTime) * 180;
            Sun.intensity = maxSunIntensity;
        }
        else
        {
            float realNightTime = realTime - sunTime;

            angle = realNightTime/nightTime * 180 + 180;

            float fade = realNightTime < nightTime * 0.5f ? Mathf.Clamp01(realNightTime/lightFadeTime) : Mathf.Clamp01((nightTime - realNightTime)/lightFadeTime);

            Sun.intensity = Mathf.Lerp(maxSunIntensity, 0, fade);
        }

        Moon.intensity = (1 - Sun.intensity/maxSunIntensity) * maxMoonIntensity;

        Quaternion offset = Quaternion.AngleAxis(sunAngle, Vector3.up);

        Sun.transform.rotation = Quaternion.AngleAxis(angle, Vector3.right) * offset;
        Moon.transform.rotation = Quaternion.AngleAxis(angle + 180 , Vector3.right) * offset;

        RenderSettings.ambientSkyColor = Color.Lerp(nightSkyColor, daySkyColor, Sun.intensity);
        RenderSettings.ambientEquatorColor = Color.Lerp(nightEquatorColor, dayEquatorColor, Sun.intensity);
    }
}
