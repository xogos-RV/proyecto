using UnityEngine;

// Unha xeringa que cae. O pivote está na punta da agulla e o corpo vai cara a +Y local.
// Se toca o brazo crávase no codo: entra un pouco, báixase o émbolo (o líquido desaparece),
// queda un intre e despois cae soltándose. Reutilízase (pool do XeradorXeringas).
// Tamén se pode COLLER (queda na man do brazo) e LANZAR (voa en parábola cara a +Z; se lle dá a un
// camello, dórmeo e queda cravada nel; se non, cae ao chan e desaparece).
public class Xeringa : MonoBehaviour
{
    public enum Estado { Libre, Caendo, Cravada, Soltandose, NaMan, Voando, NoBranco, NoChan }

    [Header("Partes")]
    [Tooltip("Pivote do líquido (escálase en Y desde abaixo)")]
    public Transform liquido;
    [Tooltip("Émbolo (baixa ao inxectar)")]
    public Transform embolo;
    public TrailRenderer rastro;

    [Header("Colisión")]
    [Tooltip("Do pivote (punta) ata aquí conta como zona que pica (m, local)")]
    public float lonxitudeColision = 0.36f;
    public float radio = 0.03f;

    [Header("Inxección")]
    public float tempoEntrada = 0.12f;
    public float tempoEmbolo = 0.45f;
    public float tempoCravada = 1.0f;
    [Tooltip("Canto entra a agulla no brazo (m, local)")]
    public float profundidade = 0.05f;
    [Tooltip("Percorrido do émbolo (m, local)")]
    public float percorridoEmbolo = 0.14f;
    [Tooltip("Escala da xeringa cravada respecto da que cae")]
    public float escalaCravada = 0.55f;
    [Tooltip("Rotación local da xeringa cravada (graos)")]
    public Vector3 rotacionCravada = new Vector3(0f, 0f, -48f);

    [Header("Na man e lanzada")]
    [Tooltip("Desprazamento respecto do puño cando está na man (mundo, m)")]
    public Vector3 desprazamentoMan = new Vector3(0.02f, 0.06f, 0.05f);
    [Tooltip("Escala na man respecto da que cae")]
    public float escalaMan = 0.75f;
    [Tooltip("Altura do chan para as lanzadas (mundo)")]
    public float chanY = -0.3f;
    [Tooltip("Segundos que queda no chan unha lanzada que non deu a ninguén")]
    public float tempoNoChan = 1.5f;

    public Estado EstadoActual { get; private set; } = Estado.Libre;
    public bool Activa => EstadoActual != Estado.Libre;

    private XeradorXeringas xerador;
    private float velocidade;
    private float gravidade;
    private float alturaFin;
    private float t;
    private float xiro;
    private Vector3 escalaBase = Vector3.one;
    private Vector3 escalaLiquido = Vector3.one;
    private Vector3 posEmbolo;
    private Vector3 velSolta;
    private bool iniciada;
    private BrazoXeringas brazoMan;
    private Vector3 velVoo;
    private float gravVoo;
    private float offsetZ;

    private void Iniciar()
    {
        if (iniciada) return;
        iniciada = true;
        escalaBase = transform.localScale;
        if (liquido != null) escalaLiquido = liquido.localScale;
        if (embolo != null) posEmbolo = embolo.localPosition;
    }

    public void Lanzar(XeradorXeringas x, Vector3 pos, float vel, float grav, float yFin, float inclinacion)
    {
        Iniciar();
        xerador = x;
        transform.SetParent(x.contedor != null ? x.contedor : x.transform, false);
        transform.SetPositionAndRotation(pos, Quaternion.Euler(0f, RNGXeringas.Range(-25f, 25f), inclinacion));
        transform.localScale = escalaBase;
        velocidade = vel;
        gravidade = grav;
        alturaFin = yFin;
        offsetZ = x.brazo != null ? pos.z - x.brazo.transform.position.z : 0f;
        ResetarPartes();
        if (rastro != null) { rastro.Clear(); rastro.emitting = true; }
        gameObject.SetActive(true);
        EstadoActual = Estado.Caendo;
    }

    private void ResetarPartes()
    {
        if (liquido != null) liquido.localScale = escalaLiquido;
        if (embolo != null) embolo.localPosition = posEmbolo;
    }

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        bool xogando = xogo == null || xogo.Xogando;
        float dt = xogando ? Time.deltaTime : 0f;
        if (dt <= 0f) return;

        switch (EstadoActual)
        {
            case Estado.Caendo: Caer(dt); break;
            case Estado.Cravada: AnimarCravada(dt); break;
            case Estado.Soltandose: Soltar(dt); break;
            case Estado.NaMan: SeguirMan(); break;
            case Estado.Voando: Voar(dt); break;
            case Estado.NoChan:
                t += dt;
                if (t > tempoNoChan) Devolver();
                break;
        }
    }

    private void Caer(float dt)
    {
        velocidade += gravidade * dt;
        BrazoXeringas brazo = xerador != null ? xerador.brazo : null;
        Vector3 pc = transform.position + Vector3.down * (velocidade * dt);
        if (brazo != null) pc.z = brazo.transform.position.z + offsetZ; // cae no plano do xogador aínda que avance
        transform.position = pc;

        if (brazo != null)
        {
            Vector3 a = transform.position;
            Vector3 b = transform.TransformPoint(Vector3.up * lonxitudeColision);
            if (brazo.Colide(a, b, radio * transform.lossyScale.x) && brazo.RecibirPicotazo(this))
            {
                Cravar(brazo);
                return;
            }
        }

        if (transform.position.y < alturaFin)
        {
            Devolver();
        }
    }

    public void Cravar(BrazoXeringas brazo)
    {
        Iniciar();
        if (xerador == null && XogoXeringas.Instance != null) xerador = XogoXeringas.Instance.xerador;
        Transform punto = brazo.puntoInxeccion != null ? brazo.puntoInxeccion : brazo.transform;
        transform.SetParent(punto, false);
        transform.localPosition = Vector3.zero;
        transform.localRotation = Quaternion.Euler(rotacionCravada);
        float escalaPai = Mathf.Max(0.0001f, punto.lossyScale.x);
        transform.localScale = escalaBase * (escalaCravada / escalaPai);
        ResetarPartes();
        if (rastro != null) { rastro.emitting = false; rastro.Clear(); }
        gameObject.SetActive(true);
        t = 0f;
        EstadoActual = Estado.Cravada;
    }

    private void AnimarCravada(float dt)
    {
        t += dt;
        // entra a agulla
        float e = Mathf.Clamp01(t / tempoEntrada);
        transform.localPosition = transform.localRotation * Vector3.down * (profundidade * e * e);

        // baixa o émbolo e baleira o líquido
        float k = Mathf.Clamp01((t - tempoEntrada) / tempoEmbolo);
        k = k * k * (3f - 2f * k);
        if (embolo != null) embolo.localPosition = posEmbolo + Vector3.down * (percorridoEmbolo * k);
        if (liquido != null) liquido.localScale = new Vector3(escalaLiquido.x, Mathf.Lerp(escalaLiquido.y, escalaLiquido.y * 0.04f, k), escalaLiquido.z);

        if (t >= tempoEntrada + tempoEmbolo + tempoCravada)
        {
            // sóltase e cae
            Vector3 p = transform.position;
            Quaternion r = transform.rotation;
            Vector3 s = transform.lossyScale;
            transform.SetParent(xerador != null && xerador.contedor != null ? xerador.contedor : null, true);
            transform.SetPositionAndRotation(p, r);
            velSolta = new Vector3(RNGXeringas.Range(0.3f, 0.8f), 0.6f, -0.2f);
            xiro = RNGXeringas.Range(-220f, -120f);
            t = 0f;
            EstadoActual = Estado.Soltandose;
        }
    }

    private void Soltar(float dt)
    {
        t += dt;
        velSolta += Vector3.down * (9.8f * dt);
        transform.position += velSolta * dt;
        transform.Rotate(0f, 0f, xiro * dt, Space.World);
        if (t > 1.2f || transform.position.y < alturaFin - 1f)
        {
            Devolver();
        }
    }

    // ---- na man
    public void Coller(BrazoXeringas brazo)
    {
        Iniciar();
        brazoMan = brazo;
        transform.SetParent(xerador != null && xerador.contedor != null ? xerador.contedor : null, true);
        transform.localScale = escalaBase * escalaMan;
        ResetarPartes();
        if (rastro != null) { rastro.emitting = false; rastro.Clear(); }
        gameObject.SetActive(true);
        EstadoActual = Estado.NaMan;
        SeguirMan();
    }

    private void SeguirMan()
    {
        if (brazoMan == null || brazoMan.puno == null) return;
        // LookRotation(up, back): +Y local (o corpo) cara á cámara => a agulla (-Y) apunta adiante (+Z)
        transform.SetPositionAndRotation(brazoMan.puno.position + desprazamentoMan,
            Quaternion.LookRotation(Vector3.up, Vector3.back) * Quaternion.Euler(0f, 15f, 0f));
    }

    // ---- lanzada
    public void Lanzar(Vector3 orixe, Vector3 vel0, float grav)
    {
        Iniciar();
        brazoMan = null;
        velVoo = vel0;
        gravVoo = grav;
        transform.position = orixe;
        Orientar();
        if (rastro != null) { rastro.Clear(); rastro.emitting = true; }
        t = 0f;
        EstadoActual = Estado.Voando;
    }

    private void Orientar()
    {
        if (velVoo.sqrMagnitude > 1e-4f) transform.rotation = Quaternion.FromToRotation(Vector3.down, velVoo.normalized);
    }

    private void Voar(float dt)
    {
        t += dt;
        velVoo += Vector3.down * (gravVoo * dt);
        Vector3 p0 = transform.position;
        Vector3 p1 = p0 + velVoo * dt;
        transform.position = p1;
        Orientar();

        CamelloXeringas c = CamelloXeringas.Tocado(p0, p1);
        if (c != null)
        {
            c.RecibirPicotazo(1f);
            SonsXeringas.Tocar(SomXer.ImpactoCarne);
            if (rastro != null) rastro.emitting = false;
            transform.SetParent(c.transform, true); // queda cravada no camello
            EstadoActual = Estado.NoBranco;
            return;
        }
        if (p1.y <= chanY + 0.02f)
        {
            p1.y = chanY + 0.02f;
            transform.position = p1;
            transform.rotation = Quaternion.Euler(0f, RNGXeringas.Range(0f, 360f), 90f);
            if (rastro != null) rastro.emitting = false;
            t = 0f;
            EstadoActual = Estado.NoChan;
            SonsXeringas.Tocar(SomXer.ImpactoChan);
            return;
        }
        if (t > 4f || Mathf.Abs(p1.x) > 6f)
        {
            if (Mathf.Abs(p1.x) > 6f) SonsXeringas.Tocar(SomXer.ImpactoParede);
            Devolver();
        }
    }

    // --- Foto do estado (repeticións)
    public bool FotoValida => EstadoActual == Estado.Caendo || EstadoActual == Estado.Voando;

    public void FotoEscribir(BufXer w)
    {
        w.WB((byte)EstadoActual); w.WV(transform.position); w.WF(velocidade); w.WV(velVoo); w.WF(t);
    }

    // -1 = estado distinto (non se corrixe); se non, deriva de posición (m)
    public static float FotoLer(BufXer r, Xeringa s, bool aplicar)
    {
        Estado e = (Estado)r.RB(); Vector3 p = r.RV(); float v = r.RF(); Vector3 vv = r.RV(); float tt = r.RF();
        if (s == null || s.EstadoActual != e) return -1f;
        float d = Vector3.Distance(s.transform.position, p);
        if (aplicar) { s.transform.position = p; s.velocidade = v; s.velVoo = vv; s.t = tt; }
        return d;
    }

    public void Devolver()
    {
        brazoMan = null;
        EstadoActual = Estado.Libre;
        if (rastro != null) rastro.emitting = false;
        gameObject.SetActive(false);
        if (xerador != null) xerador.Devolver(this);
    }
}

