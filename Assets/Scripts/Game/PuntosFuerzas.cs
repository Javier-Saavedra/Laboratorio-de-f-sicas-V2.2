// USO DE IA: archivo creado con asistencia de Claude (Anthropic). Gestiona varios puntos de generacion por fuerza (crear, quitar, copiar generadores).
// Todo el archivo fue escrito con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using System.Collections.Generic;
using UnityEngine;

/// <summary>
/// Puntos de generacion de las fuerzas. Cada fuerza tiene al menos un punto (el generador original) y
/// magnetismo, explosion, vortice y repulsion admiten varios. Todos los puntos de una fuerza comparten
/// los parametros del panel y se encienden / apagan juntos; la explosion detona en todos a la vez.
///
/// Teclado:  Ctrl + J / K / L / N  agrega un punto donde apunta el puntero.
///           Supr                  quita el punto mas cercano al puntero.
/// Mando:    LB + B / X / Y / R3   agrega un punto (explosion / magnetismo / vortice / repulsion) donde apunta la mira.
///           LB + A                quita el punto mas cercano a la mira.
/// </summary>
public class PuntosFuerzas : MonoBehaviour
{
    public static PuntosFuerzas Instancia { get; private set; }

    /// <summary>Momento (tiempo sin escala) del ultimo punto agregado o quitado: sirve para mostrar los marcadores un rato.</summary>
    public static float UltimoCambio { get; private set; } = -100f;

    [Min(1)] public int maximoPorFuerza = 6;
    [Tooltip("Distancia maxima (m) entre el puntero y un punto para poder quitarlo.")]
    public float distanciaQuitar = 2.5f;
    [Tooltip("Altura sobre la superficie a la que aparece un punto nuevo.")]
    public float alturaSobreSuperficie = 1f;
    public PhysicsPropertyManager manager;

    static readonly HashSet<KeyCode> consumidas = new HashSet<KeyCode>();

    /// <summary>
    /// True una sola vez si esa tecla se uso (con Ctrl) para agregar un punto: el gestor no debe alternar la fuerza al soltarla.
    /// </summary>
    public static bool TeclaConsumida(KeyCode k) { return consumidas.Remove(k); }

    static readonly ForcePanelUI.Fuerza[] Todas =
    {
        ForcePanelUI.Fuerza.Viento, ForcePanelUI.Fuerza.Explosion, ForcePanelUI.Fuerza.Magnetismo,
        ForcePanelUI.Fuerza.Vortice, ForcePanelUI.Fuerza.Repulsion
    };

    readonly Dictionary<ForcePanelUI.Fuerza, List<Transform>> puntos = new Dictionary<ForcePanelUI.Fuerza, List<Transform>>();
    readonly Dictionary<ForcePanelUI.Fuerza, string> nombres = new Dictionary<ForcePanelUI.Fuerza, string>();

    void Awake()
    {
        Instancia = this;
        UltimoCambio = -100f;
        consumidas.Clear();

        foreach (var f in Todas)
        {
            string nombre = f == ForcePanelUI.Fuerza.Explosion ? "Explosion" : f == ForcePanelUI.Fuerza.Vortice ? "Vortice" : f.ToString();
            nombres[f] = nombre;
            var lista = new List<Transform>();
            var t = transform.Find(nombre);
            if (t != null) lista.Add(t);
            puntos[f] = lista;
        }
    }

    void OnDestroy()
    {
        if (Instancia == this) Instancia = null;
    }

    void Start()
    {
        if (manager == null) manager = FindFirstObjectByType<PhysicsPropertyManager>(FindObjectsInactive.Include);
    }

    public IReadOnlyList<Transform> Lista(ForcePanelUI.Fuerza f) { return puntos[f]; }

    public static bool AdmiteVarios(ForcePanelUI.Fuerza f) { return f != ForcePanelUI.Fuerza.Viento; }

    /// <summary>Crea un punto nuevo copiando un generador de esa fuerza. Devuelve null si no se puede.</summary>
    public Transform Agregar(ForcePanelUI.Fuerza f, Vector3 posicion)
    {
        if (!AdmiteVarios(f)) return null;
        var lista = puntos[f];
        if (lista.Count == 0 || lista.Count >= maximoPorFuerza) return null;

        var copia = Instantiate(lista[0].gameObject, transform);
        copia.name = nombres[f] + " " + (lista.Count + 1);
        copia.transform.position = posicion;
        lista.Add(copia.transform);
        UltimoCambio = Time.unscaledTime;
        return copia.transform;
    }

    /// <summary>Quita el punto (de cualquier fuerza que tenga mas de uno) mas cercano al rayo. Devuelve true si quito alguno.</summary>
    public bool QuitarMasCercano(Ray rayo)
    {
        Transform mejor = null;
        ForcePanelUI.Fuerza mejorF = default;
        float mejorDist = distanciaQuitar;

        foreach (var f in Todas)
        {
            var lista = puntos[f];
            if (!AdmiteVarios(f) || lista.Count <= 1) continue;
            foreach (var t in lista)
            {
                if (t == null) continue;
                Vector3 oc = t.position - rayo.origin;
                float proy = Vector3.Dot(oc, rayo.direction);
                if (proy < 0f) continue;
                float d = (oc - rayo.direction * proy).magnitude;
                if (d < mejorDist) { mejorDist = d; mejor = t; mejorF = f; }
            }
        }

        if (mejor == null) return false;
        puntos[mejorF].Remove(mejor);
        Destroy(mejor.gameObject);
        UltimoCambio = Time.unscaledTime;
        return true;
    }

    // ───────────────────────── Entrada ─────────────────────────

    void Update()
    {
        if (MenuInicio.Abierto) return;
        var cam = Camera.main;
        if (cam == null) return;

        bool ctrl = Input.GetKey(KeyCode.LeftControl) || Input.GetKey(KeyCode.RightControl);
        if (manager != null && ctrl)
        {
            TeclaAgregar(manager.explosionKey, ForcePanelUI.Fuerza.Explosion);
            TeclaAgregar(manager.magnetismoKey, ForcePanelUI.Fuerza.Magnetismo);
            TeclaAgregar(manager.vorticeKey, ForcePanelUI.Fuerza.Vortice);
            TeclaAgregar(manager.repulsionKey, ForcePanelUI.Fuerza.Repulsion);
        }

        if (Input.GetKeyDown(KeyCode.Delete)) QuitarMasCercano(cam.ScreenPointToRay(Mando.PunteroPantalla));

        // Mando: LB + boton
        if (Mando.SoltadoEn(Mando.Boton.B, Mando.Capa.Parametros)) AgregarEnPuntero(ForcePanelUI.Fuerza.Explosion);
        if (Mando.SoltadoEn(Mando.Boton.X, Mando.Capa.Parametros)) AgregarEnPuntero(ForcePanelUI.Fuerza.Magnetismo);
        if (Mando.SoltadoEn(Mando.Boton.Y, Mando.Capa.Parametros)) AgregarEnPuntero(ForcePanelUI.Fuerza.Vortice);
        if (Mando.SoltadoEn(Mando.Boton.R3, Mando.Capa.Parametros)) AgregarEnPuntero(ForcePanelUI.Fuerza.Repulsion);
        if (Mando.SoltadoEn(Mando.Boton.A, Mando.Capa.Parametros)) QuitarMasCercano(cam.ScreenPointToRay(Mando.PunteroPantalla));
    }

    void TeclaAgregar(KeyCode tecla, ForcePanelUI.Fuerza f)
    {
        if (!Input.GetKeyDown(tecla)) return;
        consumidas.Add(tecla);   // evita que al soltar la tecla se encienda o apague la fuerza
        AgregarEnPuntero(f);
    }

    void AgregarEnPuntero(ForcePanelUI.Fuerza f)
    {
        Agregar(f, PosicionPuntero());
    }

    /// <summary>Punto del mundo al que apunta el puntero: sobre la superficie que toca el rayo, o a 8 m si no toca nada.</summary>
    public Vector3 PosicionPuntero()
    {
        var cam = Camera.main;
        Ray rayo = cam.ScreenPointToRay(Mando.PunteroPantalla);
        Vector3 p = Physics.Raycast(rayo, out RaycastHit hit, 100f, ~0, QueryTriggerInteraction.Ignore)
            ? hit.point + hit.normal * alturaSobreSuperficie
            : rayo.GetPoint(8f);
        p.x = Mathf.Clamp(p.x, -10f, 10f);
        p.z = Mathf.Clamp(p.z, -10f, 10f);
        p.y = Mathf.Clamp(p.y, 0.5f, 14f);
        return p;
    }
}
