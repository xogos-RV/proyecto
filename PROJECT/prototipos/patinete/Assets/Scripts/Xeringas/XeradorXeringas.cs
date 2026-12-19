using System.Collections.Generic;
using UnityEngine;

// Fai caer xeringas sen parar desde enriba. O groso nace na X actual do brazo (cunha pequena
// dispersión): se o xogador non se move, pícano. Algunhas caen en X aleatorias da zona visible.
// A dificultade (cadencia e velocidade) sobe co tempo segundo "curvaDificultade" (0 = inicio, 1 = fin).
public class XeradorXeringas : MonoBehaviour
{
    [Header("Referencias")]
    public Xeringa prefab;
    public Transform contedor;
    public Camera camara;
    public BrazoXeringas brazo;

    [Header("Cadencia (segundos entre xeringas)")]
    public float intervaloInicial = 0.95f;
    public float intervaloFinal = 0.32f;
    [Tooltip("Variación aleatoria do intervalo (fracción)")]
    [Range(0f, 0.9f)] public float variacionIntervalo = 0.35f;
    [Header("Arranque suave")]
    [Tooltip("Multiplicador do intervalo ao empezar a partida (2 = a metade de cadencia)")]
    [Min(1f)] public float factorInicio = 4f;
    [Tooltip("Segundos de partida (TempoXogo) ata chegar á cadencia normal")]
    [Min(0f)] public float tempoRampa = 60f;
    [Tooltip("Probabilidade de soltar dúas xeringas á vez (ao final; ao inicio é 0)")]
    [Range(0f, 1f)] public float probabilidadeDobreFinal = 0.3f;

    [Header("Caída")]
    [Tooltip("Velocidade inicial de caída (m/s) ao comezo da partida")]
    public float velocidadeInicial = 2.0f;
    [Tooltip("Velocidade inicial de caída (m/s) ao final da partida")]
    public float velocidadeFinal = 4.2f;
    [Tooltip("Aceleración durante a caída (m/s²)")]
    public float gravidade = 1.2f;
    [Tooltip("Inclinación aleatoria máxima (graos)")]
    public float inclinacionMax = 12f;

    [Header("Dificultade")]
    [Tooltip("Como sobe a dificultade co tempo (X: progreso 0-1, Y: dificultade 0-1)")]
    public AnimationCurve curvaDificultade = AnimationCurve.EaseInOut(0f, 0f, 1f, 1f);

    [Header("Zona")]
    [Tooltip("Altura (mundo) desde a que caen")]
    public float alturaSaida = 3.6f;
    [Tooltip("Por debaixo desta altura desaparecen")]
    public float alturaFin = -0.8f;
    [Tooltip("Marxe respecto dos bordos da pantalla (m)")]
    public float marxeX = 0.35f;
    [Tooltip("Probabilidade de que naza enriba do brazo (o resto, en X aleatoria visible)")]
    [Range(0f, 1f)] public float apuntarAoBrazo = 0.85f;
    [Tooltip("Dispersión aleatoria respecto da X do brazo (m)")]
    public float dispersionBrazo = 0.15f;

    [Tooltip("Dentro da galería (z > zTeito) as xeringas saen por debaixo do teito")]
    public float zTeito = 0.3f;
    public float alturaSaidaDentro = 2.9f;

    private readonly Stack<Xeringa> libres = new Stack<Xeringa>();
    private readonly List<Xeringa> todas = new List<Xeringa>();
    private float espera = 0.6f;
    private bool esperaInicialAxustada;

    // De factorInicio (inicio) a 1 (tras tempoRampa), suave
    public float FactorArranque
    {
        get
        {
            if (tempoRampa <= 0f || factorInicio <= 1f) return 1f;
            XogoXeringas xogo = XogoXeringas.Instance;
            float tt = xogo != null ? xogo.TempoXogo : 0f;
            return Mathf.Lerp(factorInicio, 1f, Mathf.SmoothStep(0f, 1f, Mathf.Clamp01(tt / tempoRampa)));
        }
    }

    public float Dificultade
    {
        get
        {
            XogoXeringas xogo = XogoXeringas.Instance;
            float p = xogo != null ? xogo.Progreso : 0f;
            return Mathf.Clamp01(curvaDificultade.Evaluate(p));
        }
    }

    private void Update()
    {
        XogoXeringas xogo = XogoXeringas.Instance;
        if (xogo != null && !xogo.Xogando) return;
        float fa = FactorArranque;
        if (!esperaInicialAxustada) { esperaInicialAxustada = true; espera *= fa; }

        espera -= Time.deltaTime;
        if (espera > 0f) return;

        float d = Dificultade;
        Lanzar(d);
        if (RNGXeringas.Value < probabilidadeDobreFinal * d / fa) Lanzar(d);

        float intervalo = Mathf.Lerp(intervaloInicial, intervaloFinal, d) * fa;
        espera = intervalo * (1f + RNGXeringas.Range(-variacionIntervalo, variacionIntervalo));
    }

    private float PlanoZ => brazo != null ? brazo.transform.position.z : transform.position.z;

    // Medio ancho visible no plano do brazo
    private float MedioAncho()
    {
        if (camara == null) return 2f;
        float dist = Mathf.Abs(PlanoZ - camara.transform.position.z);
        float asp = EntradaXeringas.Aspecto > 0f ? EntradaXeringas.Aspecto : camara.aspect; // a repetición usa o aspecto gravado
        return dist * Mathf.Tan(camara.fieldOfView * 0.5f * Mathf.Deg2Rad) * asp;
    }

    public Xeringa Lanzar(float dificultade)
    {
        if (prefab == null) return null;
        float cx = camara != null ? camara.transform.position.x : 0f;
        float m = Mathf.Max(0.2f, MedioAncho() - marxeX);
        float x = RNGXeringas.Range(cx - m, cx + m);
        if (brazo != null && RNGXeringas.Value < apuntarAoBrazo)
        {
            x = brazo.X + RNGXeringas.Range(-dispersionBrazo, dispersionBrazo);
        }
        if (brazo != null) x = Mathf.Clamp(x, -brazo.limiteX - 0.5f, brazo.limiteX + 0.5f);

        Xeringa s = Coller();
        float vel = Mathf.Lerp(velocidadeInicial, velocidadeFinal, dificultade);
        float y = PlanoZ > zTeito ? Mathf.Min(alturaSaida, alturaSaidaDentro) : alturaSaida;
        s.Lanzar(this, new Vector3(x, y, PlanoZ), vel, gravidade, alturaFin, RNGXeringas.Range(-inclinacionMax, inclinacionMax));
        return s;
    }

    // Unha xeringa da pool directamente na man (a seguinte da morea de chutas almacenadas)
    public Xeringa NovaNaMan(BrazoXeringas b)
    {
        if (prefab == null || b == null) return null;
        Xeringa s = Coller();
        Vector3 p = b.puno != null ? b.puno.position : b.transform.position;
        s.Lanzar(this, p, 0f, 0f, alturaFin - 100f, 0f);
        s.Coller(b);
        return s;
    }

    // Para probas: crava unha xeringa directamente no codo
    public void CravarNova(BrazoXeringas b)
    {
        if (prefab == null || b == null) return;
        Xeringa s = Coller();
        s.Lanzar(this, b.transform.position + Vector3.up * 5f, 0f, 0f, alturaFin, 0f);
        s.Cravar(b);
    }

    private Xeringa Coller()
    {
        while (libres.Count > 0)
        {
            Xeringa s = libres.Pop();
            if (s != null) return s;
        }
        Xeringa n = Instantiate(prefab, contedor != null ? contedor : transform);
        n.gameObject.SetActive(false);
        todas.Add(n);
        return n;
    }

    // A xeringa que cae máis preto da man dentro da banda de altura (para coller)
    public Xeringa BuscarParaColler(Vector3 man, float radioX, Vector2 banda)
    {
        Xeringa mellor = null;
        float dMellor = float.MaxValue;
        foreach (Xeringa s in todas)
        {
            if (s == null || s.EstadoActual != Xeringa.Estado.Caendo) continue;
            Vector3 p = s.transform.position;
            float dx = Mathf.Abs(p.x - man.x), dy = p.y - man.y;
            if (dx > radioX || dy < banda.x || dy > banda.y) continue;
            if (dx < dMellor) { dMellor = dx; mellor = s; }
        }
        return mellor;
    }

    // Para probas: unha xeringa que cae xusto enriba da man
    public Xeringa LanzarSobreMan(float alturaSobreMan)
    {
        if (prefab == null || brazo == null || brazo.puno == null) return null;
        Xeringa s = Coller();
        Vector3 m = brazo.puno.position;
        s.Lanzar(this, new Vector3(m.x, m.y + alturaSobreMan, PlanoZ), velocidadeInicial, gravidade, alturaFin, 0f);
        return s;
    }

    // --- Foto do estado (repeticións): espera, RNG e xeringas que caen / voan
    public void FotoEscribir(BufXer w)
    {
        w.WF(espera); w.WI((int)RNGXeringas.estado);
        int posN = w.p; w.WB(0); int n = 0;
        for (int i = 0; i < todas.Count && i < 255; i++)
        {
            Xeringa s = todas[i];
            if (s == null || !s.FotoValida) continue;
            w.WB((byte)i); s.FotoEscribir(w); n++;
        }
        w.b[posN] = (byte)n;
    }

    // devolve a deriva máxima de posición (m); distintas = xeringas co estado distinto
    public float FotoLer(BufXer r, bool aplicar, out int distintas)
    {
        float e = r.RF(); uint st = (uint)r.RI();
        if (aplicar) { espera = e; RNGXeringas.estado = st; }
        int n = r.RB(); float err = 0f; distintas = 0;
        for (int k = 0; k < n; k++)
        {
            int i = r.RB();
            float d = Xeringa.FotoLer(r, i < todas.Count ? todas[i] : null, aplicar);
            if (d < 0f) distintas++; else if (d > err) err = d;
        }
        return err;
    }

    public void Devolver(Xeringa s)
    {
        if (s != null && !libres.Contains(s)) libres.Push(s);
    }
}

