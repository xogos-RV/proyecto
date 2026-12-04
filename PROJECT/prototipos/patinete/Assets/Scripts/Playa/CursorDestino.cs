using UnityEngine;
using UnityEngine.SceneManagement;

/// <summary>
/// Indicadores 3D del click-to-move:
/// 1. Puntero - flecha pequeña amarilla que señala el suelo bajo el ratón (sustituye al cursor del sistema).
///    La malla de la flecha se genera por código.
/// 2. Destino - disco (cilindro aplastado) en el destino del clic, alternando Cian↔Magenta (como en a88f339).
/// </summary>
public class CursorDestino : MonoBehaviour
{
    [Header("Flecha")]
    [Tooltip("Altura total de la flecha (metros)")]
    public float arrowHeight = 0.6f;
    [Tooltip("Radio de la punta (metros)")]
    public float headRadius = 0.15f;
    [Tooltip("Radio del astil (metros)")]
    public float shaftRadius = 0.045f;
    [Tooltip("Separación de la punta respecto al suelo")]
    public float groundOffset = 0.08f;

    [Header("Colores")]
    [Tooltip("Color de la flecha que sigue al ratón (amarillo del puntero original)")]
    public Color colorPuntero = new Color(1f, 1f, 0f, 0.5f);
    [Tooltip("Primer color de la alternancia del destino (Cian)")]
    public Color colorDestino1 = new Color(0f, 1f, 1f, 0.5f);
    [Tooltip("Segundo color de la alternancia del destino (Magenta)")]
    public Color colorDestino2 = new Color(1f, 0f, 1f, 0.5f);

    [Header("Animación destino")]
    [Tooltip("Velocidad de alternancia entre colores del destino")]
    public float animSpeed = 2f;

    [Header("Configuración")]
    [Tooltip("Material del puntero. Si no se asigna se carga Resources/Materials/CursorSeguimiento")]
    public Material materialPuntero;
    [Tooltip("Material del destino. Si no se asigna se carga Resources/Materials/CursorHolograma")]
    public Material materialDestino;
    public LayerMask groundLayer = -1;
    public float maxRayDistance = 500f;

    [Header("Visibilidad del puntero")]
    [Tooltip("Segundos sin mover el ratón antes de ocultar la flecha")]
    public float hideAfterIdle = 5f;
    [Tooltip("Umbral en píxeles para considerar que el ratón se ha movido (ignora el jitter)")]
    public float moveThresholdPixels = 2f;

    private ClickToMove clickToMove;
    private GameObject puntero;
    private GameObject destino;
    private Renderer renderPuntero;
    private Renderer renderDestino;
    private MaterialPropertyBlock pbPuntero;
    private MaterialPropertyBlock pbDestino;
    private Mesh arrowMesh;
    private Vector2 lastMousePosition;
    private float lastMouseMoveUnscaled;
    private bool hasMouseSample;
    private bool mouseHasMoved;

    private void Awake()
    {
        clickToMove = GetComponent<ClickToMove>();
        if (clickToMove == null)
        {
            clickToMove = gameObject.AddComponent<ClickToMove>();
        }

        if (materialPuntero == null)
            materialPuntero = Resources.Load<Material>("Materials/CursorSeguimiento");
        if (materialDestino == null)
            materialDestino = Resources.Load<Material>("Materials/CursorHolograma");

        arrowMesh = BuildArrowMesh(arrowHeight, headRadius, shaftRadius, 12);
        puntero = CreateArrow("CursorPuntero_Flecha", out renderPuntero, out pbPuntero);
        destino = CreateDisco("CursorDestino_Disco", out renderDestino, out pbDestino);
        puntero.SetActive(false);
        destino.SetActive(false);
    }

    private void Update()
    {
        // Tras chocar/morir (ClickToMove desactivado) no se muestra nada
        bool activo = clickToMove != null && clickToMove.enabled;

        // Cursor del sistema: libre (para que Input.mousePosition funcione) y oculto (la flecha hace de puntero).
        // En pausa se deja como esté (lo gestiona SceneController).
        if (activo && Time.timeScale > 0f && (Cursor.lockState != CursorLockMode.None || Cursor.visible))
        {
            Cursor.lockState = CursorLockMode.None;
            Cursor.visible = false;
        }

        UpdatePuntero(activo);
        UpdateDestino(activo);
    }

    private void UpdatePuntero(bool activo)
    {
        // Solo aparece al mover el ratón; se oculta a los hideAfterIdle s del último movimiento.
        // Tiempo sin escalar: la pausa no congela el temporizador de forma rara.
        Vector2 mouse = Input.mousePosition;
        if (!hasMouseSample)
        {
            lastMousePosition = mouse;
            hasMouseSample = true;
        }
        else if ((mouse - lastMousePosition).sqrMagnitude >= moveThresholdPixels * moveThresholdPixels)
        {
            lastMousePosition = mouse;
            lastMouseMoveUnscaled = Time.unscaledTime;
            mouseHasMoved = true;
        }

        bool show = activo && mouseHasMoved
                    && (Time.unscaledTime - lastMouseMoveUnscaled) < hideAfterIdle;

        Camera cam = Camera.main;
        if (show && cam != null)
        {
            Ray ray = cam.ScreenPointToRay(mouse);
            if (Physics.Raycast(ray, out RaycastHit hit, maxRayDistance, groundLayer, QueryTriggerInteraction.Ignore)
                && hit.collider.transform != transform)
            {
                puntero.transform.SetPositionAndRotation(hit.point + Vector3.up * groundOffset, Quaternion.identity);
                SetColor(renderPuntero, pbPuntero, colorPuntero);
                if (!puntero.activeSelf) puntero.SetActive(true);
                return;
            }
        }
        if (puntero.activeSelf) puntero.SetActive(false);
    }

    private void UpdateDestino(bool activo)
    {
        if (activo && clickToMove.isMovingToTarget)
        {
            // Igual que en a88f339: 5 cm sobre el destino, girado 90° en X
            destino.transform.SetPositionAndRotation(
                clickToMove.moveTarget.Value + Vector3.up * 0.05f,
                Quaternion.Euler(90f, 0f, 0f));
            float t = Mathf.PingPong(Time.time * animSpeed, 1f);
            SetColor(renderDestino, pbDestino, Color.Lerp(colorDestino1, colorDestino2, t));
            if (!destino.activeSelf) destino.SetActive(true);
        }
        else if (destino.activeSelf)
        {
            destino.SetActive(false);
        }
    }

    private static void SetColor(Renderer r, MaterialPropertyBlock pb, Color c)
    {
        pb.SetColor("_BaseColor", c);
        pb.SetColor("_EmissionColor", c * 0.8f);
        r.SetPropertyBlock(pb);
    }

    /// <summary>
    /// Crea un objeto con la malla de flecha, sin collider (para no interferir con rayos ni con el jugador).
    /// Vive en la escena del jugador, sin padre, para no heredar su rotación.
    /// </summary>
    private GameObject CreateArrow(string name, out Renderer rend, out MaterialPropertyBlock pb)
    {
        GameObject go = new GameObject(name);
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.AddComponent<MeshFilter>().sharedMesh = arrowMesh;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = materialPuntero;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        mr.receiveShadows = false;
        rend = mr;
        pb = new MaterialPropertyBlock();
        return go;
    }

    /// <summary>
    /// Disco de destino como en a88f339 (cilindro 0.8 x 0.04 x 0.8), pero sin collider
    /// para que no bloquee al jugador ni intercepte los clics.
    /// </summary>
    private GameObject CreateDisco(string name, out Renderer rend, out MaterialPropertyBlock pb)
    {
        GameObject go = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        go.name = name;
        Destroy(go.GetComponent<Collider>());
        SceneManager.MoveGameObjectToScene(go, gameObject.scene);
        go.transform.localScale = new Vector3(0.8f, 0.04f, 0.8f);
        rend = go.GetComponent<Renderer>();
        if (materialDestino != null) rend.sharedMaterial = materialDestino;
        rend.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        rend.receiveShadows = false;
        pb = new MaterialPropertyBlock();
        return go;
    }

    /// <summary>
    /// Malla de flecha apuntando hacia abajo: punta (cono) en y=0 y astil (cilindro) encima.
    /// </summary>
    private static Mesh BuildArrowMesh(float height, float headR, float shaftR, int seg)
    {
        float headH = height * 0.45f;
        var v = new System.Collections.Generic.List<Vector3>();
        var tri = new System.Collections.Generic.List<int>();

        // Cono: punta abajo, base arriba en y=headH
        int tip = v.Count; v.Add(Vector3.zero);
        int baseCenter = v.Count; v.Add(new Vector3(0, headH, 0));
        int ring = v.Count;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            v.Add(new Vector3(Mathf.Cos(a) * headR, headH, Mathf.Sin(a) * headR));
        }
        for (int i = 0; i < seg; i++)
        {
            int a = ring + i, b = ring + (i + 1) % seg;
            tri.Add(tip); tri.Add(a); tri.Add(b);          // lateral
            tri.Add(baseCenter); tri.Add(b); tri.Add(a);   // tapa
        }

        // Astil: de headH a height
        int lo = v.Count;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            v.Add(new Vector3(Mathf.Cos(a) * shaftR, headH, Mathf.Sin(a) * shaftR));
        }
        int hi = v.Count;
        for (int i = 0; i < seg; i++)
        {
            float a = i * Mathf.PI * 2f / seg;
            v.Add(new Vector3(Mathf.Cos(a) * shaftR, height, Mathf.Sin(a) * shaftR));
        }
        int top = v.Count; v.Add(new Vector3(0, height, 0));
        for (int i = 0; i < seg; i++)
        {
            int a0 = lo + i, a1 = lo + (i + 1) % seg, b0 = hi + i, b1 = hi + (i + 1) % seg;
            tri.Add(a0); tri.Add(b1); tri.Add(a1);
            tri.Add(a0); tri.Add(b0); tri.Add(b1);
            tri.Add(top); tri.Add(b1); tri.Add(b0);
        }

        Mesh m = new Mesh { name = "FlechaCursor" };
        m.SetVertices(v);
        m.SetTriangles(tri, 0);
        m.RecalculateNormals();
        m.RecalculateBounds();
        return m;
    }

    private void OnDestroy()
    {
        if (puntero != null) Destroy(puntero);
        if (destino != null) Destroy(destino);
        if (arrowMesh != null) Destroy(arrowMesh);
    }
}
