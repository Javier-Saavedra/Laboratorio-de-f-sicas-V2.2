// USO DE IA: archivo modificado con asistencia de Claude (Anthropic). Soporte de mando en el menu: Inicio abre y cierra, B cierra controles, seleccion automatica de botones y vista de mando en Controles.
// Las lineas marcadas con [IA] fueron agregadas con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using System;
using System.Collections;
using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Menu de inicio de la simulacion.
///
/// Al dar Play aparece el menu (con la escena de fondo y la camara meciendose). Mientras esta abierto:
///  - la simulacion queda en pausa,
///  - se desactivan los scripts de entrada (camara, spawner, portales, fuerzas, reinicio),
///  - se oculta el HUD y el cursor fantasma del spawner.
/// "Iniciar simulacion" devuelve la camara a su sitio y entrega el control. Esc vuelve a abrirlo en cualquier
/// momento (el boton pasa a decir "Continuar" y la simulacion recupera el estado que tenia).
/// Todas las animaciones usan tiempo sin escala, asi que funcionan aunque Time.timeScale este alterado.
/// </summary>
[DisallowMultipleComponent]
public class MenuInicio : MonoBehaviour
{
    [Serializable]
    public class FilaControl
    {
        [Tooltip("Identificador de la accion; define de que componente se lee la tecla.")]
        public string id;
        public TMP_Text tecla;
    }

    [Header("Grupos")]
    [Tooltip("Todo el menu (se oculta al jugar).")]
    public CanvasGroup contenido;
    [Tooltip("Columna izquierda: titulo y botones.")]
    public CanvasGroup principal;
    [Tooltip("Ventana de controles.")]
    public CanvasGroup controles;
    public RectTransform tarjetaControles;
    [Tooltip("Mensaje que aparece al empezar a jugar.")]
    public CanvasGroup aviso;
    public TMP_Text textoAviso;
    [Tooltip("HUD del juego: se oculta mientras el menu esta abierto.")]
    public CanvasGroup hud;

    [Header("Entrada animada (en orden de aparicion)")]
    public CanvasGroup[] elementosEntrada;

    [Header("Botones")]
    public Button botonIniciar;
    public Button botonControles;
    public Button botonSalir;
    public Button botonVolver;
    public TMP_Text textoBotonIniciar;
    public string textoIniciar = "INICIAR SIMULACIÓN";
    public string textoContinuar = "CONTINUAR";

    [Header("Teclas mostradas en Controles")]
    public FilaControl[] filas;

    [Header("Vista de controles: teclado / mando")] // [IA]
    public Button botonVista; // [IA]
    public TMP_Text textoBotonVista; // [IA]
    public TMP_Text subtituloControles; // [IA]
    [Tooltip("Nota con las combinaciones extra del mando (solo se ve en la vista de mando).")] // [IA]
    public TMP_Text notaMando; // [IA]

    [Header("Camara de fondo")]
    [Tooltip("Objeto que mueve SimpleCameraController (la camara virtual).")]
    public Transform camara;
    [Tooltip("Cuanto se mece la camara mientras el menu esta abierto (metros).")]
    public float amplitudCamara = 0.6f;

    [Header("Se desactivan mientras el menu esta abierto")]
    public Behaviour[] bloquear;

    public static bool Abierto { get; private set; }

    bool controlesAbiertos;
    bool juegoIniciado;
    bool transicion;
    bool balanceo;
    bool pausaPrevia;
    bool avisoVisible;
    bool verMando; // [IA] vista de controles actual (false = teclado y raton)
    bool mandoPrevio; // [IA]

    Vector2[] basePos;
    Vector3 posCam;
    Quaternion rotCam;
    float inicioBalanceo;
    GameObject placeholders;
    Tween avisoTimer;

    PhysicsPropertyManager ppm;
    Spawner spawner;
    PortalPlacer placer;
    SpawnedObjectManager som;
    InputManager inputManager;

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    static void ReiniciarEstatico()
    {
        Abierto = false;
    }

    void Awake()
    {
        basePos = new Vector2[elementosEntrada.Length];
        for (int i = 0; i < elementosEntrada.Length; i++)
        {
            basePos[i] = ((RectTransform)elementosEntrada[i].transform).anchoredPosition;
            elementosEntrada[i].alpha = 0f;
        }

        if (hud != null) { hud.alpha = 0f; hud.interactable = false; hud.blocksRaycasts = false; }
        if (controles != null) { controles.alpha = 0f; controles.interactable = false; controles.blocksRaycasts = false; }
        if (aviso != null) { aviso.alpha = 0f; aviso.interactable = false; aviso.blocksRaycasts = false; }

        botonIniciar.onClick.AddListener(Cerrar);
        botonControles.onClick.AddListener(AbrirControles);
        botonVolver.onClick.AddListener(CerrarControles);
        botonSalir.onClick.AddListener(Salir);
        if (botonVista != null) botonVista.onClick.AddListener(AlternarVista); // [IA]
    }

    void Start()
    {
        ppm = FindFirstObjectByType<PhysicsPropertyManager>(FindObjectsInactive.Include);
        spawner = FindFirstObjectByType<Spawner>(FindObjectsInactive.Include);
        placer = FindFirstObjectByType<PortalPlacer>(FindObjectsInactive.Include);
        som = FindFirstObjectByType<SpawnedObjectManager>(FindObjectsInactive.Include);
        inputManager = FindFirstObjectByType<InputManager>(FindObjectsInactive.Include);

        StartCoroutine(AbrirTrasPrimerFrame());
    }

    IEnumerator AbrirTrasPrimerFrame()
    {
        // Los demas scripts hacen su Start en el primer frame (SpawnedObjectManager pausa la simulacion ahi):
        // se espera a que terminen antes de bloquearlos y de leer el estado de la pausa.
        yield return null;
        Abrir();
    }

    void OnDestroy()
    {
        if (avisoTimer != null) avisoTimer.Kill();
        Abierto = false;
    }

    void Update()
    {
        // Mando: Inicio abre o cierra el menu, B cierra la ventana de controles
        bool menuMando = Mando.PresionadoEn(Mando.Boton.Inicio, Mando.Capa.Base); // [IA]
        if (Abierto && controlesAbiertos && !transicion && Mando.PresionadoEn(Mando.Boton.B, Mando.Capa.Base)) CerrarControles(); // [IA]
        else if ((Input.GetKeyDown(KeyCode.Escape) || menuMando) && !transicion)
        {
            if (controlesAbiertos) CerrarControles();
            else if (Abierto) { if (juegoIniciado) Cerrar(); }
            else if (juegoIniciado) Abrir();
        }

        // Controles: al tocar el mando se muestra su vista; Tab o X (mando) cambian entre teclado y mando // [IA]
        bool mandoAhora = Mando.Activo; // [IA]
        if (Abierto && controlesAbiertos && !transicion) // [IA]
        {
            if (mandoAhora && !mandoPrevio) { verMando = true; ActualizarTeclas(); } // [IA]
            else if (Input.GetKeyDown(KeyCode.Tab) || Mando.PresionadoEn(Mando.Boton.X, Mando.Capa.Base)) AlternarVista(); // [IA]
        }
        mandoPrevio = mandoAhora; // [IA]

        // Navegacion con mando: si no hay nada seleccionado, se selecciona el boton principal de la pantalla visible
        if (Abierto && !transicion && Mando.Activo && EventSystem.current != null && EventSystem.current.currentSelectedGameObject == null) // [IA]
            EventSystem.current.SetSelectedGameObject((controlesAbiertos ? botonVolver : botonIniciar).gameObject);

        if (Abierto && balanceo && camara != null) Balancear();

        if (avisoVisible)
        {
            var sim = SimulationManager.Instance;
            if (sim != null && !sim.isPaused) OcultarAviso(false);
        }
    }

    // ───────────────────────── Abrir / cerrar ─────────────────────────

    void Abrir()
    {
        if (Abierto) return;
        Abierto = true;
        transicion = false;

        var sim = SimulationManager.Instance;
        if (sim != null)
        {
            pausaPrevia = sim.isPaused;
            sim.Pause();
        }

        Bloquear(true);

        if (placeholders == null) placeholders = GameObject.Find("OutlinedPlaceholders");
        if (placeholders != null) placeholders.SetActive(false);

        if (camara != null)
        {
            DOTween.Kill(camara);
            posCam = camara.position;
            rotCam = camara.rotation;
            inicioBalanceo = Time.unscaledTime;
            balanceo = true;
        }

        OcultarAviso(true);
        ActualizarTeclas();
        textoBotonIniciar.text = juegoIniciado ? textoContinuar : textoIniciar;

        contenido.gameObject.SetActive(true);
        contenido.interactable = true;
        contenido.blocksRaycasts = true;
        principal.alpha = 1f;
        principal.interactable = true;
        principal.blocksRaycasts = true;

        if (hud != null)
        {
            hud.interactable = false;
            hud.blocksRaycasts = false;
            Fade(hud, 0f, 0.2f);
        }

        Fade(contenido, 1f, 0.35f);
        AnimarEntrada();
        QuitarSeleccion();
    }

    void Cerrar()
    {
        if (!Abierto || transicion) return;
        transicion = true;
        balanceo = false;
        contenido.interactable = false;

        Fade(contenido, 0f, 0.4f);
        if (hud != null) Fade(hud, 1f, 0.5f, 0.15f);

        // La camara vuelve a su sitio antes de entregar el control
        if (camara != null)
        {
            DOTween.Kill(camara);
            camara.DOMove(posCam, 0.6f).SetEase(Ease.InOutSine).SetUpdate(true);
            camara.DORotateQuaternion(rotCam, 0.6f).SetEase(Ease.InOutSine).SetUpdate(true);
        }

        DOVirtual.DelayedCall(0.6f, Terminar, true);
    }

    void Terminar()
    {
        Abierto = false;
        transicion = false;
        bool primera = !juegoIniciado;
        juegoIniciado = true;

        contenido.blocksRaycasts = false;
        contenido.gameObject.SetActive(false);

        if (hud != null) { hud.interactable = true; hud.blocksRaycasts = true; }
        if (placeholders != null) placeholders.SetActive(true);

        Bloquear(false);

        var sim = SimulationManager.Instance;
        if (sim != null) sim.isPaused = pausaPrevia;

        QuitarSeleccion();

        if (primera && pausaPrevia)
        {
            string tecla = Mando.Activo ? "R3" : som != null ? NombreTecla(som.kinematicActivateKey) : "ESPACIO"; // [IA]
            MostrarAviso("Pulsa  " + tecla + "  para iniciar la física", 7f);
        }
    }

    void Bloquear(bool bloqueado)
    {
        if (bloquear == null) return;
        foreach (var b in bloquear)
            if (b != null) b.enabled = !bloqueado;
    }

    void Salir()
    {
#if UNITY_EDITOR
        UnityEditor.EditorApplication.isPlaying = false;
#else
        Application.Quit();
#endif
    }

    // ───────────────────────── Controles ─────────────────────────

    void AbrirControles()
    {
        if (!Abierto || controlesAbiertos || transicion) return;
        controlesAbiertos = true;
        verMando = Mando.Activo || Mando.Conectado; // [IA] si hay mando, la ventana abre en su vista
        mandoPrevio = Mando.Activo; // [IA]

        principal.interactable = false;
        principal.blocksRaycasts = false;
        Fade(principal, 0.15f, 0.25f);

        ActualizarTeclas();
        controles.interactable = true;
        controles.blocksRaycasts = true;
        Fade(controles, 1f, 0.25f);

        if (tarjetaControles != null)
        {
            DOTween.Kill(tarjetaControles);
            tarjetaControles.localScale = Vector3.one * 0.95f;
            tarjetaControles.DOScale(1f, 0.3f).SetEase(Ease.OutCubic).SetUpdate(true);
        }

        QuitarSeleccion();
    }

    void CerrarControles()
    {
        if (!controlesAbiertos) return;
        controlesAbiertos = false;

        controles.interactable = false;
        controles.blocksRaycasts = false;
        Fade(controles, 0f, 0.2f);

        principal.interactable = true;
        principal.blocksRaycasts = true;
        Fade(principal, 1f, 0.3f);

        QuitarSeleccion();
    }

    void ActualizarTeclas()
    {
        RefrescarVista(); // [IA]
        if (filas == null) return;
        foreach (var f in filas)
            if (f != null && f.tecla != null) f.tecla.text = TextoTecla(f.id);
    }

    string TextoTecla(string id)
    {
        if (verMando) return TextoMando(id); // [IA]
        switch (id)
        {
            case "crear": return "CLIC IZQ.";
            case "borrar": return "SHIFT + CLIC";
            case "ciclo": return spawner != null ? NombreTecla(spawner.previusElementKey) + " / " + NombreTecla(spawner.nextElementKey) : "V / B";
            case "rueda": return "RUEDA";
            case "portales": return placer != null ? NombreTecla(placer.teclaPortalA) + " / " + NombreTecla(placer.teclaPortalB) : "1 / 2";
            case "fisica": return som != null ? NombreTecla(som.kinematicActivateKey) : "ESPACIO";
            case "reiniciar": return inputManager != null ? NombreTecla(inputManager.restartKey) : "R";
            case "viento": return ppm != null ? NombreTecla(ppm.vientoKey) : "H";
            case "explosion": return ppm != null ? NombreTecla(ppm.explosionKey) : "J";
            case "magnetismo": return ppm != null ? NombreTecla(ppm.magnetismoKey) : "K";
            case "vortice": return ppm != null ? NombreTecla(ppm.vorticeKey) : "L";
            case "repulsion": return ppm != null ? NombreTecla(ppm.repulsionKey) : "N";
            case "gravedad": return ppm != null ? NombreTecla(ppm.gravityKey) : "X";
            case "tiempo": return ppm != null ? NombreTecla(ppm.timeScaleKey) : "Z";
            case "camara": return "W A S D · Q E";
            case "mirar": return "CLIC DER.";
            case "menu": return "ESC";
        }
        return "?";
    }

    void AlternarVista() // [IA]
    {
        verMando = !verMando;
        ActualizarTeclas();
    }

    // Botones del mando para cada accion, segun las capas de Mando.cs (RB = fuerzas, LB = fijar fuerzas) // [IA]
    static string TextoMando(string id)
    {
        switch (id)
        {
            case "crear": return "A";
            case "borrar": return "B";
            case "ciclo": return "CRUCETA IZQ/DER";
            case "rueda": return "CRUCETA ARR/ABA";
            case "portales": return "X / Y";
            case "fisica": return "R3";
            case "reiniciar": return "ATRÁS";
            case "viento": return "RB + A";
            case "explosion": return "RB + B";
            case "magnetismo": return "RB + X";
            case "vortice": return "RB + Y";
            case "repulsion": return "RB + R3";
            case "gravedad": return "RB + CRUCETA DER";
            case "tiempo": return "RB + CRUCETA IZQ";
            case "camara": return "STICK IZQ · LT / RT";
            case "mirar": return "STICK DER";
            case "menu": return "INICIO";
        }
        return "?";
    }

    // Ajusta el boton de vista, el subtitulo y la nota segun la vista activa // [IA]
    void RefrescarVista()
    {
        if (textoBotonVista != null) textoBotonVista.text = verMando ? "VER TECLADO  ·  TAB" : "VER MANDO  ·  X";
        if (subtituloControles != null)
            subtituloControles.text = verMando
                ? "Con mando Xbox: la mira está en el centro. Mantén RB + botón para usar fuerzas."
                : "Todo lo que puedes hacer dentro de la simulación.";
        if (notaMando != null) notaMando.gameObject.SetActive(verMando);
    }

    static string NombreTecla(KeyCode k)
    {
        if (k >= KeyCode.Alpha0 && k <= KeyCode.Alpha9) return ((int)k - (int)KeyCode.Alpha0).ToString();
        switch (k)
        {
            case KeyCode.None: return "-";
            case KeyCode.Space: return "ESPACIO";
            case KeyCode.LeftShift:
            case KeyCode.RightShift: return "SHIFT";
            case KeyCode.Escape: return "ESC";
            case KeyCode.Return: return "ENTER";
            case KeyCode.Tab: return "TAB";
        }
        return k.ToString().ToUpper();
    }

    // ───────────────────────── Aviso ─────────────────────────

    void MostrarAviso(string texto, float segundos)
    {
        if (aviso == null) return;
        textoAviso.text = texto;
        avisoVisible = true;
        Fade(aviso, 1f, 0.4f);

        if (avisoTimer != null) avisoTimer.Kill();
        avisoTimer = DOVirtual.DelayedCall(segundos, () => OcultarAviso(false), true);
    }

    void OcultarAviso(bool inmediato)
    {
        if (aviso == null) return;
        if (avisoTimer != null) { avisoTimer.Kill(); avisoTimer = null; }
        avisoVisible = false;

        if (inmediato)
        {
            DOTween.Kill(aviso);
            aviso.alpha = 0f;
        }
        else
        {
            Fade(aviso, 0f, 0.5f);
        }
    }

    // ───────────────────────── Animaciones ─────────────────────────

    void AnimarEntrada()
    {
        for (int i = 0; i < elementosEntrada.Length; i++)
        {
            var g = elementosEntrada[i];
            var rt = (RectTransform)g.transform;
            float retraso = 0.12f + 0.07f * i;

            DOTween.Kill(rt);
            g.alpha = 0f;
            rt.anchoredPosition = basePos[i] + new Vector2(-70f, 0f);

            Fade(g, 1f, 0.5f, retraso);
            Mover(rt, basePos[i], 0.65f, retraso);
        }
    }

    void Balancear()
    {
        float t = Time.unscaledTime;
        // Entra poco a poco para que la camara no salte desde su posicion original
        float peso = Mathf.SmoothStep(0f, 1f, Mathf.Clamp01((t - inicioBalanceo) / 1.5f));

        Vector3 desp = new Vector3(Mathf.Sin(t * 0.21f) * amplitudCamara, Mathf.Sin(t * 0.13f) * amplitudCamara * 0.25f, 0f) * peso;
        camara.position = posCam + rotCam * desp;
        camara.rotation = rotCam * Quaternion.Euler(Mathf.Sin(t * 0.17f) * 0.8f * peso, Mathf.Sin(t * 0.21f + 1f) * 2.4f * peso, 0f);
    }

    static Tween Fade(CanvasGroup g, float alfa, float duracion, float retraso = 0f)
    {
        if (g == null) return null;
        DOTween.Kill(g);
        return DOTween.To(() => g.alpha, x => g.alpha = x, alfa, duracion)
            .SetDelay(retraso).SetEase(Ease.OutCubic).SetUpdate(true).SetId(g);
    }

    static Tween Mover(RectTransform r, Vector2 destino, float duracion, float retraso)
    {
        return DOTween.To(() => r.anchoredPosition, x => r.anchoredPosition = x, destino, duracion)
            .SetDelay(retraso).SetEase(Ease.OutCubic).SetUpdate(true).SetId(r);
    }

    static void QuitarSeleccion()
    {
        // Evita que Enter o las flechas actuen sobre el ultimo boton pulsado
        if (EventSystem.current != null) EventSystem.current.SetSelectedGameObject(null);
    }
}
