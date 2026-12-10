using UnityEngine;

// Move o agua (Water) entre a baixamar e a preamar segundo a hora do TimeManager.
// Ademais expón a altura real da superficie do mar (o plano visible WaterBlock_50m),
// que usan o xerador de ameixas (só na orilla) e o afogamento do xogador.
public class TideSimulator : MonoBehaviour
{
    public static TideSimulator Instance { get; private set; }

    [Header("Configuración de Mareas")]
    [Tooltip("Objeto que representa el agua")]
    public Transform waterTransform;

    [Tooltip("Altura mínima de la marea")]
    [Range(-6f, -2f)]
    public float minTideHeight = -5f;

    [Tooltip("Altura máxima de la marea")]
    [Range(-2f, 2f)]
    public float maxTideHeight = 0f;

    [Tooltip("Duración del ciclo de marea en horas")]
    public float tideCycleDuration = 12.42f; // 12 horas y 25 minutos

    [Header("Superficie do mar")]
    [Tooltip("Plano visible da superficie (fillo de Water). Se está baleiro búscase o primeiro MeshRenderer fillo")]
    public Transform superficie;

    private TimeManager timeManager;

    private void Awake()
    {
        Instance = this;
        timeManager = GetComponent<TimeManager>();

        if (superficie == null && waterTransform != null)
        {
            MeshRenderer plano = waterTransform.GetComponentInChildren<MeshRenderer>();
            if (plano != null)
            {
                superficie = plano.transform;
            }
        }

        if (waterTransform == null)
        {
            Debug.LogError("No se ha asignado el objeto Water en el inspector", this);
        }
    }

    private void Update()
    {
        if (waterTransform == null || timeManager == null) return;
        // Calcular el progreso del ciclo de marea (0 a 1) considerando la hora actual absoluta
        float tideProgress = timeManager.currentTime / tideCycleDuration % 1f;

        // Calcular la posición Y usando una función senoidal (oscila entre 0 y 1)
        float normalizedHeight = (Mathf.Sin(tideProgress * 2f * Mathf.PI - Mathf.PI / 2f) + 1f) / 2f;

        // Mapear a nuestro rango absoluto de alturas
        float currentHeight = Mathf.Lerp(minTideHeight, maxTideHeight, normalizedHeight);

        // Aplicar la nueva posición al agua (manteniendo X y Z originales)
        waterTransform.position = new Vector3(
            waterTransform.position.x,
            currentHeight,
            waterTransform.position.z
        );
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            Instance = null;
        }
    }

    // Altura (Y mundo) da superficie do mar agora mesmo
    public float AlturaSuperficie
    {
        get
        {
            if (superficie != null) return superficie.position.y;
            return waterTransform != null ? waterTransform.position.y : 0f;
        }
    }

    private MeshFilter mallaSuperficie;

    private MeshFilter Malla
    {
        get
        {
            if (mallaSuperficie == null && superficie != null)
            {
                mallaSuperficie = superficie.GetComponent<MeshFilter>();
            }
            return mallaSuperficie;
        }
    }

    // O plano do mar (WaterBlock_50m) está inclinado uns 2 graos sobre o pai Water,
    // e WaterBlock está desprazado (218, 0, 214) do pivote: a altura do seu transform
    // é a do centro do mesh, non a da auga na posición do xogador. Aquí calcúlase
    // a altura do plano na vertical do punto (intersección da recta vertical co plano).
    public float AlturaSuperficieEn(Vector3 punto)
    {
        if (superficie == null) return AlturaSuperficie;
        Vector3 n = superficie.up;
        if (Mathf.Abs(n.y) < 0.01f) return superficie.position.y;
        Vector3 p0 = superficie.position;
        return p0.y - (n.x * (punto.x - p0.x) + n.z * (punto.z - p0.z)) / n.y;
    }

    // O punto (X/Z) cae dentro do mesh do plano do mar
    public bool DentroDaAuga(Vector3 punto)
    {
        MeshFilter mf = Malla;
        if (mf == null || mf.sharedMesh == null) return true;
        Bounds b = mf.sharedMesh.bounds;
        Vector3 l = superficie.InverseTransformPoint(punto);
        const float marxe = 0.01f;
        return l.x >= b.min.x - marxe && l.x <= b.max.x + marxe
            && l.z >= b.min.z - marxe && l.z <= b.max.z + marxe;
    }

    // Altura da superficie do mar na vertical do punto, ou false se non hai mar ou
    // o punto queda fóra do mesh da auga
    public static bool TryGetAlturaAguaEn(Vector3 punto, out float altura)
    {
        altura = 0f;
        if (Instance == null || !Instance.DentroDaAuga(punto)) return false;
        altura = Instance.AlturaSuperficieEn(punto);
        return true;
    }

    // Diferenza entre o plano visible e o obxecto Water que move a marea
    private float DesprazamentoSuperficie =>
        superficie != null && waterTransform != null ? superficie.position.y - waterTransform.position.y : 0f;

    // Superficie en baixamar e en preamar
    public float AlturaSuperficieMinima => minTideHeight + DesprazamentoSuperficie;
    public float AlturaSuperficieMaxima => maxTideHeight + DesprazamentoSuperficie;

    // Altura da superficie do mar, ou null se non hai mar na escena
    public static bool TryGetAlturaAgua(out float altura)
    {
        if (Instance != null)
        {
            altura = Instance.AlturaSuperficie;
            return true;
        }
        altura = 0f;
        return false;
    }

    // Método para validar que maxTideHeight siempre sea mayor que minTideHeight
    private void OnValidate()
    {
        if (maxTideHeight < minTideHeight)
        {
            maxTideHeight = minTideHeight;
        }
    }
}