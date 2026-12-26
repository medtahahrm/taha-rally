using UnityEngine; using UnityEngine.Rendering; using UnityEngine.Rendering.Universal;

// Afternoon, sunset or night: sun, sky, haze, exposure and the cars' lights.
public class Atmosphere : MonoBehaviour
{
    public Light sun; public Volume look; public GameObject stars; public Light[] headlights; public Material lampMaterial, dustMaterial; public ReflectionProbe probe; public Transform follow; public bool winter; public GameObject aurora; public ParticleSystem flakes; Material sky; ColorAdjustments grade; Bloom bloom; int job = -1; float due; Color lamp0, dust0; bool got;
    public static readonly string[] Names = { "Afternoon", "Sunset", "Night" }; public int Now { get; private set; }
    public void Set(int k)
    {
        Now = k; if (!got) { got = true; sky = new Material(RenderSettings.skybox); RenderSettings.skybox = sky; look.profile.TryGet(out grade); look.profile.TryGet(out bloom); lamp0 = lampMaterial.GetColor("_EmissionColor"); dust0 = dustMaterial.GetColor("_BaseColor"); }
        float glare = k == 2 ? .10f : k == 1 ? .75f : 1; dustMaterial.SetColor("_BaseColor", new Color(dust0.r * glare, dust0.g * glare, dust0.b * glare, dust0.a * (k == 2 ? .55f : 1))); // headlights would turn thick dust into a white wall
        Color C(float r, float g, float b) => new(r, g, b); bool night = k == 2; stars.SetActive(night);
        void All(Vector3 rot, Color sunC, float sunI, float atm, float exp, Color tint, Color up, Color mid, Color low, Color fog, float dens, float ev, float blo) { sun.transform.rotation = Quaternion.Euler(rot); sun.color = sunC; sun.intensity = sunI; sky.SetFloat("_AtmosphereThickness", atm); sky.SetFloat("_Exposure", exp); sky.SetColor("_SkyTint", tint); RenderSettings.ambientSkyColor = up; RenderSettings.ambientEquatorColor = mid; RenderSettings.ambientGroundColor = low; RenderSettings.fogColor = fog; RenderSettings.fogDensity = dens; if (grade) grade.postExposure.value = ev; if (bloom) bloom.intensity.value = blo; }
        if (aurora) aurora.SetActive(night);
        if (winter && k == 0) All(new(17, 128, 0), C(1, .88f, .72f), 2.0f, .80f, 1.35f, C(.42f, .45f, .50f), C(.60f, .68f, .82f), C(.60f, .64f, .71f), C(.54f, .57f, .63f), C(.76f, .82f, .89f), .0042f, .62f, .30f);
        else if (winter && k == 1) All(new(7, 118, 0), C(1, .52f, .30f), 2.1f, 1.25f, 1.05f, C(.50f, .42f, .46f), C(.32f, .35f, .56f), C(.46f, .37f, .44f), C(.28f, .28f, .40f), C(.82f, .57f, .53f), .0050f, .35f, .50f);
        else if (winter) All(new(38, 215, 0), C(.50f, .72f, .95f), .22f, .35f, .10f, C(.28f, .38f, .52f), C(.030f, .075f, .080f), C(.022f, .045f, .055f), C(.018f, .032f, .042f), C(.012f, .030f, .038f), .0060f, .75f, .45f);
        else if (k == 0) All(new(27, 128, 0), C(1, .90f, .76f), 2.1f, .72f, 1.45f, C(.40f, .42f, .46f), C(.66f, .74f, .86f), C(.56f, .58f, .54f), C(.26f, .24f, .17f), C(.66f, .72f, .76f), .0030f, .75f, .35f);
        else if (k == 1) All(new(8.5f, 118, 0), C(1, .60f, .30f), 2.6f, 1.25f, 1.25f, C(.50f, .40f, .40f), C(.46f, .46f, .62f), C(.62f, .46f, .36f), C(.24f, .19f, .14f), C(.86f, .60f, .42f), .0044f, .70f, .55f);
        else All(new(38, 215, 0), C(.52f, .66f, 1), .30f, .35f, .10f, C(.30f, .36f, .55f), C(.055f, .075f, .13f), C(.035f, .045f, .07f), C(.015f, .016f, .018f), C(.018f, .026f, .045f), .0060f, 1.05f, .45f);
        sky.SetFloat("_SunSize", night ? .02f : .035f); foreach (var l in headlights) l.enabled = k > 0; if (k == 1) foreach (var l in headlights) l.intensity = l.name.Contains("Rival") ? 40 : l.name.Contains("Main") ? 80 : 300; else foreach (var l in headlights) l.intensity = l.name.Contains("Rival") ? 140 : l.name.Contains("Main") ? 750 : 2400;
        if (winter) foreach (var l in headlights) l.intensity *= .42f; /* snow throws back far more light than gravel */
        lampMaterial.SetColor("_EmissionColor", night ? new Color(9, 8.6f, 7.6f) : k == 1 ? new Color(3, 2.8f, 2.4f) : lamp0); DynamicGI.UpdateEnvironment(); job = -1;
    }
    void OnDestroy() { if (got) { lampMaterial.SetColor("_EmissionColor", lamp0); dustMaterial.SetColor("_BaseColor", dust0); } }
    void LateUpdate() { if (flakes && Camera.main) { var c = Camera.main.transform; flakes.transform.position = c.position + Vector3.up * 3.5f + (follow ? follow.GetComponent<Rigidbody>().linearVelocity * .55f : Vector3.zero); } if (!probe || !follow) return; if (job == -1 || Time.unscaledTime > due && probe.IsFinishedRendering(job)) { due = Time.unscaledTime + .3f; probe.transform.position = follow.position + Vector3.up * 1.6f; job = probe.RenderProbe(); } }
}
