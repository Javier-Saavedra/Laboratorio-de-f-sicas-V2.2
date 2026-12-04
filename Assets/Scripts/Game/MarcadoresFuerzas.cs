// USO DE IA: archivo creado con asistencia de Claude (Anthropic). Marcadores visuales de cada punto de origen de las fuerzas, con arrastre.
// Todo el archivo fue escrito con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Muestra de donde se originan las fuerzas: un nucleo de color en cada punto de generacion y un anillo
/// con su radio de alcance. Los marcadores aparecen cuando la fuerza esta activa (la explosion, con un pulso
/// al detonar), durante unos segundos tras agregar o quitar un punto, o siempre si se activa "mostrar todos".
/// Un marcador se puede arrastrar con el boton central del raton para mover ese punto (Shift para subirlo o bajarlo).
/// </summary>
public class MarcadoresFuerzas : MonoBehaviour
{
    public PhysicsPropertyManager manager;
    public Material material;
    public KeyCode teclaMostrarTodos = KeyCode.O;
    public bool mostrarTodos;
    public float duracionPulso = 1.2f;
    [Tooltip("Segundos que se ven todos los marcadores tras agregar o quitar un punto.")]
    public float segundosAvisoCambio = 3f;

    class Marca
    {
        public ForcePanelUI.Fuerza fuerza;
        public Transform origen;
        public Transform raiz;
        public Transform nucleo;
        public LineRenderer anillo;
        public LineRenderer flecha;
        public Color color;
    }

    readonly Dictionary<Transform, Marca> marcas = new Dictionary<Transform, Marca>();
    readonly List<Transform> viejas = new List<Transform>();
    const int Seg = 64;
    const float RadioViento = 0.8f;

    static Color ColorDe(ForcePanelUI.Fuerza f)
    {
        switch (f)
        {
            case ForcePanelUI.Fuerza.Viento: return new Color(0.35f, 0.75f, 1f);
            case ForcePanelUI.Fuerza.Explosion: return new Color(1f, 0.55f, 0.15f);
            case ForcePanelUI.Fuerza.Magnetismo: return new Color(0.72f, 0.5f, 1f);
            case ForcePanelUI.Fuerza.Vortice: return new Color(0.25f, 0.9f, 0.75f);
            default: return new Color(1f, 0.4f, 0.5f);
        }
    }

    void Start()
    {
        if (manager == null) manager = FindFirstObjectByType<PhysicsPropertyManager>(FindObjectsInactive.Include);
    }

    // ───────────────────────── Marcadores segun los puntos ─────────────────────────

    void Sincronizar(PuntosFuerzas pf)
    {
        foreach (ForcePanelUI.Fuerza f in System.Enum.GetValues(typeof(ForcePanelUI.Fuerza)))
            foreach (var t in pf.Lista(f))
                if (t != null && !marcas.ContainsKey(t)) marcas[t] = Crear(f, t);

        viejas.Clear();
        foreach (var kv in marcas) if (kv.Key == null) viejas.Add(kv.Key);
        foreach (var k in viejas)
        {
            if (marcas[k].raiz != null) Destroy(marcas[k].raiz.gameObject);
            if (arrastrada == marcas[k]) arrastrada = null;
            marcas.Remove(k);
        }
    }

    Marca Crear(ForcePanelUI.Fuerza f, Transform origen)
    {
        Color c = ColorDe(f);
        var m = new Marca { fuerza = f, origen = origen, color = c };
        var go = new GameObject("Marcador_" + origen.name);
        go.transform.SetParent(transform, false);
        go.transform.position = origen.position;
        m.raiz = go.transform;

        var s = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        s.name = "Nucleo";
        Destroy(s.GetComponent<Collider>());
        s.transform.SetParent(go.transform, false);
        s.transform.localScale = Vector3.one * 0.35f;
        m.nucleo = s.transform;
        var rend = s.GetComponent<Renderer>();
        rend.sharedMaterial = material;
        rend.material.color = c;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;

        m.anillo = NuevaLinea(go.transform, "Anillo", Seg + 1, c);
        if (f == ForcePanelUI.Fuerza.Viento) m.flecha = NuevaLinea(go.transform, "Eje", 5, c);
        if (f == ForcePanelUI.Fuerza.Vortice) m.flecha = NuevaLinea(go.transform, "Eje", 2, c);

        go.SetActive(false);
        return m;
    }

    LineRenderer NuevaLinea(Transform padre, string nombre, int puntos, Color c)
    {
        var go = new GameObject(nombre);
        go.transform.SetParent(padre, false);
        var lr = go.AddComponent<LineRenderer>();
        lr.useWorldSpace = true;
        lr.positionCount = puntos;
        lr.widthMultiplier = 0.06f;
        lr.sharedMaterial = material;
        lr.material.color = c;
        lr.startColor = lr.endColor = c;
        lr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return lr;
    }

    // ───────────────────────── Arrastre ─────────────────────────

    Marca arrastrada;
    Vector3 desfase;

    void Arrastrar()
    {
        var cam = Camera.main;
        if (cam == null || MenuInicio.Abierto) { arrastrada = null; return; }

        if (Input.GetMouseButtonDown(2))
        {
            Ray rayo = cam.ScreenPointToRay(Mando.PunteroPantalla);
            float mejor = float.MaxValue;
            arrastrada = null;
            foreach (var m in marcas.Values)
            {
                if (m.origen == null || !m.raiz.gameObject.activeSelf) continue;
                Vector3 oc = m.raiz.position - rayo.origin;
                float proy = Vector3.Dot(oc, rayo.direction);
                if (proy < 0f) continue;
                float dist = (oc - rayo.direction * proy).magnitude;
                float agarre = Mathf.Max(0.35f, proy * 0.03f);
                if (dist < agarre && proy < mejor) { mejor = proy; arrastrada = m; }
            }
            if (arrastrada != null)
            {
                var plano = new Plane(Vector3.up, new Vector3(0f, arrastrada.raiz.position.y, 0f));
                desfase = plano.Raycast(rayo, out float e) ? arrastrada.raiz.position - rayo.GetPoint(e) : Vector3.zero;
            }
        }

        if (arrastrada != null && Input.GetMouseButton(2))
        {
            Vector3 pos = arrastrada.origen.position;
            if (Input.GetKey(KeyCode.LeftShift) || Input.GetKey(KeyCode.RightShift))
            {
                pos.y = Mathf.Clamp(pos.y + Input.GetAxis("Mouse Y") * 0.15f, 0.2f, 14f);
            }
            else
            {
                Ray rayo = cam.ScreenPointToRay(Mando.PunteroPantalla);
                var plano = new Plane(Vector3.up, new Vector3(0f, pos.y, 0f));
                if (plano.Raycast(rayo, out float e))
                {
                    Vector3 q = rayo.GetPoint(e) + desfase;
                    pos.x = Mathf.Clamp(q.x, -10f, 10f);
                    pos.z = Mathf.Clamp(q.z, -10f, 10f);
                }
            }
            arrastrada.origen.position = pos;
            arrastrada.raiz.position = pos;
        }
        if (Input.GetMouseButtonUp(2)) arrastrada = null;
    }

    // ───────────────────────── Actualizacion ─────────────────────────

    void Update()
    {
        if ((Input.GetKeyDown(teclaMostrarTodos) || Mando.PresionadoEn(Mando.Boton.L3, Mando.Capa.Base)) && !MenuInicio.Abierto)
            mostrarTodos = !mostrarTodos;
    }

    void LateUpdate()
    {
        var pf = PuntosFuerzas.Instancia;
        if (manager == null || pf == null) return;

        Sincronizar(pf);
        foreach (var m in marcas.Values) if (m.origen != null) m.raiz.position = m.origen.position;
        Arrastrar();

        float t = Time.unscaledTime;
        bool aviso = t - PuntosFuerzas.UltimoCambio < segundosAvisoCambio;
        float desde = t - manager.UltimaExplosion;
        bool pulso = manager.UltimaExplosion > 0f && desde >= 0f && desde < duracionPulso;

        foreach (var m in marcas.Values)
        {
            if (m.origen == null) continue;
            if (m.fuerza == ForcePanelUI.Fuerza.Explosion) ActualizarExplosion(m, pulso, desde, aviso);
            else ActualizarFuerza(m, aviso, t);
        }
    }

    bool Activa(ForcePanelUI.Fuerza f)
    {
        switch (f)
        {
            case ForcePanelUI.Fuerza.Viento: return manager.VientoActivo;
            case ForcePanelUI.Fuerza.Magnetismo: return manager.MagnetismoActivo;
            case ForcePanelUI.Fuerza.Vortice: return manager.VorticeActivo;
            case ForcePanelUI.Fuerza.Repulsion: return manager.RepulsionActivo;
        }
        return false;
    }

    float Radio(ForcePanelUI.Fuerza f)
    {
        switch (f)
        {
            case ForcePanelUI.Fuerza.Viento: return RadioViento;
            case ForcePanelUI.Fuerza.Magnetismo: return manager.magnetismoRadius;
            case ForcePanelUI.Fuerza.Vortice: return manager.vorticeRadius;
            case ForcePanelUI.Fuerza.Repulsion: return manager.repulsionRadius;
            default: return manager.explosionRadius;
        }
    }

    void ActualizarFuerza(Marca m, bool aviso, float t)
    {
        bool activa = Activa(m.fuerza);
        bool ver = activa || mostrarTodos || aviso || m == arrastrada;
        m.raiz.gameObject.SetActive(ver);
        if (!ver) return;

        DibujarAnillo(m, Radio(m.fuerza));
        m.nucleo.localScale = Vector3.one * (m == arrastrada ? 0.5f : 0.35f + 0.06f * Mathf.Sin(t * 5f));
        Color c = m.color; c.a = activa ? 1f : 0.45f;
        m.anillo.startColor = m.anillo.endColor = c;

        Vector3 o = m.raiz.position;
        if (m.fuerza == ForcePanelUI.Fuerza.Viento && m.flecha != null)
        {
            Vector3 d = manager.windDirection.sqrMagnitude > 1e-6f ? manager.windDirection.normalized : Vector3.right;
            Vector3 f = o + d * 3f;
            Vector3 lado = Vector3.Cross(d, Vector3.up).normalized * 0.4f;
            if (lado.sqrMagnitude < 1e-6f) lado = Vector3.right * 0.4f;
            m.flecha.SetPosition(0, o);
            m.flecha.SetPosition(1, f);
            m.flecha.SetPosition(2, f - d * 0.6f + lado);
            m.flecha.SetPosition(3, f);
            m.flecha.SetPosition(4, f - d * 0.6f - lado);
            m.flecha.startColor = m.flecha.endColor = c;
        }
        else if (m.fuerza == ForcePanelUI.Fuerza.Vortice && m.flecha != null)
        {
            m.flecha.SetPosition(0, o - Vector3.up * 1.5f);
            m.flecha.SetPosition(1, o + Vector3.up * 1.5f);
            m.flecha.startColor = m.flecha.endColor = c;
        }
    }

    void ActualizarExplosion(Marca m, bool pulso, float desde, bool aviso)
    {
        bool ver = mostrarTodos || pulso || aviso || m == arrastrada;
        m.raiz.gameObject.SetActive(ver);
        if (!ver) return;

        float k = pulso ? desde / duracionPulso : 1f;
        float r = Mathf.Max(0.1f, manager.explosionRadius * (pulso ? Mathf.SmoothStep(0f, 1f, k) : 1f));
        DibujarAnillo(m, r);
        Color c = m.color; c.a = pulso ? 1f - k : 0.6f;
        m.anillo.startColor = m.anillo.endColor = c;
        m.nucleo.localScale = Vector3.one * (m == arrastrada ? 0.5f : pulso ? 0.35f + (1f - k) * 0.6f : 0.35f);
    }

    void DibujarAnillo(Marca m, float radio)
    {
        Vector3 o = m.raiz.position;
        for (int i = 0; i <= Seg; i++)
        {
            float a = i * Mathf.PI * 2f / Seg;
            m.anillo.SetPosition(i, o + new Vector3(Mathf.Cos(a) * radio, 0f, Mathf.Sin(a) * radio));
        }
    }
}
