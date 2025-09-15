using UnityEngine;
using UnityEngine.Rendering;


public class DayNightCycle : MonoBehaviour
{
    [Header("References")]
    [SerializeField] private Light sun;              // Directional Light

    [Header("Time")]
    [SerializeField, Range(0.1f, 60f)]
    private float dayLengthMinutes = 10f;           // durée d’un cycle 24h (en minutes réelles, à x1)
    [SerializeField, Range(0f, 24f)]
    private float startHour = 9f;                   // heure de départ
    [SerializeField] private float sunYaw = 0f;

    [Header("Speed")]
    [SerializeField] private float timeScale = 1f; 
    [SerializeField] private float fastForwardMultiplier = 10f; // multiplicateur quand Fast-Forward est actif
    private bool fastForward = false;

    [Header("Lighting")]
    [SerializeField] private float minIntensity = 0f;
    [SerializeField] private float maxIntensity = 1.2f;
    [SerializeField]
    private AnimationCurve intensityCurve =
        AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);
    [SerializeField] private Gradient sunColor;

    [Header("Ambient (optionnel)")]
    [SerializeField] private Color nightAmbient = new Color(0.02f, 0.03f, 0.08f);
    [SerializeField] private Color dayAmbient = new Color(0.6f, 0.6f, 0.7f);

    public float TimeOfDay { get; private set; }

    void OnValidate()
    {
        if (sun == null) sun = RenderSettings.sun;

        if (sunColor == null || sunColor.colorKeys.Length == 0)
        {
            var g = new Gradient();
            g.SetKeys(
                new[] {
                new GradientColorKey(new Color(0.06f,0.09f,0.20f), 0f),  // nuit
                new GradientColorKey(new Color(1.00f,0.58f,0.25f), 0.2f),// lever
                new GradientColorKey(new Color(1.00f,0.58f,0.25f), 0.8f),// coucher
                new GradientColorKey(new Color(1.00f,0.95f,0.85f), 1f),  // midi
                },
                new[] { new GradientAlphaKey(1f, 0f), new GradientAlphaKey(1f, 1f) }
            );
            sunColor = g;
        }
    }


    void Awake()
    {
        TimeOfDay = Mathf.Repeat(startHour, 24f);
        RenderSettings.ambientMode = AmbientMode.Flat;
    }

    void Update()
    {
        if (!sun) return;

        if (Input.GetKeyDown(KeyCode.Alpha1)) timeScale = 1f; //touche 1 pour x1
        if (Input.GetKeyDown(KeyCode.Alpha2)) timeScale = 5f; //2 pour x5
        if (Input.GetKeyDown(KeyCode.Alpha3)) timeScale = 20f; //3 pour x20

        // T pour activer Fast-Forward
        if (Input.GetKeyDown(KeyCode.T)) fastForward = !fastForward;

        float effectiveScale = timeScale * (fastForward ? fastForwardMultiplier : 1f);

        // --- Avance du temps ---
        float secondsInDay = dayLengthMinutes * 60f;                // durée d’un jour
        float hoursPerSecond = 24f / secondsInDay * effectiveScale; // accélération
        TimeOfDay = (TimeOfDay + hoursPerSecond * Time.deltaTime) % 24f;

        // --- Position/éclairage du soleil ---
        float elevationDeg = (TimeOfDay / 24f) * 360f - 90f;        // 6h=0°, 12h=90°, 18h=180°
        sun.transform.rotation = Quaternion.Euler(elevationDeg, sunYaw, 0f);

        float h = Mathf.Clamp01(Mathf.Sin(elevationDeg * Mathf.Deg2Rad)); // 0 à 1 selon la hauteur
        sun.intensity = Mathf.Lerp(minIntensity, maxIntensity, intensityCurve.Evaluate(h));
        sun.color = sunColor.Evaluate(h);
        sun.enabled = h > 0.01f;

        RenderSettings.ambientLight = Color.Lerp(nightAmbient, dayAmbient, h);



        // Luminosité de la skybox
        var sky = RenderSettings.skybox;
        if (sky)
        {
            if (sky.HasProperty("_Exposure"))
                sky.SetFloat("_Exposure", Mathf.Lerp(0.02f, 1.0f, h));

            if (sky.HasProperty("_SkyTint"))
                sky.SetColor("_SkyTint",
                    Color.Lerp(new Color(0.02f, 0.03f, 0.08f), Color.white, h));

            if (sky.HasProperty("_GroundColor"))
                sky.SetColor("_GroundColor",
                    Color.Lerp(new Color(0.01f, 0.01f, 0.03f), new Color(0.5f, 0.5f, 0.5f), h));

            DynamicGI.UpdateEnvironment();
        }

    }
}
