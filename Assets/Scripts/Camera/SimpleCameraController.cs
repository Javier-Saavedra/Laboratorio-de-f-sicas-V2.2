// USO DE IA: archivo modificado con asistencia de Claude (Anthropic). Movimiento y giro de camara con el mando.
// Las lineas marcadas con [IA] fueron agregadas con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

#if ENABLE_INPUT_SYSTEM && ENABLE_INPUT_SYSTEM_PACKAGE
#define USE_INPUT_SYSTEM
    using UnityEngine.InputSystem;
    using UnityEngine.InputSystem.Controls;
#endif

using UnityEngine;
using Cinemachine;

namespace UnityTemplateProjects
{
    public class SimpleCameraController : MonoBehaviour
    {
        class CameraState
        {
            public float yaw;
            public float pitch;
            public float roll;
            public float x;
            public float y;
            public float z;

            public void SetFromTransform(Transform t)
            {
                pitch = t.eulerAngles.x;
                yaw = t.eulerAngles.y;
                roll = t.eulerAngles.z;
                x = t.position.x;
                y = t.position.y;
                z = t.position.z;
            }

            public void Translate(Vector3 translation, Collider bounds = null)
            {
                Vector3 rotatedTranslation = Quaternion.Euler(pitch, yaw, roll) * translation;

                if(bounds != null){
                    Vector3 p = new Vector3(x, y, z) + rotatedTranslation;
                    if(!bounds.bounds.Contains(p))
                    {
                        rotatedTranslation = Vector3.zero;
                    }
                }

                x += rotatedTranslation.x;
                y += rotatedTranslation.y;
                z += rotatedTranslation.z;

                
            }

            public void LerpTowards(CameraState target, float positionLerpPct, float rotationLerpPct)
            {
                yaw = Mathf.Lerp(yaw, target.yaw, rotationLerpPct);
                pitch = Mathf.Lerp(pitch, target.pitch, rotationLerpPct);
                roll = Mathf.Lerp(roll, target.roll, rotationLerpPct);
                
                x = Mathf.Lerp(x, target.x, positionLerpPct);
                y = Mathf.Lerp(y, target.y, positionLerpPct);
                z = Mathf.Lerp(z, target.z, positionLerpPct);
            }

            public void UpdateTransform(Transform t)
            {
                t.eulerAngles = new Vector3(pitch, yaw, roll);
                t.position = new Vector3(x, y, z);
            }
        }
        
        CameraState m_TargetCameraState = new CameraState();
        CameraState m_InterpolatingCameraState = new CameraState();
        CinemachineConfiner confiner;
        Collider bounds;

        [Header("Movement Settings")]
        [Tooltip("Exponential boost factor on translation, controllable by mouse wheel.")]
        public bool rightClickToLook = false;

        [Tooltip("Exponential boost factor on translation, controllable by mouse wheel.")]
        public float boost = 3.5f;

        [Tooltip("Time it takes to interpolate camera position 99% of the way to the target."), Range(0.001f, 1f)]
        public float positionLerpTime = 0.2f;

        [Header("Rotation Settings")]
        [Tooltip("X = Change in mouse position.\nY = Multiplicative factor for camera rotation.")]
        public AnimationCurve mouseSensitivityCurve = new AnimationCurve(new Keyframe(0f, 0.5f, 0f, 5f), new Keyframe(1f, 2.5f, 0f, 0f));

        [Tooltip("Time it takes to interpolate camera rotation 99% of the way to the target."), Range(0.001f, 1f)]
        public float rotationLerpTime = 0.01f;

        [Tooltip("Whether or not to invert our Y axis for mouse input to rotation.")]
        public bool invertY = false;
        [Header("Mando")]
        [Tooltip("Velocidad de giro con el stick derecho (grados por segundo).")]
        public float mandoVelocidadGiro = 110f;



        void Start()
        {
            confiner = GetComponent<CinemachineConfiner>();
            if(confiner != null)
                bounds = confiner.m_BoundingVolume;
        }

        void OnEnable()
        {
            m_TargetCameraState.SetFromTransform(transform);
            m_InterpolatingCameraState.SetFromTransform(transform);
        }

        Vector3 GetInputTranslationDirection()
        {
            Vector3 direction = new Vector3();
            if (Input.GetKey(KeyCode.W))
            {
                direction += Vector3.forward;
            }
            if (Input.GetKey(KeyCode.S))
            {
                direction += Vector3.back;
            }
            if (Input.GetKey(KeyCode.A))
            {
                direction += Vector3.left;
            }
            if (Input.GetKey(KeyCode.D))
            {
                direction += Vector3.right;
            }
            if (Input.GetKey(KeyCode.Q))
            {
                direction += Vector3.down;
            }
            if (Input.GetKey(KeyCode.E))
            {
                direction += Vector3.up;
            }
            // Mando: stick izquierdo = moverse, gatillo derecho = subir, gatillo izquierdo = bajar
            var mover = Mando.StickIzq; // [IA]
            direction += new Vector3(mover.x, 0f, mover.y);
            direction += Vector3.up * (Mando.ValorGatilloDer - Mando.ValorGatilloIzq); // [IA]
            return direction;
        }
        
void Update()
        {
            Vector3 translation = Vector3.zero;

            // Esc ya no cierra la aplicacion: abre el menu de inicio (MenuInicio). Salir se hace desde el boton SALIR.

            if (Input.GetMouseButton(1) || !rightClickToLook || (Input.GetKey(KeyCode.LeftAlt) && Input.GetMouseButton(0)))
            {
                var mouseMovement = new Vector2(Input.GetAxis("Mouse X"), Input.GetAxis("Mouse Y") * (invertY ? 1 : -1));
                
                var mouseSensitivityFactor = mouseSensitivityCurve.Evaluate(mouseMovement.magnitude);

                m_TargetCameraState.yaw += mouseMovement.x * mouseSensitivityFactor;
                m_TargetCameraState.pitch += mouseMovement.y * mouseSensitivityFactor;
            }
            // Mando: el stick derecho gira la camara
            var giroMando = Mando.StickDer; // [IA]
            if (giroMando.sqrMagnitude > 0f) // [IA]
            {
                m_TargetCameraState.yaw += giroMando.x * mandoVelocidadGiro * Time.unscaledDeltaTime; // [IA]
                m_TargetCameraState.pitch += giroMando.y * (invertY ? 1 : -1) * mandoVelocidadGiro * Time.unscaledDeltaTime; // [IA]
            }

            
            // Translation
            translation = GetInputTranslationDirection() * Time.unscaledDeltaTime;

            // Modify movement by a boost factor (defined in Inspector)
            translation *= Mathf.Pow(2.0f, boost);

            m_TargetCameraState.Translate(translation, bounds);

            // Framerate-independent interpolation
            // Calculate the lerp amount, such that we get 99% of the way to our target in the specified time
            var positionLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / positionLerpTime) * Time.unscaledDeltaTime);
            var rotationLerpPct = 1f - Mathf.Exp((Mathf.Log(1f - 0.99f) / rotationLerpTime) * Time.unscaledDeltaTime);
            m_InterpolatingCameraState.LerpTowards(m_TargetCameraState, positionLerpPct, rotationLerpPct);

            m_InterpolatingCameraState.UpdateTransform(transform);
        }
    }

}