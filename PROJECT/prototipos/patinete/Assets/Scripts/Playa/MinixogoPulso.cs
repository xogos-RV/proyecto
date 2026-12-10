using System.Collections;
using UnityEngine;
using UnityEngine.UI;

// Minixogo de pulso coa navalla para romper o saco (a lóxica común está en MinixogoPulsoBase).
// Se a barra chega ao máximo córtase: destello vermello, gota de sangue, a navalla treme,
// xesto de dor; a barra volve a 0 e hai que empezar de novo.
public class MinixogoPulso : MinixogoPulsoBase
{
    [Header("Navalla (animación de corte)")]
    [Tooltip("Ángulo de repouso da navalla (graos; negativo = a punta mira cara abaixo)")]
    public float anguloNavalla = -12f;
    [Tooltip("Desprazamento longitudinal (ao longo da folla, como serrar) por pulsación, en píxeles")]
    public float amplitudeLongitudinal = 55f;
    [Tooltip("Desprazamento lateral (esquerda-dereita) por pulsación, en píxeles")]
    public float amplitudeLateral = 30f;
    [Tooltip("Xiro por pulsación (graos)")]
    public float amplitudeXiro = 6f;
    [Tooltip("Multiplicador das amplitudes cando a barra chega ao máximo (preto da zona de perigo)")]
    [Range(1f, 4f)] public float amplitudePerigoX = 2.2f;
    [Tooltip("Tallo brusco ao cortarse: avance ao longo da folla (píxeles)")]
    public float tajoLonxitude = 200f;
    [Tooltip("Tallo brusco ao cortarse: desprazamento lateral (píxeles)")]
    public float tajoLateral = 95f;
    [Tooltip("Tallo brusco ao cortarse: xiro (graos)")]
    public float tajoXiro = -26f;

    private Image navalla;
    private RectTransform rectNavalla;
    private static readonly Vector2 PosNavalla = new Vector2(-105f, -8f);
    private static readonly Vector2 TamNavalla = new Vector2(580f, 114f);
    private float sentidoSerrar = 1f;
    private float proximoTajo;

    protected override string NomeCanvas => "CanvasMinixogoSaco";
    protected override string TextoTitulo => "ROMPE O SACO";
    protected override string TextoAxuda => "A / RETROCESO: PULSAR      B / ESC: SAIR";
    protected override string TextoFallo => "TE CORTASTE";
    protected override string TextoExito => "SACO ROTO";
    protected override Color CorTitulo => new Color(0.88f, 0.62f, 0.22f, 1f);
    protected override Color CorContornoTitulo => new Color(40f / 255f, 20f / 255f, 5f / 255f, 1f);
    protected override Color CorTextoFallo => new Color(0.9f, 0.08f, 0.05f, 1f);
    protected override Color CorTextoExito => new Color(0.95f, 0.75f, 0.25f, 1f);
    protected override Color CorDestelloFallo => new Color(0.8f, 0f, 0f, 1f);

    protected override void CrearVisual(RectTransform panel, Vector2 centro)
    {
        // Navalla (a do menú, sen o rapaz): Resources/Images/navalla
        Sprite spNavalla = Resources.Load<Sprite>("Images/navalla");
        if (spNavalla == null) spNavalla = Resources.Load<Sprite>("Images/arrow");
        navalla = UIPraia.CrearImaxe(panel, "Navalla", spNavalla, Color.white, centro, PosNavalla, TamNavalla);
        navalla.preserveAspect = true;
        rectNavalla = navalla.rectTransform;
        rectNavalla.localRotation = Quaternion.Euler(0f, 0f, anguloNavalla);
    }

    protected override void AoReiniciar()
    {
        sentidoSerrar = 1f;
        // gotas que quedasen dunha vez anterior
        foreach (Transform fillo in rectNavalla.parent)
        {
            if (fillo.name == "Gota") Destroy(fillo.gameObject);
        }
    }

    // Cada pulsación é un tallo curto: avanza/recúa ao longo da folla (serrar, alternando o sentido)
    // e vai dun lado a outro; preto do máximo da barra o movemento é máis amplo.
    protected override void AoPulsar()
    {
        float frac = Mathf.Clamp01(valor / maximo);
        float perigo = Mathf.Clamp01((frac - umbralZona) / Mathf.Max(0.01f, 1f - umbralZona));
        float k = Mathf.Lerp(1f, amplitudePerigoX, perigo);
        sentidoSerrar = -sentidoSerrar;
        lon += sentidoSerrar * amplitudeLongitudinal * k;
        lat += -sentidoSerrar * amplitudeLateral * k;
        xiro += sentidoSerrar * amplitudeXiro * k;
    }

    // Tallo brusco ao cortarse
    protected override void AoFallar()
    {
        lon += tajoLonxitude;
        lat += tajoLateral * (Random.value < 0.5f ? -1f : 1f);
        xiro += tajoXiro;
        lonV += 2200f;
        xiroV += tajoXiro * 10f;
        StartCoroutine(Gotas());
    }

    protected override void AoFallarXogador(PlayerControllerPlaya controlador)
    {
        controlador.Dor();
    }

    protected override void AoComezarExito()
    {
        proximoTajo = 0f;
    }

    // dous tallos longos para rematar o saco
    protected override void AnimarExito(float t)
    {
        if (t >= proximoTajo && proximoTajo < 0.4f)
        {
            lon += (proximoTajo == 0f ? 1f : -1f) * tajoLonxitude * 0.8f;
            lat += (proximoTajo == 0f ? -1f : 1f) * tajoLateral * 0.6f;
            xiro += tajoXiro * 0.5f;
            proximoTajo += 0.3f;
        }
    }

    // Unha gota grande e dúas pequenas que caen desde a navalla
    private IEnumerator Gotas()
    {
        Transform pai = rectNavalla.parent;
        Vector2 orixe = rectNavalla.anchoredPosition + (Vector2)(rectNavalla.localRotation * new Vector3(TamNavalla.x * 0.42f, 0f, 0f));
        Image[] gotas = new Image[3];
        Vector2[] vel = { new Vector2(10f, -40f), new Vector2(-60f, 20f), new Vector2(70f, 40f) };
        float[] tam = { 46f, 22f, 18f };
        for (int i = 0; i < gotas.Length; i++)
        {
            gotas[i] = UIPraia.CrearImaxe(pai, "Gota", UIPraia.Gota(), new Color(0.75f, 0f, 0.02f, 1f),
                new Vector2(0.5f, 0.5f), orixe + Random.insideUnitCircle * 8f, new Vector2(tam[i] * 0.7f, tam[i]));
        }
        float t = 0f;
        while (t < 1.4f)
        {
            t += Time.deltaTime;
            for (int i = 0; i < gotas.Length; i++)
            {
                if (gotas[i] == null) continue;
                vel[i] += new Vector2(0f, -520f) * Time.deltaTime;
                gotas[i].rectTransform.anchoredPosition += vel[i] * Time.deltaTime;
                Color c = gotas[i].color;
                c.a = 1f - Mathf.Clamp01((t - 0.8f) / 0.6f);
                gotas[i].color = c;
            }
            yield return null;
        }
        foreach (Image g in gotas) if (g != null) Destroy(g.gameObject);
    }

    protected override void MoverVisual(float dt)
    {
        if (rectNavalla == null) return;
        IntegrarResortes(dt);
        float sacudida = tremor > 0f ? Mathf.Sin(Time.time * 70f) * 10f * tremor : 0f;
        float ang = anguloNavalla + xiro + sacudida;
        Quaternion q = Quaternion.Euler(0f, 0f, ang);
        Vector2 eixo = (Vector2)(Quaternion.Euler(0f, 0f, anguloNavalla) * Vector3.right);
        rectNavalla.localRotation = q;
        rectNavalla.anchoredPosition = PosNavalla + eixo * lon + new Vector2(lat, 0f);
    }

    // A navalla latexa con cada pulsación, treme ao cortarse e vaise poñendo vermella preto do máximo
    protected override void ActualizarVisual(float frac, bool enZona, bool perigo, float parpadeo)
    {
        rectNavalla.localScale = Vector3.one * (1f + 0.06f * pulso);
        float quente = Mathf.Clamp01((frac - finZona) / Mathf.Max(0.01f, 1f - finZona));
        Color corNavalla = Color.Lerp(Color.white, new Color(1f, 0.35f, 0.3f, 1f), Mathf.Max(quente, tremor));
        if (enZona) corNavalla = Color.Lerp(Color.white, new Color(0.8f, 1f, 0.8f, 1f), parpadeo - 0.55f);
        navalla.color = corNavalla;
    }
}
