// USO DE IA: archivo creado con asistencia de Claude (Anthropic). Lectura del mando (botones, sticks, gatillos, cruceta, capas RB / LB) con el Input clasico.
// Todo el archivo fue escrito con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using UnityEngine;

/// <summary>
/// Lectura del mando (Xbox en Windows) con el Input clasico. Usa los ejes "Mando ..." de ProjectSettings.
/// No necesita estar en la escena: se actualiza solo la primera vez que se consulta cada frame.
///
/// Botones fisicos: A B X Y LB RB Atras Inicio L3 R3.
/// Botones virtuales con deteccion de pulsacion: cruceta (4) y gatillos LT / RT.
/// </summary>
public static class Mando
{
    public enum Boton
    {
        A, B, X, Y, LB, RB, Atras, Inicio, L3, R3,   // 0-9 = joystick button 0-9
        CrucetaArriba, CrucetaAbajo, CrucetaIzq, CrucetaDer, GatilloIzq, GatilloDer
    }

    /// <summary>Capa en la que se pulso un boton: normal, con RB mantenido (fuerzas) o con LB mantenido (parametros).</summary>
    public enum Capa { Base, Fuerzas, Parametros }

    const int NumFisicos = 10;
    const int NumBotones = 16;
    const float UmbralGatillo = 0.5f;
    const float UmbralStick = 0.3f;

    static int frame = -1;
    static readonly bool[] ahora = new bool[NumBotones];
    static readonly bool[] antes = new bool[NumBotones];
    static readonly Capa[] capaAlPulsar = new Capa[NumBotones];
    static readonly bool[] forzados = new bool[NumBotones];
    static float ultimoUsoMando = -100f;
    static float ultimoUsoRaton = -100f;

    public static Vector2 StickIzq { get { Refrescar(); return new Vector2(Input.GetAxis("Mando LX"), Input.GetAxis("Mando LY")); } }
    public static Vector2 StickDer { get { Refrescar(); return new Vector2(Input.GetAxis("Mando RX"), Input.GetAxis("Mando RY")); } }
    public static float ValorGatilloIzq { get { Refrescar(); return Input.GetAxis("Mando LT"); } }
    public static float ValorGatilloDer { get { Refrescar(); return Input.GetAxis("Mando RT"); } }

    /// <summary>Hay un mando conectado.</summary>
    public static bool Conectado
    {
        get
        {
            foreach (var n in Input.GetJoystickNames())
                if (!string.IsNullOrEmpty(n)) return true;
            return false;
        }
    }

    /// <summary>True si lo ultimo que se uso fue el mando (y no el raton o el teclado).</summary>
    public static bool Activo { get { Refrescar(); return ultimoUsoMando > ultimoUsoRaton; } }

    /// <summary>Posicion del puntero en pantalla: el raton, o el centro de la pantalla (la mira) si se usa el mando.</summary>
    public static Vector3 PunteroPantalla { get { return Activo ? new Vector3(Screen.width * 0.5f, Screen.height * 0.5f, 0f) : Input.mousePosition; } }

    /// <summary>Pruebas: mantiene un boton pulsado por codigo (sin mando fisico). Se suelta con pulsado=false.</summary>
    public static void Simular(Boton b, bool pulsado) { forzados[(int)b] = pulsado; }

    /// <summary>Capa activa ahora mismo segun los botones LB / RB.</summary>
    public static Capa CapaActual { get { Refrescar(); return ahora[(int)Boton.RB] ? Capa.Fuerzas : ahora[(int)Boton.LB] ? Capa.Parametros : Capa.Base; } }

    /// <summary>Boton recien pulsado, contando solo si se pulso en esa capa.</summary>
    public static bool PresionadoEn(Boton b, Capa c) { Refrescar(); return ahora[(int)b] && !antes[(int)b] && capaAlPulsar[(int)b] == c; }

    /// <summary>Boton recien soltado, contando solo si se pulso en esa capa (soltar RB antes no cambia la accion).</summary>
    public static bool SoltadoEn(Boton b, Capa c) { Refrescar(); return !ahora[(int)b] && antes[(int)b] && capaAlPulsar[(int)b] == c; }

    /// <summary>Boton mantenido, contando solo si se pulso en esa capa.</summary>
    public static bool PulsadoEn(Boton b, Capa c) { Refrescar(); return ahora[(int)b] && capaAlPulsar[(int)b] == c; }

    public static bool Pulsado(Boton b) { Refrescar(); return ahora[(int)b]; }
    public static bool Presionado(Boton b) { Refrescar(); return ahora[(int)b] && !antes[(int)b]; }
    public static bool Soltado(Boton b) { Refrescar(); return !ahora[(int)b] && antes[(int)b]; }

    static void Refrescar()
    {
        if (frame == Time.frameCount) return;
        frame = Time.frameCount;

        for (int i = 0; i < NumBotones; i++) antes[i] = ahora[i];

        for (int i = 0; i < NumFisicos; i++)
            ahora[i] = Input.GetKey(KeyCode.JoystickButton0 + i);

        for (int i = 0; i < NumBotones; i++) if (forzados[i]) ahora[i] = true;

        float dx = Input.GetAxisRaw("Mando DPadX");
        float dy = Input.GetAxisRaw("Mando DPadY");
        ahora[(int)Boton.CrucetaDer] = dx > 0.5f;
        ahora[(int)Boton.CrucetaIzq] = dx < -0.5f;
        ahora[(int)Boton.CrucetaArriba] = dy > 0.5f;
        ahora[(int)Boton.CrucetaAbajo] = dy < -0.5f;
        ahora[(int)Boton.GatilloIzq] = Input.GetAxis("Mando LT") > UmbralGatillo;
        ahora[(int)Boton.GatilloDer] = Input.GetAxis("Mando RT") > UmbralGatillo;

        for (int i = 0; i < NumBotones; i++) if (forzados[i]) ahora[i] = true;

        Capa capa = ahora[(int)Boton.RB] ? Capa.Fuerzas : ahora[(int)Boton.LB] ? Capa.Parametros : Capa.Base;
        for (int i = 0; i < NumBotones; i++) if (ahora[i] && !antes[i]) capaAlPulsar[i] = capa;

        // Quien se uso ultimo: el mando o el raton/teclado
        bool mando = Input.GetAxis("Mando LX") != 0f || Input.GetAxis("Mando LY") != 0f ||
                     Input.GetAxis("Mando RX") != 0f || Input.GetAxis("Mando RY") != 0f;
        for (int i = 0; i < NumBotones && !mando; i++) if (ahora[i]) mando = true;
        if (mando && (Mathf.Abs(Input.GetAxis("Mando LX")) > UmbralStick || Mathf.Abs(Input.GetAxis("Mando LY")) > UmbralStick ||
                      Mathf.Abs(Input.GetAxis("Mando RX")) > UmbralStick || Mathf.Abs(Input.GetAxis("Mando RY")) > UmbralStick ||
                      AlgunBoton()))
            ultimoUsoMando = Time.unscaledTime;

        if (Input.GetAxisRaw("Mouse X") != 0f || Input.GetAxisRaw("Mouse Y") != 0f || Input.anyKeyDown && !AlgunBotonMando())
            ultimoUsoRaton = Time.unscaledTime;
    }

    static bool AlgunBoton()
    {
        for (int i = 0; i < NumBotones; i++) if (ahora[i]) return true;
        return false;
    }

    // anyKeyDown tambien se activa con botones del mando: se descarta si es uno de ellos
    static bool AlgunBotonMando()
    {
        for (int i = 0; i < NumFisicos; i++)
            if (Input.GetKeyDown(KeyCode.JoystickButton0 + i)) return true;
        return false;
    }
}
