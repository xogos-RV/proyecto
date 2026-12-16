using System.Collections.Generic;
using UnityEngine;

// Billetes que saen disparados do camello ao durmilo (estilo recreativa). Caen ao chan e cóllense
// pasando por riba (distancia XZ ao xogador). Cada billete suma "valorBilleteCents" ao diñeiro:
// desconta da débeda ou suma se xa estás en positivo. Son: Resources/Audio/FX/Coins (o das ameixas).
// Funciona igual en historia e en arcade. Engádeo XogoXeringas en execución se a escena non o trae,
// así que os valores por defecto están aquí (ou ponse o compoñente na escena para axustalos).
// Aleatoriedade propia (System.Random con semente por camello): non toca RNGXeringas das repeticións.
public class BilletesXeringas : MonoBehaviour
{
    public static BilletesXeringas Instance { get; private set; }

    [Header("Cantidade e valor")]
    [Tooltip("Billetes que solta cada camello ao durmir")]
    [Min(0)] public int billetesPorCamello = 6;
    [Tooltip("Céntimos que vale cada billete (500 = 5 €)")]
    [Min(1)] public int valorBilleteCents = 500;

    [Header("Disparo")]
    [Tooltip("Altura sobre os pés do camello desde onde saen")]
    public float alturaSaida = 1.3f;
    public Vector2 velocidadeSubida = new Vector2(3.2f, 5.2f);
    [Tooltip("Velocidade cara ao xogador (-Z), mín / máx")]
    public Vector2 velocidadeCaraXogador = new Vector2(0.8f, 3.4f);
    [Tooltip("Velocidade lateral máxima (X)")]
    public float velocidadeLateral = 1.8f;
    public float gravidade = 9.8f;
    [Tooltip("Velocidade máxima de caída (o papel planea)")]
    public float caidaMaxima = 2.2f;
    [Tooltip("Freado horizontal no aire (1/s)")]
    public float freadoAire = 1.2f;
    [Tooltip("v20: os billetes repártense por todo o ancho da zona jugable (entre -limiteX e +limiteX do brazo)")]
    public bool esparexerTodoOAncho = true;
    [Tooltip("Tempo de voo aproximado (s) para calcular a velocidade lateral cara ao punto de caída")]
    public float tempoVooEstimado = 2.6f;

    [Header("Recoller")]
    [Tooltip("Distancia XZ á man (brazo) para collelo")]
    public float radioRecoller = 1.2f;
    [Tooltip("Volume do son de moedas")]
    [Range(0f, 1f)] public float volumeSon = 0.8f;

    [Header("Aspecto")]
    public Vector3 tamano = new Vector3(0.28f, 0.012f, 0.14f);
    public Color corBillete = new Color(0.45f, 0.72f, 0.38f);

    private class Billete { public Transform t; public Vector3 v; public Vector3 xiro; public bool noChan; public bool tenDestino; public float destino; public float tChan; }
    private readonly List<Billete> activos = new List<Billete>();
    private readonly Stack<Transform> libres = new Stack<Transform>();
    private Mesh malla;
    private Material material;
    private AudioSource son;
    private AudioClip clipMoedas;
    private readonly RaycastHit[] hits = new RaycastHit[8];

    public int Recollidos { get; private set; }
    public int Soltados { get; private set; }
    public int Activos => activos.Count;

    private void Awake()
    {
        Instance = this;
        clipMoedas = Resources.Load<AudioClip>("Audio/FX/Coins");
        son = gameObject.AddComponent<AudioSource>();
        son.playOnAwake = false; son.spatialBlend = 0f; son.volume = volumeSon;
    }

    private void OnDestroy() { if (Instance == this) Instance = null; }

    // Chamado por XogoXeringas cando se durme un camello
    public void Soltar(CamelloXeringas c, int indice)
    {
        if (c == null || billetesPorCamello <= 0) return;
        Preparar();
        float b0y;
        System.Random rnd = new System.Random(7919 * (indice + 1) + 104729);
        Vector3 orixe = c.transform.position + Vector3.up * alturaSaida;
        float chanSaida = c.transform.position.y;
        // v20: unha franxa do ancho por billete, en orde barallada (sen repetir franxas)
        int[] orde = new int[Mathf.Max(1, billetesPorCamello)];
        for (int k = 0; k < orde.Length; k++) orde[k] = k;
        for (int k = orde.Length - 1; k > 0; k--) { int j = rnd.Next(k + 1); int tmp = orde[k]; orde[k] = orde[j]; orde[j] = tmp; }
        for (int i = 0; i < billetesPorCamello; i++)
        {
            Transform t = libres.Count > 0 ? libres.Pop() : NovoBillete();
            t.gameObject.SetActive(true);
            t.position = orixe + new Vector3(R(rnd, -0.15f, 0.15f), R(rnd, -0.1f, 0.1f), R(rnd, -0.15f, 0.15f));
            t.rotation = Quaternion.Euler(R(rnd, 0f, 360f), R(rnd, 0f, 360f), R(rnd, 0f, 360f));
            float vx = R(rnd, -velocidadeLateral, velocidadeLateral);
            bool tenDestino = false;
            float destino = 0f;
            b0y = R(rnd, velocidadeSubida.x, velocidadeSubida.y);
            if (esparexerTodoOAncho)
            {
                // cada billete vai a unha franxa distinta do ancho: mestúranse as franxas e engádese algo de azar
                float lim = LimiteX() - 0.2f;
                int n = billetesPorCamello;
                int franxa = orde[i];
                float ancho = 2f * lim / Mathf.Max(1, n - 1); // v20: as franxas extremas chegan aos bordos
                destino = Mathf.Clamp(-lim + franxa * ancho + (R(rnd, 0.15f, 0.85f) - 0.5f) * ancho * 0.6f, -lim, lim);
                // co freado no aire, a distancia percorrida é vx * (1 - e^(-k T)) / k
                float k = Mathf.Max(0.01f, freadoAire);
                // v20: tempo de voo real (subida + caída planeando ata o chan), non estimado
                float vy0 = b0y;
                float T = TempoVoo(vy0, t.position.y - chanSaida);
                if (T <= 0f) T = tempoVooEstimado;
                float factor = (1f - Mathf.Exp(-k * T)) / k;
                vx = (destino - t.position.x) / Mathf.Max(0.1f, factor);
                tenDestino = true;
            }
            Billete b = new Billete
            {
                t = t,
                v = new Vector3(vx, b0y, -R(rnd, velocidadeCaraXogador.x, velocidadeCaraXogador.y)),
                xiro = new Vector3(R(rnd, -540f, 540f), R(rnd, -360f, 360f), R(rnd, -540f, 540f)),
                tenDestino = tenDestino, destino = destino
            };
            activos.Add(b);
            Soltados++;
        }
    }

    private float LimiteX()
    {
        XogoXeringas x = XogoXeringas.Instance;
        return x != null && x.brazo != null ? x.brazo.limiteX + 0.4f : 5f;
    }

    // Tempo ata tocar o chan coa mesma integración vertical que Update (paso fixo 1/120 s)
    private float TempoVoo(float vy, float altura)
    {
        const float h = 1f / 120f;
        float y = altura, t = 0f;
        for (int i = 0; i < 2400; i++)
        {
            vy = Mathf.Max(vy - gravidade * h, -caidaMaxima);
            y += vy * h;
            t += h;
            if (vy < 0f && y <= 0.006f) return t;
        }
        return t;
    }

    private static float R(System.Random r, float a, float b) => a + (b - a) * (float)r.NextDouble();

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (xogo == null || activos.Count == 0) return;
        if (!xogo.Xogando && !xogo.Rematado) return; // cámara libre (a pausa xa pon timeScale = 0)
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        BrazoXeringas br = xogo.brazo; // recóllense coa man: posición XZ do brazo (o que move o xogador en X)
        float limX = xogo.brazo != null ? xogo.brazo.limiteX + 0.4f : 5f;
        for (int i = activos.Count - 1; i >= 0; i--)
        {
            Billete b = activos[i];
            if (b.t == null) { activos.RemoveAt(i); continue; }
            Vector3 p = b.t.position;
            if (!b.noChan)
            {
                b.v.y = Mathf.Max(b.v.y - gravidade * dt, -caidaMaxima);
                float fr = Mathf.Exp(-freadoAire * dt);
                b.v.x *= fr; b.v.z *= fr;
                Vector3 np = p + b.v * dt;
                np.x = Mathf.Clamp(np.x, -limX, limX);
                if (b.v.y < 0f && Chan(np, out float yc) && np.y <= yc + 0.006f)
                {
                    np.y = yc + 0.006f;
                    b.noChan = true;
                    b.tChan = 0f;
                    b.t.rotation = Quaternion.Euler(0f, b.t.eulerAngles.y, 0f);
                }
                else b.t.Rotate(b.xiro * dt, Space.Self);
                b.t.position = p = np;
            }
            else if (b.tenDestino)
            {
                // v20: no chan segue esvarando cara ao seu punto ata 0,9 s, para chegar á franxa aínda que caia antes do previsto
                b.tChan += dt;
                float d = b.destino - p.x;
                if (b.tChan < 0.9f && Mathf.Abs(d) > 0.02f)
                {
                    float paso = Mathf.Clamp(d, -3.5f * dt, 3.5f * dt);
                    p.x = Mathf.Clamp(p.x + paso, -limX, limX);
                    b.t.position = p;
                }
            }
            if (br != null && xogo.Xogando)
            {
                float dx = p.x - br.X, dz = p.z - br.Z;
                if (dx * dx + dz * dz <= radioRecoller * radioRecoller) Recoller(i, xogo);
            }
        }
    }

    // Altura do chan baixo (x, z): raio cara abaixo ignorando camellos e triggers
    private bool Chan(Vector3 p, out float y)
    {
        y = 0f;
        int n = Physics.RaycastNonAlloc(new Vector3(p.x, p.y + 0.6f, p.z), Vector3.down, hits, 4f, ~0, QueryTriggerInteraction.Ignore);
        float mellor = float.NegativeInfinity;
        for (int i = 0; i < n; i++)
        {
            Collider c = hits[i].collider;
            if (c == null || c.GetComponentInParent<CamelloXeringas>() != null) continue;
            if (hits[i].point.y > mellor) mellor = hits[i].point.y;
        }
        if (float.IsNegativeInfinity(mellor)) { if (p.y < -1.5f) { y = -1.5f; return true; } return false; }
        y = mellor;
        return true;
    }

    private void Recoller(int i, XogoXeringas xogo)
    {
        Billete b = activos[i];
        activos.RemoveAt(i);
        Vector3 p = b.t.position;
        b.t.gameObject.SetActive(false);
        libres.Push(b.t);
        Recollidos++;
        ProgressService.AddMoneyCents(valorBilleteCents);
        if (xogo.hud != null) xogo.hud.PopupCartos(p + Vector3.up * 0.5f, valorBilleteCents);
        if (clipMoedas != null && son != null && !RepeticionXeringas.EnRepeticion) son.PlayOneShot(clipMoedas, volumeSon);
    }

    // Probas (Pipeline): colle todos os billetes activos
    public int ProbaRecollerTodos()
    {
        int n = 0;
        XogoXeringas xogo = XogoXeringas.Instance;
        if (xogo == null) return 0;
        for (int i = activos.Count - 1; i >= 0; i--) { Recoller(i, xogo); n++; }
        return n;
    }

    // ---------------- malla e material (low-poly, sen assets)
    private void Preparar()
    {
        if (malla == null) malla = CrearMalla();
        if (material == null) material = CrearMaterial();
    }

    private Transform NovoBillete()
    {
        GameObject go = new GameObject("Billete");
        go.transform.SetParent(transform, false);
        go.transform.localScale = tamano;
        go.AddComponent<MeshFilter>().sharedMesh = malla;
        MeshRenderer mr = go.AddComponent<MeshRenderer>();
        mr.sharedMaterial = material;
        mr.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        return go.transform;
    }

    // Caixa unidade (24 vértices) con UV 0-1 nas caras grandes
    private static Mesh CrearMalla()
    {
        Mesh m = new Mesh { name = "Billete" };
        Vector3[] n = { Vector3.up, Vector3.down, Vector3.right, Vector3.left, Vector3.forward, Vector3.back };
        var v = new List<Vector3>(); var uv = new List<Vector2>(); var nn = new List<Vector3>(); var tr = new List<int>();
        foreach (Vector3 f in n)
        {
            Vector3 a = f.y != 0f ? Vector3.right : Vector3.up;
            Vector3 b = Vector3.Cross(f, a);
            int o = v.Count;
            v.Add((f - a - b) * 0.5f); v.Add((f + a - b) * 0.5f); v.Add((f + a + b) * 0.5f); v.Add((f - a + b) * 0.5f);
            bool grande = f.y != 0f;
            uv.Add(grande ? new Vector2(0, 0) : new Vector2(0.02f, 0.5f)); uv.Add(grande ? new Vector2(1, 0) : new Vector2(0.02f, 0.5f));
            uv.Add(grande ? new Vector2(1, 1) : new Vector2(0.02f, 0.5f)); uv.Add(grande ? new Vector2(0, 1) : new Vector2(0.02f, 0.5f));
            for (int k = 0; k < 4; k++) nn.Add(f);
            tr.Add(o); tr.Add(o + 2); tr.Add(o + 1); tr.Add(o); tr.Add(o + 3); tr.Add(o + 2);
        }
        m.SetVertices(v); m.SetUVs(0, uv); m.SetNormals(nn); m.SetTriangles(tr, 0);
        // as caras quedan co sentido correcto se o triángulo mira cara á normal
        int[] t = m.triangles;
        for (int i = 0; i < t.Length; i += 3)
        {
            Vector3 c = Vector3.Cross(v[t[i + 1]] - v[t[i]], v[t[i + 2]] - v[t[i]]);
            if (Vector3.Dot(c, nn[t[i]]) < 0f) { int s = t[i + 1]; t[i + 1] = t[i + 2]; t[i + 2] = s; }
        }
        m.triangles = t;
        m.RecalculateBounds();
        return m;
    }

    private Material CrearMaterial()
    {
        // copia dun material Lit xa usado na escena (así o shader vai na build); se non, Shader.Find
        Material baseM = null;
        XogoXeringas x = XogoXeringas.Instance;
        if (x != null && x.brazo != null)
        {
            Renderer r = x.brazo.GetComponentInChildren<Renderer>(true);
            if (r != null) baseM = r.sharedMaterial;
        }
        Material m = baseM != null ? new Material(baseM) : new Material(Shader.Find("Universal Render Pipeline/Lit"));
        m.name = "Billete_Xeringas";
        m.enableInstancing = true;
        Texture2D tx = TexturaBillete();
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tx);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", tx);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Smoothness")) m.SetFloat("_Smoothness", 0.15f);
        if (m.HasProperty("_BumpMap")) m.SetTexture("_BumpMap", null);
        m.DisableKeyword("_NORMALMAP");
        m.DisableKeyword("_EMISSION");
        return m;
    }

    // Textura procedural 64x32: fondo verde, marxe clara e círculo central
    private Texture2D TexturaBillete()
    {
        const int W = 64, H = 32;
        Texture2D t = new Texture2D(W, H, TextureFormat.RGBA32, false) { name = "Billete_Xeringas", filterMode = FilterMode.Point, wrapMode = TextureWrapMode.Clamp };
        Color fondo = corBillete, marxe = Color.Lerp(corBillete, Color.white, 0.55f), escuro = corBillete * 0.55f;
        escuro.a = 1f;
        for (int y = 0; y < H; y++)
            for (int x = 0; x < W; x++)
            {
                Color c = fondo;
                if (x < 3 || y < 3 || x >= W - 3 || y >= H - 3) c = marxe;
                else if (x < 5 || y < 5 || x >= W - 5 || y >= H - 5) c = escuro;
                float dx = (x - W * 0.5f) / 9f, dy = (y - H * 0.5f) / 9f;
                float d = dx * dx + dy * dy;
                if (d < 1f && d > 0.55f) c = escuro;
                else if (d <= 0.55f) c = marxe;
                if ((x == 12 || x == W - 13) && y > 8 && y < H - 8) c = escuro;
                t.SetPixel(x, y, c);
            }
        t.Apply(false, true);
        return t;
    }
}
