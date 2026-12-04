// USO DE IA: archivo modificado con asistencia de Claude (Anthropic). Se quito el Rigidbody: alterna fuerzas y gravedad sobre el motor de particulas; soporta varios puntos por fuerza y el mando.
// Las lineas marcadas con [IA] fueron agregadas con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using UnityEngine;
using TMPro;
using UnityEngine.UI;

public class PhysicsPropertyManager : MonoBehaviour
{
    // ─── ORIGINAL — no se tocó nada ───────────────────────────────────────────

    [Tooltip("The keyboard button to toggle the time scale.")]
    public KeyCode timeScaleKey = KeyCode.Z;
    [Tooltip("The altered time scale.")]
    public float timeScale;
    [Tooltip("The UI text to show the time key button.")]
    public TextMeshProUGUI timeKeyText;
    [Tooltip("The UI image for the time mode.")]
    public Image timeImage;

    [Space]
    [Tooltip("The keyboard button to toggle the gravity.")]
    public KeyCode gravityKey = KeyCode.X;
    [Tooltip("The alterated gravity vector.")]
    public Vector3 fakeGravity;
    [Tooltip("The UI text to show the gravity key button.")]
    public TextMeshProUGUI gravityKeyText;
    [Tooltip("The UI image for the gravity changed mode.")]
    public Image gravityOnImage;
    [Tooltip("The UI image for the gravity default mode.")]
    public Image gravityOffImage;
    [Tooltip("Post Process manager")]
    public PostProcessManager postProcessManager;
    [Tooltip("The Audio Controller")]
    public AudioController audioController;

    bool timeToggle;
    bool gravityToggle;
    float defaultTimeScale;
    float defaultFixedDeltaTime;
    Vector3 defaultGravity;

    // ─── NUEVO — Fuerzas generadoras ──────────────────────────────────────────

    [Header("── VIENTO ──────────────────────────────")]
    [Tooltip("Tecla para activar/desactivar el viento.")]
    public KeyCode vientoKey = KeyCode.H;
    public TextMeshProUGUI vientoKeyText;
    public Image vientoOnImage;
    public Image vientoOffImage;

    [Header("── EXPLOSIÓN ───────────────────────────")]
    [Tooltip("Tecla para detonar la explosión.")]
    public KeyCode explosionKey = KeyCode.J;
    public TextMeshProUGUI explosionKeyText;
    public Image explosionImage;

    [Header("── MAGNETISMO ──────────────────────────")]
    [Tooltip("Tecla para activar/desactivar el magnetismo.")]
    public KeyCode magnetismoKey = KeyCode.K;
    public TextMeshProUGUI magnetismoKeyText;
    public Image magnetismoOnImage;
    public Image magnetismoOffImage;

    [Header("── VÓRTICE ─────────────────────────────")]
    [Tooltip("Tecla para activar/desactivar el vórtice.")]
    public KeyCode vorticeKey = KeyCode.L;
    public TextMeshProUGUI vorticeKeyText;
    public Image vorticeOnImage;
    public Image vorticeOffImage;

    [Header("── REPULSIÓN ───────────────────────────")]
    [Tooltip("Tecla para activar/desactivar la repulsión.")]
    public KeyCode repulsionKey = KeyCode.N;
    public TextMeshProUGUI repulsionKeyText;
    public Image repulsionOnImage;
    public Image repulsionOffImage;

    // Parámetros de cada fuerza — ajustables desde el Inspector
    [Header("Parámetros — Viento")]
    public Vector3 windDirection = Vector3.right;
    public float windStrength = 10f;
    public float windTurbulence = 2f;

    [Header("Parámetros — Explosión")]
    public float explosionStrength = 15f;
    public float explosionRadius = 8f;

    [Header("Parámetros — Magnetismo")]
    public float magnetismoG = 20f;
    public float magnetismoRadius = 8f;

    [Header("Parámetros — Vórtice")]
    public float vorticeTangential = 15f;
    public float vorticeRadius = 7f;
    public float vorticeLift = 3f;

    [Header("Parámetros — Repulsión")]
    public float repulsionStrength = 30f;
    public float repulsionRadius = 6f;

    // Toggles internos de fuerzas
    bool vientoToggle;
    bool magnetismoToggle;
    bool vorticeToggle;
    bool repulsionToggle;

    // Estado de solo lectura para el panel de sliders
    public bool VientoActivo => vientoToggle;
    public bool MagnetismoActivo => magnetismoToggle;
    public bool VorticeActivo => vorticeToggle;
    public bool RepulsionActivo => repulsionToggle;
    public float UltimaExplosion { get; private set; } = -999f;

    // Constantes Perlin para viento
    const float OFFSET_X = 0f;
    const float OFFSET_Y = 31.41f;
    const float OFFSET_Z = 72.83f;

    // ─── START ────────────────────────────────────────────────────────────────

    void Start()
    {
        // Original
        defaultTimeScale      = Time.timeScale;
        defaultFixedDeltaTime = Time.fixedDeltaTime;
        defaultGravity        = Physics.gravity;
        timeKeyText.text    = timeScaleKey.ToString().ToUpper();
        gravityKeyText.text = gravityKey.ToString().ToUpper();
        setTimeImage(timeToggle);
        setGravityImages(gravityToggle);

        // Textos de teclas nuevas
        if (vientoKeyText)     vientoKeyText.text     = vientoKey.ToString().ToUpper();
        if (explosionKeyText)  explosionKeyText.text   = explosionKey.ToString().ToUpper();
        if (magnetismoKeyText) magnetismoKeyText.text  = magnetismoKey.ToString().ToUpper();
        if (vorticeKeyText)    vorticeKeyText.text     = vorticeKey.ToString().ToUpper();
        if (repulsionKeyText)  repulsionKeyText.text   = repulsionKey.ToString().ToUpper();

        // Iconos iniciales apagados
        SetImages(vientoOnImage,     vientoOffImage,     false);
        SetImages(magnetismoOnImage, magnetismoOffImage, false);
        SetImages(vorticeOnImage,    vorticeOffImage,    false);
        SetImages(repulsionOnImage,  repulsionOffImage,  false);
        SetSingleImage(explosionImage, false);
    }

    // ─── UPDATE ───────────────────────────────────────────────────────────────

    void Update()
    {
        // ── Original ──
        if (Input.GetKeyUp(timeScaleKey) || Mando.SoltadoEn(Mando.Boton.CrucetaIzq, Mando.Capa.Fuerzas)) // [IA]
        {
            timeToggle = !timeToggle;
            Time.timeScale = timeToggle ? timeScale : defaultTimeScale;
            Time.fixedDeltaTime = defaultFixedDeltaTime * Time.timeScale;
            setTimeImage(timeToggle);
            if (postProcessManager != null)
                postProcessManager.ChangeVolume(timeToggle ? Mode.timescale : Mode.defaultTimeScale);
            if (audioController != null)
            {
                if (timeToggle) audioController.HalfPitchAudio();
                else audioController.FullSpeedAudio();
            }
        }

        if (Input.GetKeyUp(gravityKey) || Mando.SoltadoEn(Mando.Boton.CrucetaDer, Mando.Capa.Fuerzas)) // [IA]
        {
            gravityToggle = !gravityToggle;
            Physics.gravity = gravityToggle ? fakeGravity : defaultGravity;
            setGravityImages(gravityToggle);
            if (postProcessManager != null)
                postProcessManager.ChangeVolume(gravityToggle ? Mode.customGravity : Mode.standardGravity);
            if (audioController != null)
            {
                if (gravityToggle) audioController.AudioReverse();
                else audioController.AudioForward();
            }
        }

        // ── Nuevas fuerzas ──
        if (Input.GetKeyUp(vientoKey) || Mando.SoltadoEn(Mando.Boton.A, Mando.Capa.Fuerzas)) // [IA]
        {
            vientoToggle = !vientoToggle;
            SetImages(vientoOnImage, vientoOffImage, vientoToggle);
        }

        if ((Input.GetKeyUp(explosionKey) && !PuntosFuerzas.TeclaConsumida(explosionKey)) || Mando.SoltadoEn(Mando.Boton.B, Mando.Capa.Fuerzas)) // [IA]
        {
            Detonate();
            UltimaExplosion = Time.unscaledTime;
            SetSingleImage(explosionImage, true);
            Invoke(nameof(ResetExplosionImage), 0.3f);
        }

        if ((Input.GetKeyUp(magnetismoKey) && !PuntosFuerzas.TeclaConsumida(magnetismoKey)) || Mando.SoltadoEn(Mando.Boton.X, Mando.Capa.Fuerzas)) // [IA]
        {
            magnetismoToggle = !magnetismoToggle;
            SetImages(magnetismoOnImage, magnetismoOffImage, magnetismoToggle);
        }

        if ((Input.GetKeyUp(vorticeKey) && !PuntosFuerzas.TeclaConsumida(vorticeKey)) || Mando.SoltadoEn(Mando.Boton.Y, Mando.Capa.Fuerzas)) // [IA]
        {
            vorticeToggle = !vorticeToggle;
            SetImages(vorticeOnImage, vorticeOffImage, vorticeToggle);
        }

        if ((Input.GetKeyUp(repulsionKey) && !PuntosFuerzas.TeclaConsumida(repulsionKey)) || Mando.SoltadoEn(Mando.Boton.R3, Mando.Capa.Fuerzas)) // [IA]
        {
            repulsionToggle = !repulsionToggle;
            SetImages(repulsionOnImage, repulsionOffImage, repulsionToggle);
        }
    }

    // ─── FIXED UPDATE — aplica fuerzas ───────────────────────────────────────

    // Las fuerzas las aplican los IForceGenerator del motor propio (ParticleWorld). Este script solo decide
    // cuales estan encendidas y les pasa los parametros de los sliders.
    WindForceGenerator genViento;
    ExplosionForceGenerator genExplosion;
    MagnetismForceGenerator genMagnetismo;
    VortexForceGenerator genVortice;
    RepulsionForceGenerator genRepulsion;

    void BuscarGeneradores()
    {
        genViento     = FindFirstObjectByType<WindForceGenerator>(FindObjectsInactive.Include);
        genExplosion  = FindFirstObjectByType<ExplosionForceGenerator>(FindObjectsInactive.Include);
        genMagnetismo = FindFirstObjectByType<MagnetismForceGenerator>(FindObjectsInactive.Include);
        genVortice    = FindFirstObjectByType<VortexForceGenerator>(FindObjectsInactive.Include);
        genRepulsion  = FindFirstObjectByType<RepulsionForceGenerator>(FindObjectsInactive.Include);
    }

    void LateUpdate()
    {
        SincronizarFuerzas();
        AplicarGravedad();
    }

    void SincronizarFuerzas()
    {
        if (genViento == null) BuscarGeneradores();

        if (genViento != null)
        {
            genViento.windDirection = windDirection;
            genViento.strength = windStrength;
            genViento.turbulenceStrength = windTurbulence;
            genViento.enableTurbulence = windTurbulence > 0f;
            genViento.enabled = vientoToggle;
        }

        // Magnetismo, explosion, vortice y repulsion pueden tener varios puntos: todos comparten parametros y estado
        var puntos = PuntosFuerzas.Instancia; // [IA]
        if (puntos == null) return;

        foreach (var t in puntos.Lista(ForcePanelUI.Fuerza.Explosion))
        {
            var g = t != null ? t.GetComponent<ExplosionForceGenerator>() : null;
            if (g == null) continue;
            g.strength = explosionStrength;
            g.radius = explosionRadius;
            g.enabled = true; // queda registrada y solo actua cuando se detona
        }
        foreach (var t in puntos.Lista(ForcePanelUI.Fuerza.Magnetismo))
        {
            var g = t != null ? t.GetComponent<MagnetismForceGenerator>() : null;
            if (g == null) continue;
            g.G = magnetismoG;
            g.radius = magnetismoRadius;
            g.enabled = magnetismoToggle;
        }
        foreach (var t in puntos.Lista(ForcePanelUI.Fuerza.Vortice))
        {
            var g = t != null ? t.GetComponent<VortexForceGenerator>() : null;
            if (g == null) continue;
            g.tangentialStrength = vorticeTangential;
            g.liftStrength = vorticeLift;
            g.radius = vorticeRadius;
            g.enabled = vorticeToggle;
        }
        foreach (var t in puntos.Lista(ForcePanelUI.Fuerza.Repulsion))
        {
            var g = t != null ? t.GetComponent<RepulsionForceGenerator>() : null;
            if (g == null) continue;
            g.strength = repulsionStrength;
            g.radius = repulsionRadius;
            g.enabled = repulsionToggle;
        }
    }

    // La gravedad (tecla X) es la de cada Particle, no la de Physics
    void AplicarGravedad()
    {
        Vector3 g = gravityToggle ? fakeGravity : defaultGravity;
        foreach (Particle p in ParticleWorld.All) p.gravity = g;
    }

    // ─── EXPLOSIÓN ────────────────────────────────────────────────────────────

    void Detonate()
    {
        var puntos = PuntosFuerzas.Instancia; // [IA]
        if (puntos == null) return;
        foreach (var t in puntos.Lista(ForcePanelUI.Fuerza.Explosion))
        {
            var g = t != null ? t.GetComponent<ExplosionForceGenerator>() : null;
            if (g != null) g.Trigger();
        }
    }

    void ResetExplosionImage() => SetSingleImage(explosionImage, false);

    // ─── HELPERS UI — mismo patrón que el original ───────────────────────────

    void setGravityImages(bool v)
    {
        var onColor = gravityOnImage.color;
        onColor.a = v ? .3f : 1f;
        gravityOnImage.color = onColor;

        var offColor = gravityOffImage.color;
        offColor.a = v ? 1f : .3f;
        gravityOffImage.color = offColor;
    }

    void setTimeImage(bool v)
    {
        var timeColor = timeImage.color;
        timeColor.a = v ? 1f : .3f;
        timeImage.color = timeColor;
    }

    void SetImages(Image onImg, Image offImg, bool activo)
    {
        if (onImg != null)
        {
            var c = onImg.color; c.a = activo ? 1f : 0.3f;
            onImg.color = c;
        }
        if (offImg != null)
        {
            var c = offImg.color; c.a = activo ? 0.3f : 1f;
            offImg.color = c;
        }
    }

    void SetSingleImage(Image img, bool activo)
    {
        if (img == null) return;
        var c = img.color; c.a = activo ? 1f : 0.3f;
        img.color = c;
    }
}
