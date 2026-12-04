// USO DE IA: archivo modificado con asistencia de Claude (Anthropic). Boton y nota de la vista de mando en la ventana Controles.
// Las lineas marcadas con [IA] fueron agregadas con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).
#if UNITY_EDITOR
using System.Collections.Generic;
using System.IO;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

/// <summary>
/// Construye el menu de inicio en la escena activa: genera los sprites (esquinas redondeadas, borde, orbe,
/// degradado), arma el Canvas "MenuInicio" completo y conecta todas las referencias del script MenuInicio.
/// Se ejecuta desde Tools > Menu > Construir menu de inicio. Es repetible: reemplaza el menu anterior.
/// Una vez construido, el menu vive en la escena y este script ya no hace falta.
/// </summary>
public static class MenuInicioBuilder
{
    const string CarpetaSprites = "Assets/Art/Sprites/Menu";

    static readonly Color ColFondo = new Color(0.055f, 0.065f, 0.095f, 1f);
    static readonly Color ColAcento = new Color(0.35f, 0.75f, 1f, 1f);
    static readonly Color ColVioleta = new Color(0.55f, 0.48f, 1f, 1f);
    static readonly Color ColSuave = new Color(0.8f, 0.84f, 0.92f, 1f);

    static Sprite spRedondo, spBorde, spOrbe, spDegradado;

    class DefFila
    {
        public string id, texto;
        public DefFila(string i, string t) { id = i; texto = t; }
    }

    [MenuItem("Tools/Menu/Construir menu de inicio")]
    public static void Construir()
    {
        if (Application.isPlaying)
        {
            Debug.LogError("Sal del Play Mode antes de construir el menu.");
            return;
        }

        CrearSprites();

        var previo = GameObject.Find("MenuInicio");
        if (previo != null) Undo.DestroyObjectImmediate(previo);

        // ── Canvas raiz ──
        var raiz = new GameObject("MenuInicio", typeof(RectTransform), typeof(Canvas), typeof(CanvasScaler), typeof(GraphicRaycaster));
        Undo.RegisterCreatedObjectUndo(raiz, "Crear menu de inicio");
        var canvas = raiz.GetComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 100;
        var escalador = raiz.GetComponent<CanvasScaler>();
        escalador.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        escalador.referenceResolution = new Vector2(1920f, 1080f);
        escalador.screenMatchMode = CanvasScaler.ScreenMatchMode.MatchWidthOrHeight;
        escalador.matchWidthOrHeight = 0.5f;
        var menu = raiz.AddComponent<MenuInicio>();

        // ── Contenido (todo lo que se oculta al jugar) ──
        var contenidoRt = Rect("Contenido", raiz.transform);
        Estirar(contenidoRt);
        var contenido = contenidoRt.gameObject.AddComponent<CanvasGroup>();

        var tinte = Imagen("Tinte", contenidoRt, null, new Color(0.02f, 0.03f, 0.06f, 0.38f), false, 1f, true);
        Estirar(tinte.rectTransform);

        var orbesRt = Rect("Orbes", contenidoRt);
        Estirar(orbesRt);
        var orbes = orbesRt.gameObject.AddComponent<FondoFlotante>();
        orbes.sprite = spOrbe;
        orbes.colores = new[] { ColAcento, ColVioleta, Color.white };

        var degradado = Imagen("Degradado", contenidoRt, spDegradado, new Color(0.03f, 0.045f, 0.08f, 0.97f), false, 1f, false);
        Estirar(degradado.rectTransform);

        // ── Columna izquierda: titulo y botones ──
        var principalRt = Rect("Principal", contenidoRt);
        Estirar(principalRt);
        var principal = principalRt.gameObject.AddComponent<CanvasGroup>();

        var izq = new Vector2(0f, 0.5f);
        const float x0 = 140f;

        var etiqueta = Texto("Etiqueta", principalRt, "SIMULADOR DE FÍSICA DE PARTÍCULAS", 26f, ColAcento, FontStyles.Bold, TextAlignmentOptions.Left, 10f);
        Anclar(etiqueta.rectTransform, izq, izq, new Vector2(x0, 320f), new Vector2(1000f, 40f));

        var linea = Imagen("Linea", principalRt, spRedondo, ColAcento, true, 1f, false);
        Anclar(linea.rectTransform, izq, izq, new Vector2(x0, 272f), new Vector2(96f, 6f));

        var titulo = Texto("Titulo", principalRt, "Sandbox\n<color=#59BFFF>de Física</color>", 132f, Color.white, FontStyles.Bold, TextAlignmentOptions.Left, 0f);
        titulo.lineSpacing = -20f;
        Anclar(titulo.rectTransform, izq, izq, new Vector2(x0, 95f), new Vector2(1000f, 300f));

        var subtitulo = Texto("Subtitulo", principalRt, "Crea objetos, activa fuerzas y atraviesa portales en un motor de partículas propio.", 30f,
            new Color(ColSuave.r, ColSuave.g, ColSuave.b, 0.85f), FontStyles.Normal, TextAlignmentOptions.TopLeft, 0f);
        Anclar(subtitulo.rectTransform, izq, izq, new Vector2(x0, -130f), new Vector2(700f, 110f));

        TextMeshProUGUI txtIniciar, txtControles, txtSalir;
        var bIniciar = CrearBoton("BotonIniciar", principalRt, "INICIAR SIMULACIÓN", new Vector2(580f, 76f), true, ColAcento, out txtIniciar);
        Anclar((RectTransform)bIniciar.transform, izq, izq, new Vector2(x0, -248f), new Vector2(580f, 76f));
        var bControles = CrearBoton("BotonControles", principalRt, "CONTROLES", new Vector2(580f, 76f), false, ColAcento, out txtControles);
        Anclar((RectTransform)bControles.transform, izq, izq, new Vector2(x0, -336f), new Vector2(580f, 76f));
        var bSalir = CrearBoton("BotonSalir", principalRt, "SALIR", new Vector2(580f, 76f), false, new Color(1f, 0.45f, 0.5f, 0.95f), out txtSalir);
        Anclar((RectTransform)bSalir.transform, izq, izq, new Vector2(x0, -424f), new Vector2(580f, 76f));

        var pie = Texto("Pie", principalRt, "ESC · volver al menú        CLIC DERECHO · mover la vista", 22f,
            new Color(1f, 1f, 1f, 0.45f), FontStyles.Normal, TextAlignmentOptions.Left, 2f);
        Anclar(pie.rectTransform, izq, izq, new Vector2(x0, -505f), new Vector2(1000f, 30f));

        // ── Ventana de controles ──
        var controlesRt = Rect("Controles", contenidoRt);
        Estirar(controlesRt);
        var controles = controlesRt.gameObject.AddComponent<CanvasGroup>();

        var velo = Imagen("Velo", controlesRt, null, new Color(0.02f, 0.03f, 0.05f, 0.74f), false, 1f, true);
        Estirar(velo.rectTransform);

        var centro = new Vector2(0.5f, 0.5f);
        var tarjeta = Imagen("Tarjeta", controlesRt, spRedondo, new Color(ColFondo.r, ColFondo.g, ColFondo.b, 0.97f), true, 30f / 40f, true);
        Anclar(tarjeta.rectTransform, centro, centro, Vector2.zero, new Vector2(1560f, 820f));
        var tarjetaBorde = Imagen("Borde", tarjeta.transform, spBorde, new Color(ColAcento.r, ColAcento.g, ColAcento.b, 0.35f), true, 30f / 40f, false);
        Estirar(tarjetaBorde.rectTransform);

        var arribaIzq = new Vector2(0f, 1f);
        var tituloCtl = Texto("Titulo", tarjeta.transform, "Controles", 56f, Color.white, FontStyles.Bold, TextAlignmentOptions.Left, 0f);
        Anclar(tituloCtl.rectTransform, arribaIzq, arribaIzq, new Vector2(64f, -44f), new Vector2(900f, 70f));
        var subCtl = Texto("Subtitulo", tarjeta.transform, "Todo lo que puedes hacer dentro de la simulación.", 26f, ColSuave, FontStyles.Normal, TextAlignmentOptions.Left, 0f);
        Anclar(subCtl.rectTransform, arribaIzq, arribaIzq, new Vector2(64f, -118f), new Vector2(1432f, 36f)); // [IA] mas ancho para el texto de la vista de mando

        var separador = Imagen("Separador", tarjeta.transform, null, new Color(1f, 1f, 1f, 0.1f), false, 1f, false);
        separador.rectTransform.anchorMin = new Vector2(0f, 1f);
        separador.rectTransform.anchorMax = new Vector2(1f, 1f);
        separador.rectTransform.pivot = new Vector2(0.5f, 1f);
        separador.rectTransform.sizeDelta = new Vector2(-128f, 2f);
        separador.rectTransform.anchoredPosition = new Vector2(0f, -176f);

        string[] titulosCol = { "CONSTRUIR", "FUERZAS", "CÁMARA Y MENÚ" };
        DefFila[][] columnas =
        {
            new[]
            {
                new DefFila("crear", "Crear el objeto elegido"),
                new DefFila("borrar", "Borrar un objeto"),
                new DefFila("ciclo", "Cambiar de objeto"),
                new DefFila("portales", "Colocar portal A / B"),
                new DefFila("fisica", "Iniciar / pausar la física"),
                new DefFila("reiniciar", "Reiniciar la simulación")
            },
            new[]
            {
                new DefFila("viento", "Viento"),
                new DefFila("explosion", "Explosión"),
                new DefFila("magnetismo", "Magnetismo"),
                new DefFila("vortice", "Vórtice"),
                new DefFila("repulsion", "Repulsión"),
                new DefFila("gravedad", "Gravedad alterada"),
                new DefFila("tiempo", "Tiempo lento")
            },
            new[]
            {
                new DefFila("camara", "Mover la cámara"),
                new DefFila("mirar", "Mirar alrededor"),
                new DefFila("rueda", "Distancia del cursor"),
                new DefFila("menu", "Volver al menú")
            }
        };

        var filasLista = new List<MenuInicio.FilaControl>();
        var medioIzq = new Vector2(0f, 0.5f);
        for (int c = 0; c < columnas.Length; c++)
        {
            float x = 64f + c * 500f;

            var cab = Texto("Cabecera" + c, tarjeta.transform, titulosCol[c], 22f, ColAcento, FontStyles.Bold, TextAlignmentOptions.Left, 6f);
            Anclar(cab.rectTransform, arribaIzq, arribaIzq, new Vector2(x, -204f), new Vector2(460f, 30f));

            for (int f = 0; f < columnas[c].Length; f++)
            {
                var def = columnas[c][f];
                var fila = Rect("Fila_" + def.id, tarjeta.transform);
                Anclar(fila, arribaIzq, arribaIzq, new Vector2(x, -252f - f * 58f), new Vector2(460f, 50f));

                var chip = Imagen("Tecla", fila, spRedondo, new Color(ColAcento.r, ColAcento.g, ColAcento.b, 0.14f), true, 30f / 20f, false);
                Anclar(chip.rectTransform, medioIzq, medioIzq, Vector2.zero, new Vector2(190f, 40f));
                var txtTecla = Texto("Texto", chip.transform, "?", 20f, new Color(0.78f, 0.93f, 1f, 1f), FontStyles.Bold, TextAlignmentOptions.Center, 1f);
                Estirar(txtTecla.rectTransform, 8f, 0f, 8f, 0f);
                txtTecla.enableAutoSizing = true;
                txtTecla.fontSizeMin = 13f;
                txtTecla.fontSizeMax = 20f;

                var desc = Texto("Descripcion", fila, def.texto, 21f, ColSuave, FontStyles.Normal, TextAlignmentOptions.Left, 0f);
                Anclar(desc.rectTransform, medioIzq, medioIzq, new Vector2(208f, 0f), new Vector2(252f, 50f));
                desc.enableAutoSizing = true;
                desc.fontSizeMin = 15f;
                desc.fontSizeMax = 21f;

                filasLista.Add(new MenuInicio.FilaControl { id = def.id, tecla = txtTecla });
            }
        }

        TextMeshProUGUI txtVolver;
        var bVolver = CrearBoton("BotonVolver", tarjeta.transform, "VOLVER", new Vector2(260f, 64f), false, ColAcento, out txtVolver);
        Anclar((RectTransform)bVolver.transform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 40f), new Vector2(260f, 64f));

        // [IA] Boton para cambiar entre la vista de teclado y la de mando, y nota con las combinaciones extra del mando
        TextMeshProUGUI txtVista;
        var bVista = CrearBoton("BotonVista", tarjeta.transform, "VER MANDO  ·  X", new Vector2(440f, 64f), false, ColAcento, out txtVista);
        Anclar((RectTransform)bVista.transform, Vector2.zero, Vector2.zero, new Vector2(64f, 40f), new Vector2(440f, 64f));
        txtVista.enableAutoSizing = true;
        txtVista.fontSizeMin = 16f;
        txtVista.fontSizeMax = 26f;
        txtVista.characterSpacing = 3f;
        txtVista.margin = new Vector4(24f, 0f, 24f, 0f);
        var notaMando = Texto("NotaMando", tarjeta.transform,
            "LB + B / X / Y / R3  poner una fuerza fija en la mira   ·   LB + A  quitar la más cercana   ·   L3  ver todas las fuerzas",
            20f, ColSuave, FontStyles.Normal, TextAlignmentOptions.Left, 0f);
        Anclar(notaMando.rectTransform, arribaIzq, arribaIzq, new Vector2(64f, -668f), new Vector2(1432f, 30f));

        // ── Aviso (fuera de Contenido: sigue visible cuando el menu se oculta) ──
        var avisoImg = Imagen("Aviso", raiz.transform, spRedondo, new Color(ColFondo.r, ColFondo.g, ColFondo.b, 0.92f), true, 30f / 32f, false);
        Anclar(avisoImg.rectTransform, new Vector2(0.5f, 0f), new Vector2(0.5f, 0f), new Vector2(0f, 64f), new Vector2(760f, 64f));
        var avisoBorde = Imagen("Borde", avisoImg.transform, spBorde, new Color(ColAcento.r, ColAcento.g, ColAcento.b, 0.45f), true, 30f / 32f, false);
        Estirar(avisoBorde.rectTransform);
        var avisoTexto = Texto("Texto", avisoImg.transform, "", 26f, Color.white, FontStyles.Normal, TextAlignmentOptions.Center, 1f);
        Estirar(avisoTexto.rectTransform);
        var avisoGrupo = avisoImg.gameObject.AddComponent<CanvasGroup>();

        // ── HUD existente: se le agrega un CanvasGroup para poder ocultarlo ──
        CanvasGroup hudGrupo = null;
        var hud = GameObject.Find("Canvas");
        if (hud != null)
        {
            hudGrupo = hud.GetComponent<CanvasGroup>();
            if (hudGrupo == null) hudGrupo = Undo.AddComponent<CanvasGroup>(hud);
        }
        else
        {
            Debug.LogWarning("No se encontro el Canvas del HUD; el menu no podra ocultarlo.");
        }

        // ── Referencias ──
        menu.contenido = contenido;
        menu.principal = principal;
        menu.controles = controles;
        menu.tarjetaControles = tarjeta.rectTransform;
        menu.aviso = avisoGrupo;
        menu.textoAviso = avisoTexto;
        menu.hud = hudGrupo;
        menu.elementosEntrada = new[]
        {
            Grupo(etiqueta.gameObject), Grupo(linea.gameObject), Grupo(titulo.gameObject), Grupo(subtitulo.gameObject),
            Grupo(bIniciar.gameObject), Grupo(bControles.gameObject), Grupo(bSalir.gameObject), Grupo(pie.gameObject)
        };
        menu.botonIniciar = bIniciar;
        menu.botonControles = bControles;
        menu.botonSalir = bSalir;
        menu.botonVolver = bVolver;
        menu.botonVista = bVista; // [IA]
        menu.textoBotonVista = txtVista; // [IA]
        menu.subtituloControles = subCtl; // [IA]
        menu.notaMando = notaMando; // [IA]
        menu.textoBotonIniciar = txtIniciar;
        menu.filas = filasLista.ToArray();

        var cam = Object.FindFirstObjectByType<UnityTemplateProjects.SimpleCameraController>(FindObjectsInactive.Include);
        menu.camara = cam != null ? cam.transform : null;
        if (cam == null) Debug.LogWarning("No se encontro SimpleCameraController; la camara no se mecera de fondo.");

        var bloquear = new List<Behaviour>();
        Agregar<UnityTemplateProjects.SimpleCameraController>(bloquear);
        Agregar<Spawner>(bloquear);
        Agregar<PortalPlacer>(bloquear);
        Agregar<PhysicsPropertyManager>(bloquear);
        Agregar<SpawnedObjectManager>(bloquear);
        Agregar<InputManager>(bloquear);
        menu.bloquear = bloquear.ToArray();

        PonerCapaUI(raiz);

        EditorUtility.SetDirty(menu);
        Selection.activeGameObject = raiz;
        var escena = SceneManager.GetActiveScene();
        EditorSceneManager.MarkSceneDirty(escena);
        EditorSceneManager.SaveScene(escena);
        Debug.Log("Menu de inicio construido y escena guardada (" + escena.path + ").");
    }

    // ───────────────────────── Sprites ─────────────────────────

    static void CrearSprites()
    {
        if (!AssetDatabase.IsValidFolder(CarpetaSprites)) AssetDatabase.CreateFolder("Assets/Art/Sprites", "Menu");

        spRedondo = CrearSprite("UI_Redondo", 64, 64, new Vector4(30f, 30f, 30f, 30f),
            (x, y) => new Color(1f, 1f, 1f, Mathf.Clamp01(0.5f - DistRedondo(x, y, 64, 30f))));

        spBorde = CrearSprite("UI_Borde", 64, 64, new Vector4(30f, 30f, 30f, 30f), (x, y) =>
        {
            float d = DistRedondo(x, y, 64, 30f);
            float exterior = Mathf.Clamp01(0.5f - d);
            float interior = Mathf.Clamp01(0.5f - (d + 2f));
            return new Color(1f, 1f, 1f, exterior * (1f - interior));
        });

        spOrbe = CrearSprite("UI_Orbe", 128, 128, Vector4.zero, (x, y) =>
        {
            float dx = (x + 0.5f - 64f) / 64f;
            float dy = (y + 0.5f - 64f) / 64f;
            float r = Mathf.Sqrt(dx * dx + dy * dy);
            return new Color(1f, 1f, 1f, Mathf.Pow(Mathf.Clamp01(1f - r), 1.7f));
        });

        spDegradado = CrearSprite("UI_Degradado", 256, 4, Vector4.zero, (x, y) =>
        {
            float t = x / 255f;
            float s = Mathf.Clamp01((t - 0.30f) / 0.65f);
            s = s * s * (3f - 2f * s);
            return new Color(1f, 1f, 1f, 1f - s);
        });
    }

    // Distancia con signo a un cuadrado de esquinas redondeadas (negativa dentro)
    static float DistRedondo(int x, int y, int n, float radio)
    {
        float px = Mathf.Abs(x + 0.5f - n * 0.5f) - (n * 0.5f - radio);
        float py = Mathf.Abs(y + 0.5f - n * 0.5f) - (n * 0.5f - radio);
        float fuera = new Vector2(Mathf.Max(px, 0f), Mathf.Max(py, 0f)).magnitude;
        float dentro = Mathf.Min(Mathf.Max(px, py), 0f);
        return fuera + dentro - radio;
    }

    static Sprite CrearSprite(string nombre, int ancho, int alto, Vector4 borde, System.Func<int, int, Color> pixel)
    {
        string ruta = CarpetaSprites + "/" + nombre + ".png";

        var tex = new Texture2D(ancho, alto, TextureFormat.RGBA32, false);
        var colores = new Color[ancho * alto];
        for (int y = 0; y < alto; y++)
            for (int x = 0; x < ancho; x++)
                colores[y * ancho + x] = pixel(x, y);
        tex.SetPixels(colores);
        tex.Apply();
        File.WriteAllBytes(Path.GetFullPath(ruta), tex.EncodeToPNG());
        Object.DestroyImmediate(tex);

        AssetDatabase.ImportAsset(ruta, ImportAssetOptions.ForceUpdate);
        var imp = (TextureImporter)AssetImporter.GetAtPath(ruta);
        imp.textureType = TextureImporterType.Sprite;
        imp.spriteImportMode = SpriteImportMode.Single;
        imp.spriteBorder = borde;
        imp.spritePixelsPerUnit = 100f;
        imp.mipmapEnabled = false;
        imp.alphaIsTransparency = true;
        imp.textureCompression = TextureImporterCompression.Uncompressed;
        imp.wrapMode = TextureWrapMode.Clamp;
        imp.filterMode = FilterMode.Bilinear;
        imp.SaveAndReimport();

        return AssetDatabase.LoadAssetAtPath<Sprite>(ruta);
    }

    // ───────────────────────── Ayudas de UI ─────────────────────────

    static RectTransform Rect(string nombre, Transform padre)
    {
        var go = new GameObject(nombre, typeof(RectTransform));
        go.transform.SetParent(padre, false);
        return (RectTransform)go.transform;
    }

    static void Estirar(RectTransform r, float izq = 0f, float abajo = 0f, float der = 0f, float arriba = 0f)
    {
        r.anchorMin = Vector2.zero;
        r.anchorMax = Vector2.one;
        r.offsetMin = new Vector2(izq, abajo);
        r.offsetMax = new Vector2(-der, -arriba);
    }

    static void Anclar(RectTransform r, Vector2 ancla, Vector2 pivote, Vector2 pos, Vector2 tam)
    {
        r.anchorMin = ancla;
        r.anchorMax = ancla;
        r.pivot = pivote;
        r.anchoredPosition = pos;
        r.sizeDelta = tam;
    }

    static Image Imagen(string nombre, Transform padre, Sprite sprite, Color color, bool sliced, float multiplicador, bool bloqueaRaycast)
    {
        var r = Rect(nombre, padre);
        var img = r.gameObject.AddComponent<Image>();
        img.sprite = sprite;
        img.color = color;
        img.type = sliced ? Image.Type.Sliced : Image.Type.Simple;
        img.pixelsPerUnitMultiplier = multiplicador;
        img.raycastTarget = bloqueaRaycast;
        return img;
    }

    static TextMeshProUGUI Texto(string nombre, Transform padre, string contenido, float tam, Color color,
        FontStyles estilo, TextAlignmentOptions alineacion, float espaciado)
    {
        var r = Rect(nombre, padre);
        var t = r.gameObject.AddComponent<TextMeshProUGUI>();
        t.text = contenido;
        t.fontSize = tam;
        t.color = color;
        t.fontStyle = estilo;
        t.alignment = alineacion;
        t.characterSpacing = espaciado;
        t.raycastTarget = false;
        return t;
    }

    static Button CrearBoton(string nombre, Transform padre, string etiqueta, Vector2 tam, bool primario, Color bordeHover, out TextMeshProUGUI texto)
    {
        // El radio del sprite es 30 px; el multiplicador lo ajusta a media altura para que quede como una pildora
        float mult = 30f / (tam.y * 0.5f);

        var fondo = Imagen(nombre, padre, spRedondo, Color.white, true, mult, true);
        fondo.rectTransform.sizeDelta = tam;

        var boton = fondo.gameObject.AddComponent<Button>();
        boton.targetGraphic = fondo;
        boton.transition = Selectable.Transition.None;
        var nav = boton.navigation;
        nav.mode = Navigation.Mode.None;
        boton.navigation = nav;

        var borde = Imagen("Borde", fondo.transform, spBorde, Color.white, true, mult, false);
        Estirar(borde.rectTransform);

        texto = Texto("Texto", fondo.transform, etiqueta, primario ? 30f : 28f, Color.white, FontStyles.Bold, TextAlignmentOptions.Center, 5f);
        Estirar(texto.rectTransform);

        var efecto = fondo.gameObject.AddComponent<MenuBoton>();
        efecto.fondo = fondo;
        efecto.borde = borde;
        efecto.texto = texto;
        if (primario)
        {
            efecto.fondoNormal = ColAcento;
            efecto.fondoHover = new Color(0.62f, 0.88f, 1f, 1f);
            efecto.bordeNormal = new Color(1f, 1f, 1f, 0f);
            efecto.bordeHover = new Color(1f, 1f, 1f, 0.55f);
            efecto.textoNormal = new Color(0.03f, 0.06f, 0.10f, 1f);
            efecto.textoHover = efecto.textoNormal;
        }
        else
        {
            efecto.fondoNormal = new Color(1f, 1f, 1f, 0.06f);
            efecto.fondoHover = new Color(1f, 1f, 1f, 0.13f);
            efecto.bordeNormal = new Color(1f, 1f, 1f, 0.2f);
            efecto.bordeHover = bordeHover;
            efecto.textoNormal = new Color(1f, 1f, 1f, 0.92f);
            efecto.textoHover = Color.white;
        }
        efecto.EstablecerEstado(false);
        return boton;
    }

    static CanvasGroup Grupo(GameObject go)
    {
        var g = go.GetComponent<CanvasGroup>();
        return g != null ? g : go.AddComponent<CanvasGroup>();
    }

    static void Agregar<T>(List<Behaviour> lista) where T : Behaviour
    {
        var o = Object.FindFirstObjectByType<T>(FindObjectsInactive.Include);
        if (o != null) lista.Add(o);
        else Debug.LogWarning("No se encontro " + typeof(T).Name + " en la escena.");
    }

    static void PonerCapaUI(GameObject go)
    {
        go.layer = LayerMask.NameToLayer("UI");
        foreach (Transform hijo in go.transform) PonerCapaUI(hijo.gameObject);
    }
}
#endif
