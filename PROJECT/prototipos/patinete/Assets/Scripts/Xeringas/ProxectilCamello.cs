using System.Collections.Generic;
using UnityEngine;

// Proyectiles temáticos lanzados en parábola por los camellos (sin láser).
// El jugador puede esquivarlos o cogerlos al vuelo y devolverlos al camello (con daño 1.5x, 2x, 3x o 5x).
public class ProxectilCamello : MonoBehaviour
{
    public enum Tipo
    {
        Botella,
        Navaja,
        JeringuillaSucia,
        Hacha,
        Patinete
    }

    public enum Estado
    {
        VoandoCaraXogador,
        NaMan,
        VoandoCaraCamello
    }

    public static readonly List<ProxectilCamello> Activos = new List<ProxectilCamello>();

    public Tipo TipoActual { get; private set; }
    public Estado EstadoActual { get; private set; }
    public float Dano { get; private set; }
    public string Etiqueta { get; private set; }

    private CamelloXeringas orixeCamello;
    private BrazoXeringas brazoMan;
    private Vector3 vel;
    private float gravidade = 9.8f;
    private float tempoVoo = 0.78f;
    private float t;
    private float toleranciaImpacto = 0.6f;
    private float chanY = -0.28f;
    private Vector3 xiro;
    private Vector3 posAnterior;
    private Transform marcaChan;
    private Renderer marcaRenderer;
    private TrailRenderer rastro;
    private Material matMarca;
    private Color corMarca = new Color(1f, 0.22f, 0.08f, 0.75f);

    public static float DanoDe(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Botella: return 1.5f;
            case Tipo.Navaja: return 2f;
            case Tipo.JeringuillaSucia: return 3f;
            case Tipo.Hacha: return 5f;
            case Tipo.Patinete: return 3f;
            default: return 1f;
        }
    }

    public static string EtiquetaDe(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Botella: return "LITRONA";
            case Tipo.Navaja: return "FACA";
            case Tipo.JeringuillaSucia: return "CHUTA SUCIA";
            case Tipo.Hacha: return "MACHADA";
            case Tipo.Patinete: return "PATINETE";
            default: return "UNA MIERDA";
        }
    }

    public static float TempoVooDe(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Navaja: return 0.68f;
            case Tipo.JeringuillaSucia: return 0.74f;
            case Tipo.Botella: return 0.80f;
            case Tipo.Hacha: return 0.88f;
            case Tipo.Patinete: return 0.85f;
            default: return 0.78f;
        }
    }

    public static Tipo EscollerTipo(int indiceCamello)
    {
        float r = RNGXeringas.Value;
        if (indiceCamello <= 0)
        {
            if (r < 0.45f) return Tipo.Botella;
            if (r < 0.80f) return Tipo.Navaja;
            if (r < 0.95f) return Tipo.JeringuillaSucia;
            return Tipo.Hacha;
        }
        if (indiceCamello == 1)
        {
            if (r < 0.30f) return Tipo.Botella;
            if (r < 0.65f) return Tipo.Navaja;
            if (r < 0.88f) return Tipo.JeringuillaSucia;
            return Tipo.Hacha;
        }
        if (r < 0.20f) return Tipo.Botella;
        if (r < 0.50f) return Tipo.Navaja;
        if (r < 0.78f) return Tipo.JeringuillaSucia;
        return Tipo.Hacha;
    }

    public static ProxectilCamello CrearPatineteRecollido(BrazoXeringas brazo, Transform modeloOrixinal)
    {
        if (brazo == null) return null;
        GameObject go = new GameObject("Proxectil_Patinete");
        ProxectilCamello p = go.AddComponent<ProxectilCamello>();
        p.TipoActual = Tipo.Patinete;
        p.Dano = DanoDe(Tipo.Patinete);
        p.Etiqueta = EtiquetaDe(Tipo.Patinete);
        p.gravidade = 9.8f;
        p.tempoVoo = TempoVooDe(Tipo.Patinete);
        p.xiro = new Vector3(520f, 140f, 180f);
        if (modeloOrixinal != null)
        {
            GameObject copia = Instantiate(modeloOrixinal.gameObject, go.transform, false);
            copia.name = "ModeloPatinete";
            copia.SetActive(true);
            foreach (Collider col in copia.GetComponentsInChildren<Collider>(true)) Destroy(col);
            copia.transform.localPosition = new Vector3(0f, -0.18f, 0f);
            copia.transform.localRotation = Quaternion.Euler(0f, 90f, 0f);
            copia.transform.localScale = Vector3.one * 0.48f;
            p.ConfigurarRastro(Tipo.Patinete);
        }
        else
        {
            p.ConstruirModelo(Tipo.Patinete);
        }
        brazo.CollerProxectil(p);
        return p;
    }

    public static ProxectilCamello LanzarDeCamello(CamelloXeringas camello, Tipo tipo, Vector3 orixe, Vector3 destino, float chanDestinoY, float tolerancia)
    {
        GameObject go = new GameObject("ProxectilCamello_" + tipo);
        ProxectilCamello p = go.AddComponent<ProxectilCamello>();
        p.Iniciar(camello, tipo, orixe, destino, chanDestinoY, tolerancia);
        return p;
    }

    private void OnEnable()
    {
        if (!Activos.Contains(this)) Activos.Add(this);
    }

    private void OnDisable()
    {
        Activos.Remove(this);
    }

    private void OnDestroy()
    {
        Activos.Remove(this);
        DestruirMarca();
    }

    private void Iniciar(CamelloXeringas camello, Tipo tipo, Vector3 orixe, Vector3 destino, float chanDestinoY, float tolerancia)
    {
        orixeCamello = camello;
        TipoActual = tipo;
        Dano = DanoDe(tipo);
        Etiqueta = EtiquetaDe(tipo);
        EstadoActual = Estado.VoandoCaraXogador;
        toleranciaImpacto = Mathf.Max(0.35f, tolerancia);
        chanY = chanDestinoY;
        tempoVoo = TempoVooDe(tipo);
        gravidade = 9.8f;
        t = 0f;

        transform.position = orixe;
        posAnterior = orixe;

        float T = Mathf.Max(0.45f, tempoVoo);
        vel = new Vector3(
            (destino.x - orixe.x) / T,
            (destino.y - orixe.y + 0.5f * gravidade * T * T) / T,
            (destino.z - orixe.z) / T
        );

        xiro = tipo == Tipo.Hacha
            ? new Vector3(680f, 90f, 120f)
            : tipo == Tipo.Navaja
                ? new Vector3(760f, 180f, 240f)
                : new Vector3(520f, 260f, 340f);

        ConstruirModelo(tipo);
        CrearMarcaChan(new Vector3(destino.x, chanY + 0.03f, destino.z));
    }

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (xogo != null && xogo.Rematado)
        {
            DestruirMarca();
            Destroy(gameObject);
            return;
        }
        bool xogando = xogo == null || xogo.Xogando;
        float dt = xogando ? Time.deltaTime : 0f;

        if (EstadoActual == Estado.NaMan)
        {
            SeguirMan();
            return;
        }
        if (dt <= 0f) return;

        t += dt;
        posAnterior = transform.position;
        vel += Vector3.down * (gravidade * dt);
        Vector3 p1 = posAnterior + vel * dt;
        transform.position = p1;
        transform.Rotate(xiro * dt, Space.Self);

        if (EstadoActual == Estado.VoandoCaraXogador)
        {
            ActualizarMarca();
            BrazoXeringas brazo = xogo != null ? xogo.brazo : null;
            if (brazo != null && (t >= tempoVoo || p1.z <= brazo.Z + 0.08f))
            {
                if (Mathf.Abs(brazo.X - p1.x) < toleranciaImpacto)
                {
                    if (TipoActual == Tipo.Botella || TipoActual == Tipo.Hacha)
                        SonsXeringas.Tocar(SomImpactoCorpo(), p1, 0.95f);
                    if (xogo != null) xogo.RecibirDisparo(orixeCamello, Dano);
                    DestruirMarca();
                    Destroy(gameObject);
                    return;
                }
                if (t >= tempoVoo + 0.12f || p1.y <= chanY + 0.02f || p1.z < brazo.Z - 1.2f)
                {
                    SonsXeringas.Tocar(SomImpactoChan(), p1, 0.85f);
                    DestruirMarca();
                    Destroy(gameObject);
                    return;
                }
            }
            else if (t > tempoVoo + 0.6f || p1.y <= chanY - 1f)
            {
                DestruirMarca();
                Destroy(gameObject);
            }
        }
        else if (EstadoActual == Estado.VoandoCaraCamello)
        {
            CamelloXeringas c = CamelloXeringas.Tocado(posAnterior, p1);
            if (c != null)
            {
                c.RecibirPicotazo(Dano);
                SonsXeringas.Tocar(SomImpactoCorpo(), p1, 1f);
                CrearChispa(p1, CorRastro(TipoActual));
                Destroy(gameObject);
                return;
            }
            if (p1.y <= chanY + 0.02f)
            {
                SonsXeringas.Tocar(SomImpactoChan(), p1, 0.85f);
                Destroy(gameObject);
                return;
            }
            if (t > 4f || Mathf.Abs(p1.x) > 6.5f)
            {
                if (Mathf.Abs(p1.x) > 6.5f) SonsXeringas.Tocar(SomXer.ImpactoParede, p1, 0.7f);
                Destroy(gameObject);
            }
        }
    }

    // Captura al vuelo con el botón de coger del brazo
    public static ProxectilCamello BuscarParaColler(Vector3 man, float radioX, float radioZ = 1.85f)
    {
        ProxectilCamello mellor = null;
        float dMellor = float.MaxValue;
        for (int i = 0; i < Activos.Count; i++)
        {
            ProxectilCamello proj = Activos[i];
            if (proj == null || proj.EstadoActual != Estado.VoandoCaraXogador) continue;
            Vector3 p = proj.transform.position;
            float dx = Mathf.Abs(p.x - man.x);
            float dz = p.z - man.z;
            float dy = p.y - man.y;
            if (dx > radioX || dz < -0.55f || dz > radioZ || dy < -0.7f || dy > 1.2f) continue;
            float score = Mathf.Abs(dz) + dx * 0.5f;
            if (score < dMellor) { dMellor = score; mellor = proj; }
        }
        return mellor;
    }

    public void Coller(BrazoXeringas brazo)
    {
        brazoMan = brazo;
        EstadoActual = Estado.NaMan;
        DestruirMarca();
        if (rastro != null) { rastro.emitting = false; rastro.Clear(); }
        SeguirMan();
    }

    public void LanzarDeVolta(Vector3 orixe, Vector3 vel0, float grav)
    {
        brazoMan = null;
        EstadoActual = Estado.VoandoCaraCamello;
        transform.position = orixe;
        posAnterior = orixe;
        vel = vel0;
        gravidade = grav;
        t = 0f;
        if (rastro != null) { rastro.Clear(); rastro.emitting = true; }
    }

    private SomXer SomImpactoChan()
    {
        if (TipoActual == Tipo.Botella) return SomXer.BotellaChan;
        if (TipoActual == Tipo.Hacha || TipoActual == Tipo.Patinete) return SomXer.HachaChan;
        return SomXer.ImpactoChan;
    }

    private SomXer SomImpactoCorpo()
    {
        if (TipoActual == Tipo.Botella) return SomXer.BotellaCamello;
        if (TipoActual == Tipo.Hacha || TipoActual == Tipo.Patinete) return SomXer.HachaCamello;
        return SomXer.ImpactoCarne;
    }

    private void SeguirMan()
    {
        if (brazoMan == null || brazoMan.puno == null) return;
        transform.SetPositionAndRotation(
            brazoMan.puno.position + new Vector3(0f, 0.04f, 0.08f),
            brazoMan.puno.rotation * Quaternion.Euler(20f, 15f, 0f)
        );
    }

    // ---------------- Marca de peligro en el suelo
    private void CrearMarcaChan(Vector3 pos)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Cylinder);
        g.name = "MarcaPerigo_" + TipoActual;
        Collider col = g.GetComponent<Collider>();
        if (col != null) Destroy(col);
        g.transform.position = pos;
        float d = toleranciaImpacto * 2f;
        g.transform.localScale = new Vector3(d, 0.012f, d);
        marcaRenderer = g.GetComponent<Renderer>();
        if (marcaRenderer != null)
        {
            marcaRenderer.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            marcaRenderer.receiveShadows = false;
            matMarca = CrearMaterialUnlit(corMarca);
            marcaRenderer.sharedMaterial = matMarca;
        }
        marcaChan = g.transform;
    }

    private void ActualizarMarca()
    {
        if (marcaChan == null || matMarca == null) return;
        float k = Mathf.Clamp01(t / Mathf.Max(0.1f, tempoVoo));
        float pulso = 0.65f + 0.35f * Mathf.Sin(t * 28f);
        Color c = Color.Lerp(new Color(1f, 0.45f, 0.05f, 0.65f), new Color(1f, 0.08f, 0.05f, 0.95f), k);
        c.a *= pulso;
        AplicarCorMat(matMarca, c);
        float d = toleranciaImpacto * 2f * Mathf.Lerp(0.75f, 1.05f, k);
        marcaChan.localScale = new Vector3(d, 0.012f, d);
    }

    private void DestruirMarca()
    {
        if (marcaChan != null) { Destroy(marcaChan.gameObject); marcaChan = null; }
        if (matMarca != null) { Destroy(matMarca); matMarca = null; }
    }

    // ---------------- Modelos 3D procedurales + estela
    private void ConstruirModelo(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Botella:
                Parte(PrimitiveType.Cylinder, new Vector3(0f, -0.05f, 0f), new Vector3(0.11f, 0.13f, 0.11f), Quaternion.identity, new Color(0.10f, 0.45f, 0.14f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, 0.13f, 0f), new Vector3(0.05f, 0.08f, 0.05f), Quaternion.identity, new Color(0.12f, 0.50f, 0.16f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, -0.03f, 0f), new Vector3(0.116f, 0.05f, 0.116f), Quaternion.identity, new Color(0.92f, 0.88f, 0.72f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.045f, 0.025f, 0.045f), Quaternion.identity, new Color(0.72f, 0.54f, 0.30f));
                break;

            case Tipo.Navaja:
                Parte(PrimitiveType.Cube, new Vector3(0f, -0.09f, 0f), new Vector3(0.05f, 0.17f, 0.035f), Quaternion.identity, new Color(0.28f, 0.14f, 0.06f));
                Parte(PrimitiveType.Cube, new Vector3(0f, 0.0f, 0f), new Vector3(0.06f, 0.025f, 0.04f), Quaternion.identity, new Color(0.85f, 0.70f, 0.22f));
                Parte(PrimitiveType.Cube, new Vector3(0f, 0.13f, 0f), new Vector3(0.042f, 0.22f, 0.014f), Quaternion.identity, new Color(0.85f, 0.89f, 0.94f));
                break;

            case Tipo.JeringuillaSucia:
                Parte(PrimitiveType.Cylinder, new Vector3(0f, 0f, 0f), new Vector3(0.075f, 0.15f, 0.075f), Quaternion.identity, new Color(0.60f, 0.78f, 0.20f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, 0.02f, 0f), new Vector3(0.05f, 0.11f, 0.05f), Quaternion.identity, new Color(0.32f, 0.95f, 0.18f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, -0.17f, 0f), new Vector3(0.035f, 0.08f, 0.035f), Quaternion.identity, new Color(0.25f, 0.22f, 0.18f));
                Parte(PrimitiveType.Cube, new Vector3(0f, -0.25f, 0f), new Vector3(0.11f, 0.02f, 0.07f), Quaternion.identity, new Color(0.35f, 0.30f, 0.22f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, 0.22f, 0f), new Vector3(0.016f, 0.10f, 0.016f), Quaternion.identity, new Color(0.82f, 0.84f, 0.86f));
                break;

            case Tipo.Hacha:
                Parte(PrimitiveType.Cylinder, new Vector3(0f, -0.06f, 0f), new Vector3(0.045f, 0.28f, 0.045f), Quaternion.identity, new Color(0.46f, 0.25f, 0.10f));
                Parte(PrimitiveType.Cube, new Vector3(0.08f, 0.15f, 0f), new Vector3(0.22f, 0.17f, 0.035f), Quaternion.identity, new Color(0.30f, 0.33f, 0.38f));
                Parte(PrimitiveType.Cube, new Vector3(0.18f, 0.15f, 0f), new Vector3(0.045f, 0.19f, 0.022f), Quaternion.identity, new Color(0.92f, 0.94f, 0.98f));
                break;

            case Tipo.Patinete:
                Parte(PrimitiveType.Cube, new Vector3(0f, -0.14f, 0f), new Vector3(0.11f, 0.03f, 0.42f), Quaternion.identity, new Color(0.16f, 0.18f, 0.22f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, 0.08f, 0.16f), new Vector3(0.032f, 0.22f, 0.032f), Quaternion.Euler(-12f, 0f, 0f), new Color(0.20f, 0.22f, 0.26f));
                Parte(PrimitiveType.Cube, new Vector3(0f, 0.29f, 0.12f), new Vector3(0.24f, 0.028f, 0.03f), Quaternion.identity, new Color(0.95f, 0.55f, 0.12f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, -0.17f, -0.18f), new Vector3(0.09f, 0.03f, 0.09f), Quaternion.Euler(0f, 0f, 90f), new Color(0.08f, 0.08f, 0.10f));
                Parte(PrimitiveType.Cylinder, new Vector3(0f, -0.17f, 0.18f), new Vector3(0.09f, 0.03f, 0.09f), Quaternion.Euler(0f, 0f, 90f), new Color(0.08f, 0.08f, 0.10f));
                break;
        }

        ConfigurarRastro(tipo);
    }

    private void ConfigurarRastro(Tipo tipo)
    {
        rastro = gameObject.AddComponent<TrailRenderer>();
        rastro.time = 0.22f;
        rastro.startWidth = tipo == Tipo.Patinete ? 0.22f : tipo == Tipo.Hacha ? 0.16f : 0.10f;
        rastro.endWidth = 0.01f;
        rastro.minVertexDistance = 0.05f;
        rastro.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
        Color cR = CorRastro(tipo);
        rastro.sharedMaterial = CrearMaterialUnlit(cR);
        Gradient g = new Gradient();
        g.SetKeys(
            new[] { new GradientColorKey(cR, 0f), new GradientColorKey(cR, 1f) },
            new[] { new GradientAlphaKey(0.85f, 0f), new GradientAlphaKey(0f, 1f) }
        );
        rastro.colorGradient = g;
    }

    private void Parte(PrimitiveType prim, Vector3 pos, Vector3 esc, Quaternion rot, Color cor)
    {
        GameObject g = GameObject.CreatePrimitive(prim);
        Collider col = g.GetComponent<Collider>();
        if (col != null) Destroy(col);
        g.transform.SetParent(transform, false);
        g.transform.localPosition = pos;
        g.transform.localRotation = rot;
        g.transform.localScale = esc;
        Renderer r = g.GetComponent<Renderer>();
        if (r != null)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial = CrearMaterialLit(cor);
        }
    }

    private static Color CorRastro(Tipo tipo)
    {
        switch (tipo)
        {
            case Tipo.Botella: return new Color(0.45f, 0.95f, 0.35f, 1f);
            case Tipo.Patinete: return new Color(1f, 0.72f, 0.15f, 0.95f);
            case Tipo.Navaja: return new Color(0.92f, 0.95f, 1f, 1f);
            case Tipo.JeringuillaSucia: return new Color(0.55f, 1f, 0.15f, 1f);
            case Tipo.Hacha: return new Color(1f, 0.38f, 0.12f, 1f);
            default: return Color.white;
        }
    }

    private static void CrearChispa(Vector3 pos, Color cor)
    {
        GameObject g = GameObject.CreatePrimitive(PrimitiveType.Sphere);
        g.name = "ChispaProxectil";
        Collider col = g.GetComponent<Collider>();
        if (col != null) Destroy(col);
        g.transform.position = pos;
        g.transform.localScale = Vector3.one * 0.28f;
        Renderer r = g.GetComponent<Renderer>();
        if (r != null)
        {
            r.shadowCastingMode = UnityEngine.Rendering.ShadowCastingMode.Off;
            r.sharedMaterial = CrearMaterialUnlit(cor);
        }
        Destroy(g, 0.12f);
    }

    private static Material CrearMaterialLit(Color cor)
    {
        Material baseM = null;
        XogoXeringas x = XogoXeringas.Instance;
        if (x != null && x.brazo != null)
        {
            Renderer r = x.brazo.GetComponentInChildren<Renderer>(true);
            if (r != null) baseM = r.sharedMaterial;
        }
        Material m = baseM != null
            ? new Material(baseM)
            : new Material(Shader.Find("Universal Render Pipeline/Lit") ?? Shader.Find("Standard"));
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", null);
        if (m.HasProperty("_MainTex")) m.SetTexture("_MainTex", null);
        AplicarCorMat(m, cor);
        return m;
    }

    private static Material CrearMaterialUnlit(Color cor)
    {
        Shader sh = Shader.Find("Sprites/Default") ?? Shader.Find("Universal Render Pipeline/Unlit") ?? Shader.Find("Unlit/Color");
        Material m = new Material(sh);
        AplicarCorMat(m, cor);
        return m;
    }

    private static void AplicarCorMat(Material m, Color cor)
    {
        if (m == null) return;
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", cor);
        if (m.HasProperty("_Color")) m.SetColor("_Color", cor);
    }
}
