# Laboratorio de Físicas V2.2 — Generadores de fuerza

Sandbox 3D en Unity 6 con un **motor de física de partículas propio (sin Rigidbody)**.
Proyecto de la **Actividad 4: Generadores de fuerza**, asignatura *Entornos y Simulación*.

**Autor:** Javier Saavedra

---

## Build ejecutable

Descarga la build y ejecuta el `.exe`:

> **[Descargar Ejecutable.V3.zip](https://github.com/Javier-Saavedra/Laboratorio-de-f-sicas-V2.2/releases/download/v1.0/Ejecutable.V3.zip)** (Windows). Descomprime todo el contenido y ejecuta el `.exe`.

La build muestra todas las simulaciones.

## Documento de diseño

El documento de diseño (modelo conceptual, modelo de variables de estado y modelo matemático) está en este repositorio en PDF:

> **[COMPLETAR: nombre del archivo, por ejemplo `Documento_de_diseno.pdf`]**

---

## Versiones y dependencias

| Componente | Versión |
|---|---|
| Unity | 6000.3.10f1 (Unity 6) |
| Universal Render Pipeline (URP) | 17.3.0 |
| Cinemachine | 2.10.5 |
| Post Processing | 3.5.1 |
| ugui | 2.0.0 |
| DOTween | (asset importado en el proyecto) |
| TextMeshPro | (incluido con Unity) |
| Sistema de entrada | Clásico (Input Manager, sin Input System) |

## Cómo abrir el proyecto

1. Clona el repositorio:
   ```bash
   git clone https://github.com/Javier-Saavedra/Laboratorio-de-f-sicas-V2.2.git
   ```
2. Abre **Unity Hub** → *Add* → selecciona la carpeta clonada.
3. Usa la versión **6000.3.10f1** (Unity la instalará si no la tienes).
4. Espera a que Unity importe los paquetes y abre la escena principal.

---

## Qué hace el proyecto

Cada objeto es una partícula con posición, velocidad, fuerza acumulada, masa (factor × volumen), radio, restitución y fricción. En cada paso fijo (**Δt = 0.02 s**):

1. Los generadores aplican fuerzas (superposición).
2. Integración **Euler semi-implícito**: `a = g + (F − c·v)/m`, `v += a·Δt`, `x += v·Δt`.
3. Colisión con el escenario por **SphereCast**: `v' = (1 − μ)·v_t − e·v_n`.
4. Colisión entre partículas: separación por masa inversa e impulso `j = −(1+ē)(v_rel·n)/(1/mₐ + 1/m_b)`.
5. Actualización visual.

Constantes: gravedad `(0, −9.81, 0)` y arrastre lineal `c = 0.1`.

### Generadores de fuerza

| Fuerza | Fórmula | Tipo |
|---|---|---|
| Viento | `F = S·ŵ + A·(2·Perlin(f·t + oᵢ) − 1)`, f = 0.8 | Depende del tiempo (radio 0 = global) |
| Explosión | `J = S·(1 − d/R)·û`, `Δv = J/m` | Impulso instantáneo |
| Magnetismo | `F = G·m / max(d, d_min)²`, d_min = 0.3 | Central y conservativa, `U = −G·m/d` |
| Vórtice | `F = T·t̂/d − S·r̂⊥/d + L·â`, d_min = 0.2 | No conservativa (trabajo 2πT por vuelta) |
| Repulsión | `F = S·û / max(d, d_min)²`, d_min = 0.5 | Central |

Se admiten hasta **6 puntos de generación por fuerza** (parámetros compartidos); las fuerzas se suman por superposición.

Velocidad terminal `v∞ = S/c` y constante de tiempo `τ = m/c`.

**Verificación:** explosión con S = 15, R = 3 m, d = 0.8 m, m = 1 kg → J = 11 N·s → v = 11 m/s.

---

## Interfaz y control

- Menú de inicio y panel de fuerzas (nombre e icono).
- Marcadores visibles del origen de cada fuerza y arrastre de puntos.
- Portales A/B.
- Control con **teclado y ratón**, o con **mando de Xbox** (mira central).

> **Nota:** el mando de Xbox solo se probó simulando botones por código, no con hardware real. Quedan pendientes con mando los sliders de parámetros y el arrastre de puntos de generación.

> **[COMPLETAR si quieres: tabla de controles de teclado/ratón y mando]**

---

## Limitaciones

- Euler de primer orden: el error crece con Δt.
- `d_min` acota las fuerzas de cuadrado inverso; por debajo de ese radio la fuerza se satura.
- Sin rotación de los cuerpos (no hay momento de inercia ni torque).
- Fricción simplificada: pérdida de velocidad tangencial por contacto.
- Colisiones entre partículas por pares, O(n²).

---

## Uso de IA

Se usó IA como apoyo. Cada script lleva el encabezado **"USO DE IA"**, las líneas modificadas se marcan con `// [IA]` y el detalle completo está en [`USO_DE_IA.md`](USO_DE_IA.md).
