using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Fondo decorativo del menu: orbes de luz translucidos que flotan lentamente, como particulas en suspension.
/// Se crean al empezar con una semilla fija, asi el resultado es siempre el mismo.
/// </summary>
public class FondoFlotante : MonoBehaviour
{
    public Sprite sprite;
    [Min(1)] public int cantidad = 26;
    public Vector2 rangoTamano = new Vector2(120f, 520f);
    public Color[] colores = { new Color(0.35f, 0.75f, 1f), new Color(0.55f, 0.48f, 1f), Color.white };
    [Range(0f, 1f)] public float opacidadMin = 0.06f;
    [Range(0f, 1f)] public float opacidadMax = 0.2f;
    [Tooltip("Multiplicador de la velocidad de movimiento.")]
    public float velocidad = 1f;
    public int semilla = 11;

    class Orbe
    {
        public RectTransform rt;
        public Image img;
        public float alfa;
        public Vector2 amplitud;
        public Vector2 vel;
        public Vector2 fase;
        public float pulso;
        public float fasePulso;
    }

    readonly List<Orbe> orbes = new List<Orbe>();

    void Awake()
    {
        Crear();
    }

    void Crear()
    {
        if (sprite == null) return;

        var rnd = new System.Random(semilla);
        for (int i = 0; i < cantidad; i++)
        {
            var go = new GameObject("Orbe " + i, typeof(RectTransform), typeof(CanvasRenderer), typeof(Image));
            go.layer = gameObject.layer;
            go.transform.SetParent(transform, false);

            var rt = (RectTransform)go.transform;
            rt.anchorMin = rt.anchorMax = new Vector2(Aleatorio(rnd, 0.02f, 1f), Aleatorio(rnd, 0f, 1f));
            float tam = Aleatorio(rnd, rangoTamano.x, rangoTamano.y);
            rt.sizeDelta = new Vector2(tam, tam);

            Color baseColor = colores != null && colores.Length > 0 ? colores[rnd.Next(colores.Length)] : Color.white;
            float alfa = Aleatorio(rnd, opacidadMin, opacidadMax);

            var img = go.GetComponent<Image>();
            img.sprite = sprite;
            img.raycastTarget = false;
            img.color = new Color(baseColor.r, baseColor.g, baseColor.b, alfa);

            orbes.Add(new Orbe
            {
                rt = rt,
                img = img,
                alfa = alfa,
                amplitud = new Vector2(Aleatorio(rnd, 20f, 90f), Aleatorio(rnd, 20f, 90f)),
                vel = new Vector2(Aleatorio(rnd, 0.05f, 0.18f), Aleatorio(rnd, 0.05f, 0.18f)),
                fase = new Vector2(Aleatorio(rnd, 0f, 6.28f), Aleatorio(rnd, 0f, 6.28f)),
                pulso = Aleatorio(rnd, 0.2f, 0.6f),
                fasePulso = Aleatorio(rnd, 0f, 6.28f)
            });
        }
    }

    void Update()
    {
        float t = Time.unscaledTime * velocidad;
        for (int i = 0; i < orbes.Count; i++)
        {
            var o = orbes[i];
            o.rt.anchoredPosition = new Vector2(
                Mathf.Sin(t * o.vel.x + o.fase.x) * o.amplitud.x,
                Mathf.Cos(t * o.vel.y + o.fase.y) * o.amplitud.y);

            var c = o.img.color;
            c.a = o.alfa * (0.75f + 0.25f * Mathf.Sin(t * o.pulso + o.fasePulso));
            o.img.color = c;
        }
    }

    static float Aleatorio(System.Random r, float a, float b)
    {
        return a + (float)r.NextDouble() * (b - a);
    }
}
