using UnityEngine;

// Xeometría xogable do corredor das xeringas (Xeringas): por onde pode ir o xogador, onde está o chan
// (os tres chanzos da dereita ao fondo) e onde está a META (a luz da rúa ao fondo á esquerda).
// O constructor (XeringasConstrutor) enche os valores coas mesmas medidas da galería.
// O "punto do xogador" é a posición do brazo (cóbado); a cámara vai "distanciaCamara" metros por detrás.
public class PasilloXeringas : MonoBehaviour
{
    [System.Serializable]
    public struct Obstaculo
    {
        [Tooltip("Centro en Z")] public float z;
        [Tooltip("Medio fondo en Z")] public float medioZ;
        [Tooltip("Centro en X")] public float x;
        [Tooltip("Medio ancho en X")] public float medioX;
    }

    [Header("Límites")]
    [Tooltip("Z do brazo ao empezar (fóra, diante da fachada); non se pode retroceder máis")]
    public float zInicio = -2.6f;
    [Tooltip("Z máxima do brazo no lado dereito (o habitáculo é un fondo de saco)")]
    public float zMaxDereita = 33.4f;
    [Tooltip("Columnas, murete e piar da fachada (o xogador e a cámara non os atravesan)")]
    public Obstaculo[] obstaculos = new Obstaculo[0];
    [Tooltip("Marxe do brazo respecto dos obstáculos (m)")]
    public float marxeBrazo = 0.28f;
    [Tooltip("Marxe da cámara respecto dos obstáculos (m)")]
    public float marxeCamara = 0.3f;
    [Tooltip("A cámara vai estes metros por detrás do brazo")]
    public float distanciaCamara = 3.4f;
    public CamaraXeringas camara;

    [Header("Chan (chanzos á dereita do murete)")]
    public float zEscalon = 29f;
    public float baixada = 0.57f;
    public int nChanzos = 3;
    public float tramoChanzo = 0.4f;

    [Header("Meta: a luz da rúa ao fondo á esquerda")]
    [Tooltip("Chégase á meta cando o brazo pasa desta Z...")]
    public float metaZ = 29.6f;
    [Tooltip("...e está á esquerda desta X")]
    public float metaXMax = 0f;
    public Transform marcaMeta;

    // Corredor con 5 columnas visibles cada 8 m de principio a fin, 1,5 veces máis grosas:
    // 0,45 (fachada), 8 (a redonda), 16, 24 e 32 (sobre o murete). As de recheo ocúltanse.
    private const float EscalaGrosor = 1.5f;
    private static readonly string[] ColumnasOcultas = {
        "Columnas_Centrais_Columna_Cadrada_2", "Columnas_Centrais_Columna_Cadrada_3",
        "Murete_Central_Columna_5", "Murete_Central_Columna_7"
    };
    private static readonly string[] ColumnasVisibles = {
        "Columna_Central_Columna", "Columnas_Centrais_Columna_Redonda",
        "Murete_Central_Columna_4", "Murete_Central_Columna_6", "Murete_Central_Columna_8"
    };
    private const float ZRedonda = 8f;

    private void Awake()
    {
        foreach (string n in ColumnasOcultas)
        {
            GameObject g = GameObject.Find(n);
            if (g != null) g.SetActive(false);
        }
        foreach (string n in ColumnasVisibles)
        {
            GameObject g = GameObject.Find(n);
            if (g == null) continue;
            Transform tr = g.transform;
            if (n == "Columnas_Centrais_Columna_Redonda")
            {
                Vector3 p = tr.position; p.z = ZRedonda; tr.position = p;
            }
            Vector3 s = tr.localScale;
            tr.localScale = new Vector3(s.x * EscalaGrosor, s.y, s.z * EscalaGrosor);
        }

        // colisións: murete do fondo + as 4 columnas exentas (a redonda en z = 8), 1,5 veces máis grosas
        var lista = new System.Collections.Generic.List<Obstaculo>();
        Obstaculo? redonda = null;
        foreach (Obstaculo o in obstaculos)
        {
            if (o.medioZ > 1.5f) { lista.Add(o); continue; }
            if (Mathf.Abs(o.z - 4f) < 0.05f) { redonda = o; continue; }
            if (Mathf.Abs(o.z - 0.45f) < 0.05f || Mathf.Abs(o.z - 16f) < 0.05f || Mathf.Abs(o.z - 24f) < 0.05f)
                lista.Add(Engrosar(o));
        }
        if (redonda.HasValue) { Obstaculo r = redonda.Value; r.z = ZRedonda; lista.Add(Engrosar(r)); }
        obstaculos = lista.ToArray();
    }

    private static Obstaculo Engrosar(Obstaculo o)
    {
        o.medioX *= EscalaGrosor;
        o.medioZ *= EscalaGrosor;
        return o;
    }

    // Só o brazo (para o movemento lateral: a cámara non debe impedir cruzar o corredor)
    public bool BloqueaBrazo(float x, float z)
    {
        for (int i = 0; i < obstaculos.Length; i++)
            if (Dentro(obstaculos[i], x, z, marxeBrazo)) return true;
        if (x > metaXMax && z > zMaxDereita) return true;
        return false;
    }

    // ¿O brazo en (x, z) choca con algo (el ou a cámara que vai detrás)?
    public bool Bloquea(float x, float z)
    {
        float cx = camara != null ? camara.ObxectivoX(x) : x;
        float cz = z - distanciaCamara;
        for (int i = 0; i < obstaculos.Length; i++)
        {
            Obstaculo o = obstaculos[i];
            if (Dentro(o, x, z, marxeBrazo)) return true;
            if (Dentro(o, cx, cz, marxeCamara)) return true;
        }
        if (x > metaXMax && z > zMaxDereita) return true;
        return false;
    }

    private static bool Dentro(Obstaculo o, float x, float z, float marxe)
    {
        return Mathf.Abs(x - o.x) < o.medioX + marxe && Mathf.Abs(z - o.z) < o.medioZ + marxe;
    }

    // Altura do chan relativa ao nivel normal (0 ou negativa nos chanzos da dereita)
    public float DesnivelEn(float x, float z)
    {
        if (x <= 0f || z < zEscalon || nChanzos <= 0) return 0f;
        return -baixada * Mathf.Clamp01(Mathf.Ceil((z - zEscalon) / tramoChanzo) / nChanzos);
    }

    public bool EnMeta(float x, float z) => z >= metaZ && x <= metaXMax;

    public float DistanciaMeta(float z) => Mathf.Max(0f, metaZ - z);

    public float Progreso(float z) => Mathf.Clamp01((z - zInicio) / Mathf.Max(0.01f, metaZ - zInicio));

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.yellow;
        foreach (Obstaculo o in obstaculos)
            Gizmos.DrawWireCube(new Vector3(o.x, 1f, o.z), new Vector3(o.medioX * 2f, 2f, o.medioZ * 2f));
        Gizmos.color = Color.green;
        Gizmos.DrawWireCube(new Vector3(metaXMax - 2.5f, 1f, metaZ + 0.5f), new Vector3(5f, 2f, 1f));
    }
}
