using DG.Tweening;
using TMPro;
using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;

/// <summary>
/// Efecto de los botones del menu: crece al pasar el mouse, se hunde al pulsar y cambia de color.
/// Usa tiempo sin escala, asi funciona aunque Time.timeScale este alterado (tecla Z).
/// </summary>
[RequireComponent(typeof(Button))]
public class MenuBoton : MonoBehaviour, IPointerEnterHandler, IPointerExitHandler, IPointerDownHandler, IPointerUpHandler
{
    public Image fondo;
    public Image borde;
    public TMP_Text texto;

    [Header("Colores")]
    public Color fondoNormal = new Color(1f, 1f, 1f, 0.06f);
    public Color fondoHover = new Color(1f, 1f, 1f, 0.13f);
    public Color bordeNormal = new Color(1f, 1f, 1f, 0.2f);
    public Color bordeHover = new Color(0.35f, 0.75f, 1f, 0.9f);
    public Color textoNormal = new Color(1f, 1f, 1f, 0.92f);
    public Color textoHover = Color.white;

    [Header("Movimiento")]
    [Range(1f, 1.15f)] public float escalaHover = 1.04f;
    [Range(0.9f, 1f)] public float escalaPulsado = 0.97f;

    Button boton;
    bool dentro;
    bool pulsado;

    void Awake()
    {
        boton = GetComponent<Button>();
        EstablecerEstado(false);
    }

    void OnEnable()
    {
        dentro = false;
        pulsado = false;
        EstablecerEstado(false);
    }

    void OnDisable()
    {
        DOTween.Kill(this);
    }

    /// <summary>Pone los colores y la escala de un estado sin animar (tambien se usa desde el editor).</summary>
    public void EstablecerEstado(bool hover)
    {
        if (fondo != null) fondo.color = hover ? fondoHover : fondoNormal;
        if (borde != null) borde.color = hover ? bordeHover : bordeNormal;
        if (texto != null) texto.color = hover ? textoHover : textoNormal;
        transform.localScale = Vector3.one * (hover ? escalaHover : 1f);
    }

    public void OnPointerEnter(PointerEventData e)
    {
        if (!Activo()) return;
        dentro = true;
        Animar(0.16f);
    }

    public void OnPointerExit(PointerEventData e)
    {
        dentro = false;
        pulsado = false;
        Animar(0.22f);
    }

    public void OnPointerDown(PointerEventData e)
    {
        if (!Activo()) return;
        pulsado = true;
        Animar(0.08f);
    }

    public void OnPointerUp(PointerEventData e)
    {
        pulsado = false;
        Animar(0.12f);
    }

    bool Activo()
    {
        return boton == null || boton.IsInteractable();
    }

    void Animar(float duracion)
    {
        DOTween.Kill(this);

        float escala = pulsado ? escalaPulsado : (dentro ? escalaHover : 1f);
        transform.DOScale(escala, duracion).SetEase(Ease.OutCubic).SetUpdate(true).SetId(this);

        TweenColor(fondo, dentro ? fondoHover : fondoNormal, duracion);
        TweenColor(borde, dentro ? bordeHover : bordeNormal, duracion);
        TweenColor(texto, dentro ? textoHover : textoNormal, duracion);
    }

    void TweenColor(Graphic g, Color destino, float duracion)
    {
        if (g == null) return;
        DOTween.To(() => g.color, x => g.color = x, destino, duracion)
            .SetEase(Ease.OutCubic).SetUpdate(true).SetId(this);
    }
}
