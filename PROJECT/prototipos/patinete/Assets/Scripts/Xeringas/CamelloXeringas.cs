using System.Collections.Generic;
using UnityEngine;

// Camello do corredor das xeringas. Bloquea o paso (non se pode avanzar a menos de "distanciaBloqueo"
// del) ata que o durmes cunha xeringa lanzada. Cando te achegas reclama a pasta cun bocadillo e
// dispara coa pistola en ciclos: APUNTAR (láser vermello que te segue) -> AVISO (fixa o punto e o
// láser e o canón escintilan) -> DISPARO (se segues nesa X, impacto). Esquívase co movemento lateral.
//
// MODELO INTERCAMBIABLE: o aspecto vén de "prefabModelo", que se instancia dentro de "hueco" ao
// empezar. Cambiar o provisional (primitivas) polo definitivo (low-poly + Mixamo) é só cambiar o
// prefab no Inspector; o código non se toca. O modelo pode traer:
//  - Fillos con nome "Arma", "Boca" (punta do canón), "Cabeza" e "BrazoArma" (pivote do brazo da
//    pistola). Se faltan, úsanse puntos por defecto.
//  - Un Animator (Humanoid ou non). Para cada estado (Idle, Apuntar, Disparar, Dormir) úsase, por
//    orde: un parámetro Trigger con ese nome; se non, un estado co mesmo nome na capa 0 (CrossFade).
//    Se o Animator non ten nada diso (ou non hai Animator), úsanse as poses provisionais por código.
public class CamelloXeringas : MonoBehaviour
{
    public enum Estado { Agardando, Reclamando, Apuntando, Aviso, Disparando, Durmindo }

    public static readonly List<CamelloXeringas> Todos = new List<CamelloXeringas>();

    [Header("Modelo (intercambiable)")]
    [Tooltip("Prefab do aspecto do camello. Baleiro = deixar o que xa haxa dentro do hueco")]
    public GameObject prefabModelo;
    [Tooltip("Onde se instancia o modelo (orixe nos pés, mirando a +Z local)")]
    public Transform hueco;
    public string nomeArma = "Arma";
    public string nomeBoca = "Boca";
    public string nomeCabeza = "Cabeza";
    public string nomeBrazoArma = "BrazoArma";
    [Tooltip("Nomes dos triggers / estados do Animator")]
    public string animIdle = "Idle", animApuntar = "Apuntar", animDisparar = "Disparar", animDormir = "Dormir";
    [Tooltip("Usar as poses provisionais por código aínda que haxa Animator")]
    public bool forzarPosesProvisionais;

    [Header("Bocadillo")]
    [TextArea(1, 3)] public string textoReclamo = "Oye tío, ¿qué hay de lo mío? ¡No te fío más, eh!";
    public string textoDurmindo = "Zzz...";
    [Tooltip("Altura do bocadillo sobre a cabeza (m)")]
    public float alturaBocadillo = 0.55f;

    [Header("Comportamento")]
    [Tooltip("Empeza a reclamar e disparar cando o xogador está a menos destes metros (en Z)")]
    public float distanciaActivacion = 10f;
    [Tooltip("O xogador non pode achegarse máis ca isto (en Z) mentres estea esperto")]
    public float distanciaBloqueo = 4f;
    [Tooltip("Segundos reclamando antes do primeiro disparo")]
    public float tempoReclamo = 1.8f;
    [Tooltip("Segundos apuntando (o láser segue ao xogador)")]
    public float tempoApuntar = 1.1f;
    [Tooltip("Segundos de aviso co punto xa fixado (escintila) antes do disparo")]
    public float tempoAviso = 0.4f;
    [Tooltip("Segundos entre disparos")]
    public float pausaEntreDisparos = 1.6f;
    [Tooltip("Se ao disparar o brazo está a menos destes metros en X do punto fixado, impacto")]
    public float toleranciaImpacto = 0.6f;
    [Tooltip("Rapidez coa que o láser segue ao xogador mentres apunta")]
    public float seguimentoApuntado = 6f;

    [Header("Chegada en patinete")]
    [Tooltip("Patinete eléctrico (fillo do camello, orixe no chan). Baleiro = entra camiñando sen patinete")]
    public Transform patinete;
    [Tooltip("Duración total da chegada (s): rodar, frear e baixar. Mentres dura non reclama nin dispara")]
    [Min(0f)] public float duracionEntrada = 1.5f;
    [Tooltip("Metros desde o fondo (máis Z) desde os que chega rodando")]
    public float distanciaEntrada = 7f;
    [Tooltip("Fracción da chegada na que remata a freada (0-1); despois báixase")]
    [Range(0.3f, 0.95f)] public float fraccionFreada = 0.62f;
    [Tooltip("Altura da plataforma do patinete (m): o camello vai de pé enriba")]
    public float alturaPlataforma = 0.13f;
    [Tooltip("Onde queda aparcado o patinete despois de baixar (local: X ao lado, Z adiante)")]
    public Vector3 aparcadoPatinete = new Vector3(-0.55f, 0f, 0.15f);
    [Tooltip("Graos que se inclina o patinete aparcado (apoiado no pé)")]
    public float inclinacionAparcado = 9f;

    [Header("Corpo (para os impactos das xeringas)")]
    public float radioCorpo = 0.42f;
    public float altoCorpo = 1.8f;

    [Header("Efectos")]
    public LineRenderer laser;
    public LineRenderer trazador;
    public GameObject fogonazo;
    [Tooltip("Graos que cae cara atrás ao durmir (pose provisional)")]
    public float anguloDurmir = 82f;
    public float tempoCaer = 0.6f;

    public Estado EstadoActual { get; private set; } = Estado.Agardando;
    public bool Esperto => EstadoActual != Estado.Durmindo;
    public int Disparos { get; private set; }

    private Transform arma, boca, cabeza, brazoArma;
    private Quaternion rotBrazoArma;
    private Animator animator;
    private readonly HashSet<string> triggers = new HashSet<string>();
    private HUDXeringas.Bocadillo bocadillo;
    private float t;
    private float tCaer = -1f;
    private Vector3 obxectivo;
    private Quaternion rotHueco;
    private float tEntrada = -1f;
    private Vector3 posFinal, posEntrada;
    private Vector3 posPatinete;
    private Quaternion rotPatinete;
    private Color? corChandal;
    public bool Entrando => tEntrada >= 0f;
    // Onde queda o camello (durante a chegada, o destino; despois, onde está)
    public Vector3 PosicionDestino => tEntrada >= 0f ? posFinal : transform.position;

    // Cor do chándal: MaterialPropertyBlock nos renderers con material "Chandal" (non se toca o prefab)
    public void PorCorChandal(Color c)
    {
        corChandal = c;
        AplicarCor();
    }

    private void AplicarCor()
    {
        if (corChandal == null || hueco == null) return;
        var mpb = new MaterialPropertyBlock();
        foreach (Renderer r in hueco.GetComponentsInChildren<Renderer>(true))
        {
            if (r.sharedMaterial == null || !r.sharedMaterial.name.Contains("Chandal")) continue;
            r.GetPropertyBlock(mpb);
            mpb.SetColor("_BaseColor", corChandal.Value);
            mpb.SetColor("_Color", corChandal.Value);
            r.SetPropertyBlock(mpb);
        }
    }

    // Chega desde o fondo de pé no patinete, frea, baixa (o patinete queda aparcado ao lado) e só
    // entón empeza a reclamar. Mentres dura non reclama nin dispara.
    public void Aparecer()
    {
        if (duracionEntrada <= 0f) return;
        posFinal = transform.position;
        posEntrada = posFinal + Vector3.forward * distanciaEntrada;
        transform.position = posEntrada;
        transform.rotation = Quaternion.Euler(0f, 180f, 0f); // mirando cara ao xogador (-Z)
        tEntrada = 0f;
        PoseEntrada(0f);
        SonsXeringas.Tocar(SomXer.PatineteChegada, transform.position);
    }

    private void PoseEntrada(float k)
    {
        float kf = fraccionFreada;
        if (k < kf)
        {
            // rodando e freando (ease-out), de pé na plataforma e un pouco inclinado cara atrás ao frear
            float a = k / kf;
            float e = 1f - (1f - a) * (1f - a) * (1f - a);
            transform.position = Vector3.Lerp(posEntrada, posFinal, e);
            float freo = Mathf.Clamp01((a - 0.55f) / 0.45f);
            hueco.localPosition = Vector3.up * alturaPlataforma;
            hueco.localRotation = rotHueco * Quaternion.Euler(-8f * Mathf.Sin(Mathf.PI * freo), 0f, 0f);
            if (patinete != null) patinete.SetLocalPositionAndRotation(Vector3.zero, Quaternion.identity);
        }
        else
        {
            // baixa: o camello pasa ao chan cara adiante e o patinete queda aparcado ao lado, inclinado
            float b = Mathf.Clamp01((k - kf) / (1f - kf));
            float e = b * b * (3f - 2f * b);
            transform.position = posFinal;
            float salto = Mathf.Sin(Mathf.PI * e) * 0.08f;
            hueco.localPosition = Vector3.up * (alturaPlataforma * (1f - e) + salto) + Vector3.forward * (0.2f * e);
            hueco.localRotation = rotHueco;
            if (patinete != null)
                patinete.SetLocalPositionAndRotation(Vector3.Lerp(Vector3.zero, aparcadoPatinete, e),
                    Quaternion.Euler(0f, 0f, inclinacionAparcado * e));
        }
    }

    // --- Foto do estado (repeticións)
    public void FotoEscribir(BufXer w)
    {
        w.WBool(gameObject.activeSelf); w.WB((byte)EstadoActual); w.WF(t); w.WF(tCaer); w.WF(tEntrada);
        w.WV(obxectivo); w.WV(transform.position); w.WQ(transform.rotation);
    }

    public void FotoLer(BufXer r, bool aplicar)
    {
        bool act = r.RBool(); Estado e = (Estado)r.RB(); float tt = r.RF(), tc = r.RF(), te = r.RF();
        Vector3 ob = r.RV(), pos = r.RV(); Quaternion q = r.RQ();
        if (!aplicar || !act || !gameObject.activeSelf) return;
        EstadoActual = e; t = tt; tCaer = tc; tEntrada = te; obxectivo = ob;
        transform.SetPositionAndRotation(pos, q);
    }

    private void OnEnable() { if (!Todos.Contains(this)) Todos.Add(this); }
    private void OnDisable() { Todos.Remove(this); }

    private void Awake()
    {
        if (hueco == null) hueco = transform;
        if (prefabModelo != null)
        {
            for (int i = hueco.childCount - 1; i >= 0; i--) Destroy(hueco.GetChild(i).gameObject);
            GameObject m = Instantiate(prefabModelo, hueco, false);
            m.name = prefabModelo.name;
        }
        rotHueco = hueco.localRotation;
        if (patinete != null) { posPatinete = patinete.localPosition; rotPatinete = patinete.localRotation; }
        arma = Buscar(hueco, nomeArma);
        boca = Buscar(hueco, nomeBoca);
        cabeza = Buscar(hueco, nomeCabeza);
        brazoArma = Buscar(hueco, nomeBrazoArma);
        if (brazoArma != null) rotBrazoArma = brazoArma.localRotation;
        animator = hueco.GetComponentInChildren<Animator>();
        if (animator != null && animator.runtimeAnimatorController != null)
            foreach (AnimatorControllerParameter p in animator.parameters)
                if (p.type == AnimatorControllerParameterType.Trigger) triggers.Add(p.name);
        if (laser != null) laser.enabled = false;
        if (trazador != null) trazador.enabled = false;
        if (fogonazo != null) fogonazo.SetActive(false);
    }

    private static Transform Buscar(Transform raiz, string nome)
    {
        if (string.IsNullOrEmpty(nome)) return null;
        foreach (Transform t in raiz.GetComponentsInChildren<Transform>(true))
            if (t.name == nome) return t;
        return null;
    }

    private Vector3 PuntoBoca => boca != null ? boca.position : transform.position + Vector3.up * 1.25f + transform.forward * 0.5f;
    private Vector3 PuntoCabeza => cabeza != null ? cabeza.position : transform.position + Vector3.up * 1.65f;

    // ---- Animator ou poses provisionais
    private bool Anim(string nome)
    {
        if (forzarPosesProvisionais || animator == null || animator.runtimeAnimatorController == null || string.IsNullOrEmpty(nome)) return false;
        if (triggers.Contains(nome)) { animator.SetTrigger(nome); return true; }
        int h = Animator.StringToHash(nome);
        if (animator.HasState(0, h)) { animator.CrossFadeInFixedTime(h, 0.15f, 0); return true; }
        return false;
    }

    private bool usaAnimDormir;

    private void Cambiar(Estado e)
    {
        EstadoActual = e;
        t = 0f;
        switch (e)
        {
            case Estado.Agardando:
            case Estado.Reclamando: Anim(animIdle); break;
            case Estado.Apuntando: Anim(animApuntar); break;
            case Estado.Disparando: Anim(animDisparar); break;
            case Estado.Durmindo: usaAnimDormir = Anim(animDormir); break;
        }
    }

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        bool xogando = xogo == null || xogo.Xogando;
        float dt = xogando ? Time.deltaTime : 0f;
        BrazoXeringas brazo = xogo != null ? xogo.brazo : null;

        if (EstadoActual == Estado.Durmindo)
        {
            if (tCaer >= 0f && !usaAnimDormir)
            {
                tCaer += dt;
                float k = Mathf.Clamp01(tCaer / tempoCaer);
                k = 1f - (1f - k) * (1f - k) * (1f - k);
                hueco.localRotation = rotHueco * Quaternion.Euler(-anguloDurmir * k, 0f, 0f);
                if (brazoArma != null) brazoArma.localRotation = rotBrazoArma;
            }
            ApagarEfectos();
            return;
        }
        if (brazo == null || dt <= 0f) { ApagarEfectos(); return; }
        if (tEntrada >= 0f)
        {
            tEntrada += dt;
            float k = Mathf.Clamp01(tEntrada / duracionEntrada);
            PoseEntrada(k);
            if (k >= 1f) { tEntrada = -1f; hueco.localPosition = Vector3.forward * 0.2f; SonsXeringas.Tocar(SomXer.Pasos, transform.position, 0.6f); SonsXeringas.RonquidoParar(); }
            ApagarEfectos();
            return;
        }

        // mira ao xogador
        Vector3 aoXogador = brazo.transform.position - transform.position;
        aoXogador.y = 0f;
        if (aoXogador.sqrMagnitude > 0.01f)
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(aoXogador), 1f - Mathf.Exp(-6f * dt));

        float distZ = transform.position.z - brazo.Z;
        Vector3 branco = brazo.transform.position + Vector3.up * 0.6f;
        t += dt;
        switch (EstadoActual)
        {
            case Estado.Agardando:
                if (distZ < distanciaActivacion) Cambiar(Estado.Reclamando);
                break;
            case Estado.Reclamando:
                if (t > tempoReclamo) { obxectivo = branco; Cambiar(Estado.Apuntando); }
                break;
            case Estado.Apuntando:
                obxectivo = Vector3.Lerp(obxectivo, branco, 1f - Mathf.Exp(-seguimentoApuntado * dt));
                if (t > tempoApuntar) Cambiar(Estado.Aviso);
                break;
            case Estado.Aviso:
                if (t > tempoAviso) { Disparar(brazo); Cambiar(Estado.Disparando); }
                break;
            case Estado.Disparando:
                if (t > pausaEntreDisparos) { obxectivo = branco; Cambiar(distZ < distanciaActivacion ? Estado.Apuntando : Estado.Agardando); }
                break;
        }
        PoseEEfectos();
    }

    private void PoseEEfectos()
    {
        bool apunta = EstadoActual == Estado.Apuntando || EstadoActual == Estado.Aviso || (EstadoActual == Estado.Disparando && t < 0.3f);
        if (brazoArma != null && (animator == null || forzarPosesProvisionais || !animator.enabled))
        {
            // pose provisional: brazo da pistola estirado cara ao xogador; ao disparar, retroceso
            float ret = EstadoActual == Estado.Disparando ? Mathf.Max(0f, 1f - t / 0.15f) * 18f : 0f;
            Quaternion obx = apunta ? Quaternion.Euler(-80f - ret, 0f, 0f) : Quaternion.Euler(-10f, 0f, 0f);
            brazoArma.localRotation = Quaternion.Slerp(brazoArma.localRotation, obx * rotBrazoArma, 1f - Mathf.Exp(-14f * Time.deltaTime));
        }
        if (laser != null)
        {
            bool ver = EstadoActual == Estado.Apuntando || (EstadoActual == Estado.Aviso && Mathf.Repeat(t, 0.1f) < 0.05f);
            laser.enabled = ver;
            if (ver)
            {
                laser.SetPosition(0, PuntoBoca);
                laser.SetPosition(1, obxectivo);
                float w = EstadoActual == Estado.Aviso ? 0.035f : 0.012f;
                laser.widthMultiplier = w;
            }
        }
        if (fogonazo != null)
        {
            bool ver = (EstadoActual == Estado.Aviso && Mathf.Repeat(t, 0.1f) < 0.05f) || (EstadoActual == Estado.Disparando && t < 0.07f);
            fogonazo.SetActive(ver);
            if (ver) { fogonazo.transform.position = PuntoBoca; fogonazo.transform.localScale = Vector3.one * (EstadoActual == Estado.Disparando ? 0.22f : 0.09f); }
        }
        if (trazador != null)
        {
            bool ver = EstadoActual == Estado.Disparando && t < 0.08f;
            trazador.enabled = ver;
        }
        ActualizarBocadillo();
    }

    private void ApagarEfectos()
    {
        if (laser != null) laser.enabled = false;
        if (trazador != null) trazador.enabled = false;
        if (fogonazo != null) fogonazo.SetActive(false);
        ActualizarBocadillo();
    }

    private void Disparar(BrazoXeringas brazo)
    {
        Disparos++;
        SonsXeringas.Tocar(SomXer.Disparo, PuntoBoca);
        bool impacto = Mathf.Abs(brazo.X - obxectivo.x) < toleranciaImpacto;
        Vector3 fin = impacto ? brazo.transform.position + Vector3.up * 0.6f : obxectivo + (obxectivo - PuntoBoca).normalized * 6f;
        if (trazador != null)
        {
            trazador.SetPosition(0, PuntoBoca);
            trazador.SetPosition(1, fin);
        }
        if (impacto && XogoXeringas.Instance != null) XogoXeringas.Instance.RecibirDisparo(this);
    }

    private void ActualizarBocadillo()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        HUDXeringas hud = xogo != null ? xogo.hud : null;
        if (hud == null) return;
        bool reclama = EstadoActual != Estado.Agardando && EstadoActual != Estado.Durmindo;
        bool dorme = EstadoActual == Estado.Durmindo && tCaer > tempoCaer;
        bool ver = (reclama || dorme) && xogo.Xogando;
        if (!ver) { if (bocadillo != null) bocadillo.Mostrar(false); return; }
        if (bocadillo == null) bocadillo = hud.NovoBocadillo();
        if (bocadillo == null) return;
        Vector3 p = dorme ? transform.position + Vector3.up * 0.9f : PuntoCabeza + Vector3.up * alturaBocadillo;
        bocadillo.Poñer(dorme ? textoDurmindo : textoReclamo, p, hud);
    }

    // Unha xeringa lanzada que vai de p0 a p1 ¿toca algún camello esperto?
    public static CamelloXeringas Tocado(Vector3 p0, Vector3 p1)
    {
        foreach (CamelloXeringas c in Todos)
        {
            if (c == null || !c.Esperto) continue;
            Vector3 b = c.transform.position;
            for (int i = 0; i <= 4; i++)
            {
                Vector3 p = Vector3.Lerp(p0, p1, i / 4f);
                float dx = p.x - b.x, dz = p.z - b.z;
                if (dx * dx + dz * dz < c.radioCorpo * c.radioCorpo && p.y > b.y - 0.05f && p.y < b.y + c.altoCorpo) return c;
            }
        }
        return null;
    }

    public void Durmir()
    {
        if (!Esperto) return;
        tCaer = 0f;
        Cambiar(Estado.Durmindo);
        SonsXeringas.RonquidoIniciar();
        if (XogoXeringas.Instance != null) XogoXeringas.Instance.CamelloDurmido(this);
    }

    private void OnDrawGizmosSelected()
    {
        Gizmos.color = Color.red;
        Gizmos.DrawWireSphere(transform.position + Vector3.up * altoCorpo * 0.5f, radioCorpo);
        Gizmos.color = new Color(1f, 0.5f, 0f);
        Gizmos.DrawLine(transform.position + new Vector3(-5f, 0.1f, -distanciaBloqueo), transform.position + new Vector3(5f, 0.1f, -distanciaBloqueo));
    }
}

