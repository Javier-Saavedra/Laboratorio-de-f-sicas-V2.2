// USO DE IA: archivo modificado con asistencia de Claude (Anthropic). Crea objetos como Particle, bloquea clics sobre la interfaz y soporta la mira y los botones del mando.
// Las lineas marcadas con [IA] fueron agregadas con IA. Detalle completo en USO_DE_IA.md (raiz del proyecto).

using System.Collections.Generic;
using UnityEngine;
using UnityEngine.EventSystems;
using Cinemachine;
using DG.Tweening;

[RequireComponent(typeof(SpawnedObjectManager))]
public class Spawner : MonoBehaviour
{
    [Tooltip("Main camera of the scene.")]
    public Camera cam;
    [Tooltip("Min distance from camera of the placeholder object.")]
    public float minDistance = 1;
    [Tooltip("Max distance from camera of the placeholder object.")]
    public float maxDistance = 10;
    [Tooltip("Initial distance from camera of the placeholder object.")]
    public float initialDistance = 2;
    [Tooltip("Altura del suelo: los cuerpos no pueden aparecer por debajo.")]
    public float alturaSuelo = 0f;
    [Tooltip("The keyboard button to select the previous element.")]
    public KeyCode previusElementKey = KeyCode.V;
    [Tooltip("The keyboard button to select the next element.")]
    public KeyCode nextElementKey = KeyCode.B;
    [Space]

    [Tooltip("List of spawnables")]
    public List<GameObject> objects;
    [Space]

    [Tooltip("List of objects already spawned in scene")]
    public List<GameObject> objectsAlreadyInScene;
    [Space]

    [Tooltip("Material assigned to the placeholder objects")]
    public Material outlineMaterial;
    [Tooltip("Particle instantiated on spawn. If not assigned it doesn't spawn a particle")]
    public GameObject spawnParticle;
    [Tooltip("Material assigned to the placeholder objects")]
    public GameObject despawnParticle;
    [Space]

    [Tooltip("Enable the marker lineRenderer below the gameobject")]
    public bool wantMarker = true;
    [Tooltip("LineRenderer's material")]
    public Material lineRendererMaterial;

    SpawnedObjectManager spawnedObjectManager;
    List<GameObject> outlinedObjects;
    int cycleIndex = 0;
    float scrollSpeed = 10;
    GameObject parent;
    float distance;
    Vector3 currentPos;
    Quaternion currentRotation;
    bool pulsoSobreUI;

    void Start()
    {
        distance = initialDistance;
        outlinedObjects = new List<GameObject>();
        spawnedObjectManager = GetComponent<SpawnedObjectManager>();
        SpawnInitialObjects();
        AddAlreadySpawnedObjects();

        RecalculateCurrentPosAndRot();

        CinemachineCore.CameraUpdatedEvent.AddListener(UpdateObjectPosition);
    }

    /// <summary>
    /// Recalculate position and rotation used to spawn objects
    /// </summary>
    void RecalculateCurrentPosAndRot()
    {
        Vector3 puntero = Mando.PunteroPantalla; // [IA]
        currentPos = cam.ScreenToWorldPoint(new Vector3(puntero.x, puntero.y, distance));
        
        Vector3 lookPos = cam.transform.position;
        lookPos.y = 0;
        currentRotation = Quaternion.LookRotation(lookPos);
    }

    void Update()
    {
        //New feature to be evalutated - use the mouse scroll wheel to increase or decrease the distance from the camera
        var dist = Input.GetAxis("Mouse ScrollWheel");
        if(dist != 0)
            distance += Time.deltaTime * (dist > 0 ? scrollSpeed : -scrollSpeed);

        // Mando: cruceta arriba / abajo acerca o aleja el punto de creacion
        float pasoMando = (Mando.PulsadoEn(Mando.Boton.CrucetaArriba, Mando.Capa.Base) ? 1f : 0f) - (Mando.PulsadoEn(Mando.Boton.CrucetaAbajo, Mando.Capa.Base) ? 1f : 0f); // [IA]
        if (pasoMando != 0f) distance += Time.deltaTime * scrollSpeed * pasoMando;

        distance = Mathf.Clamp(distance, minDistance, maxDistance);

        // Un clic que empieza o termina sobre la interfaz no debe crear ni borrar objetos
        if (Input.GetMouseButtonDown(0)) pulsoSobreUI = PunteroSobreUI();
        // Con el mando la mira esta fija en el centro: la interfaz no bloquea
        bool bloqueadoPorUI = !Mando.Activo && (pulsoSobreUI || PunteroSobreUI()); // [IA]

        outlinedObjects[cycleIndex].SetActive(true);

        //Mouse left click - Instantiate the selected object
        if (!bloqueadoPorUI && ((Input.GetMouseButtonUp(0) && !Input.GetKey(KeyCode.LeftShift) && !Input.GetKey(KeyCode.LeftAlt)) || Mando.SoltadoEn(Mando.Boton.A, Mando.Capa.Base))) // [IA]
        {
            var radioSpawn = objects[cycleIndex].transform.localScale.y * 0.5f;
            var posSpawn = currentPos;
            posSpawn.y = Mathf.Max(posSpawn.y, alturaSuelo + radioSpawn);
            var spawned = Instantiate(objects[cycleIndex], posSpawn, currentRotation);
            // Calcula masa y radio ya, sin esperar al Start (evita dividir entre masa 0 en el primer paso)
            foreach (var particula in spawned.GetComponentsInChildren<Particle>()) particula.ResetParticle();      
            AddObject(spawned);      

            if (spawnParticle != null)
            {
                var particle = Instantiate(spawnParticle, currentPos, spawnParticle.transform.rotation);
                Destroy(particle, 3);
            }

            //animation
            // La animacion se hace sobre el modelo: la escala del contenedor define el radio y la masa de la Particle
            var visual = spawned.transform.childCount > 0 ? spawned.transform.GetChild(0) : spawned.transform;
            visual.DOScale(0, .25f).SetEase(Ease.OutBounce).From();

            //Play random forward audio clip
            if(spawnedObjectManager.audioController != null)
                spawnedObjectManager.audioController.PlayRandomClip(spawnedObjectManager.audioController.forwardNoteClips);
        }
        //LeftShift + Mouse left click - Raycast and if you hit a spawned object, destroy it!
        else if (!bloqueadoPorUI && ((Input.GetKey(KeyCode.LeftShift) && Input.GetMouseButtonUp(0)) || Mando.SoltadoEn(Mando.Boton.B, Mando.Capa.Base))) // [IA]
        {
            RaycastHit hit;
            Ray ray = cam.ScreenPointToRay(Mando.PunteroPantalla); // [IA]
            if (Physics.Raycast(ray, out hit, 100))
            {
                if (spawnedObjectManager.CheckAndDestroyObject(hit.transform.gameObject) && despawnParticle != null)
                {
                    var particle = Instantiate(despawnParticle, currentPos, despawnParticle.transform.rotation);
                    Destroy(particle, 3);

                    //Play random forward audio clip
                    if(spawnedObjectManager.audioController != null)
                        spawnedObjectManager.audioController.PlayRandomClip(spawnedObjectManager.audioController.reverseNoteClips);
                }
            }
        }

        //Cycle through the list of outlined objects
        if (Input.GetKeyDown(previusElementKey) || Mando.PresionadoEn(Mando.Boton.CrucetaIzq, Mando.Capa.Base)) // [IA]
            CycleList(false);
        else if (Input.GetKeyDown(nextElementKey) || Mando.PresionadoEn(Mando.Boton.CrucetaDer, Mando.Capa.Base)) // [IA]
            CycleList(true);
    }

    /// <summary>
    /// Given an object, adds all children with a rigidbody to the spawned objects.
    /// </summary>
    void AddObject(GameObject spawnedObject)
    {
        var bodies = spawnedObject.GetComponentsInChildren<Particle>();
        foreach(var b in bodies)
        {
            spawnedObjectManager.AddObject(b.gameObject);
        }
    }

    /// <summary>
    /// Add the object in the "objectsAlreadyInScene" list to the spawned objects.
    /// </summary>
    void AddAlreadySpawnedObjects()
    {
        foreach(var o in objectsAlreadyInScene)
        {
            AddObject(o);
        }
    }

    /// <summary>
    /// Update the position of the current object.
    /// </summary>
    void UpdateObjectPosition(CinemachineBrain brain)
    {
        RecalculateCurrentPosAndRot();
        parent.transform.position = currentPos;
        parent.transform.rotation = currentRotation;
    }

    /// <summary>
    /// Spawn the placeholder gameobjects. This is the list of gameobject to cycle across.
    /// Placeholders don't need colliders, rigidbodies and have a different material.
    /// </summary>
    void SpawnInitialObjects()
    {
        parent = new GameObject();
        parent.name = "OutlinedPlaceholders";

        for(int i = 0; i < objects.Count; i++)
        {
            GameObject tempObj = Instantiate(objects[i], parent.transform);
            tempObj.SetActive(false);

            var colliders = tempObj.GetComponentsInChildren<Collider>();
            foreach (var collider in colliders)
                Destroy(collider);

            foreach (var particula in tempObj.GetComponentsInChildren<Particle>())
                Destroy(particula);

            var rigidbodies = tempObj.GetComponentsInChildren<Rigidbody>();
            foreach (var rigidbody in rigidbodies)
                Destroy(rigidbody);

            var meshRenderers = tempObj.GetComponentsInChildren<Renderer>();
            foreach (var mR in meshRenderers)
            {
                mR.material = outlineMaterial;
                mR.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            }

            if (wantMarker)
            {
                var marker = tempObj.AddComponent<Marker>();
                if (lineRendererMaterial != null)
                    marker.lineMaterial = lineRendererMaterial;
            }

            outlinedObjects.Add(tempObj);
        }
    }

    /// <summary>
    /// Cycle through the outlined objects list
    /// </summary>
    void CycleList(bool wantIncrement)
    {
        outlinedObjects[cycleIndex].SetActive(false);
        if (wantIncrement)
        {
            cycleIndex++;
            if (cycleIndex == outlinedObjects.Count)
                cycleIndex = 0;
        }
        else
        {
            cycleIndex--;
            if (cycleIndex < 0)
                cycleIndex = outlinedObjects.Count - 1;
        }
        outlinedObjects[cycleIndex].SetActive(true);
    }

    bool PunteroSobreUI()
    {
        return EventSystem.current != null && EventSystem.current.IsPointerOverGameObject();
    }

    void OnDestroy() {
        CinemachineCore.CameraUpdatedEvent.RemoveListener(UpdateObjectPosition);
    }
}
