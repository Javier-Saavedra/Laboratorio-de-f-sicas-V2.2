// USO DE IA: archivo creado con asistencia de Claude (Anthropic). Mira en el centro de la pantalla cuando se usa el mando.
// Todo el archivo fue escrito con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using UnityEngine;
using UnityEngine.UI;

/// <summary>
/// Mira en el centro de la pantalla. Solo se ve cuando se usa el mando (con el raton no hace falta)
/// y no esta abierto el menu. Es el puntero con el que se crean y borran objetos y se colocan portales.
/// </summary>
[RequireComponent(typeof(Image))]
public class MiraMando : MonoBehaviour
{
    public float velocidadFade = 12f;

    Image imagen;
    CanvasGroup grupo;

    void Awake()
    {
        imagen = GetComponent<Image>();
        imagen.raycastTarget = false;
        grupo = GetComponent<CanvasGroup>();
        if (grupo == null) grupo = gameObject.AddComponent<CanvasGroup>();
        grupo.alpha = 0f;
        grupo.blocksRaycasts = false;
        grupo.interactable = false;
    }

    void Update()
    {
        bool ver = Mando.Activo && !MenuInicio.Abierto;
        grupo.alpha = Mathf.MoveTowards(grupo.alpha, ver ? 1f : 0f, velocidadFade * Time.unscaledDeltaTime);
    }
}
