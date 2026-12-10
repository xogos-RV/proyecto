using UnityEngine;

// Grupo de ameixas enterrado na area (cada esfera amarela é un grupo, non unha ameixa).
// Simula o traballo da mariscadora a pé: só se sacan ameixas mentres o personaxe
// está agachado escarbando (acción escarbar) e tocando o grupo, co corpo ou coa
// ferramenta (SandDigger, como o sacho ou o angazo). De pé ao lado non se recolle.
// Cada grupo ten o seu propio ritmo, asignado ao crearse: a maioría son lentos e
// poucos chegan ao máximo de 5 ameixas/s (75 g/s). O grupo afúndese na area a
// medida que se esgota, como o burato que se vai abrindo co sacho.
// Cando queda baleiro remata de afundirse e desaparece.
// A esfera vai sempre posada / medio enterrada na altura real do terreo: se o
// SandDigger rebaixa a area debaixo dela, baixa con ela (Y = terreo + alturaSobreTerreo
// - o afundimento propio da recollida).
// Só vive na orilla: se a marea se afasta (a area queda por riba da franxa) ou a
// cobre de máis, afúndese, desaparece e destrúese sen dar ameixas.
[RequireComponent(typeof(Rigidbody))]
[RequireComponent(typeof(AudioSource))]
public class AmeixaController : MonoBehaviour
{
    [Header("Grupo")]
    [Tooltip("Ameixas mínimas no grupo (1 ameixa ≈ 15 g)")]
    [Min(1)] public int minAmeixasGrupo = 10;
    [Tooltip("Ameixas máximas no grupo")]
    [Min(1)] public int maxAmeixasGrupo = 30;

    [Header("Ritmo de recollida (ameixas/s, 1 ameixa = 15 g)")]
    [Tooltip("Ritmo mínimo dun grupo")]
    [Min(0.05f)] public float minAmeixasPorSegundo = 0.5f;
    [Tooltip("Ritmo máximo dun grupo (5/s = 0,075 kg/s). Sae rara vez")]
    [Min(0.05f)] public float maxAmeixasPorSegundo = 5f;
    [Tooltip("Sesgo cara a ritmos baixos: ritmo = min + (max - min) * random^potencia. "
        + "Con 3: mediana ≈ 1,1/s, media ≈ 1,6/s, só un 4 % pasa de 4,5/s")]
    [Min(1f)] public float potenciaRitmo = 3f;
    [Tooltip("Ritmo deste grupo, asignado ao crearse (só lectura en xogo)")]
    public float ameixasPorSegundo;

    [Header("Contacto")]
    [Tooltip("Distancia horizontal desde o centro do grupo á que o corpo do xogador o toca (raio da cápsula + raio da bola)")]
    [Min(0.05f)] public float radioContacto = 0.45f;
    [Tooltip("Diferenza máxima de altura entre os pés do xogador e o grupo para contar como contacto")]
    [Min(0.05f)] public float alturaContacto = 0.5f;

    [Header("Terreo")]
    [Tooltip("Altura do centro da esfera sobre a area. 0 = medio enterrada; "
        + "o raio da esfera (≈0,15) = posada enriba; negativo = máis enterrada")]
    public float alturaSobreTerreo = 0f;

    [Header("Orilla")]
    [Tooltip("Desaparece cando a liña da auga se afasta del")]
    public bool desaparecerForaDaOrilla = true;
    [Tooltip("Metros de area por riba da auga a partir dos que desaparece (o xerador pono á súa franxa + marxe)")]
    [Min(0f)] public float maxSobreAgua = 0.5f;
    [Tooltip("Metros baixo a auga a partir dos que desaparece")]
    [Min(0f)] public float maxBaixoAgua = 0.25f;
    [Tooltip("Segundos que tarda en afundirse e desaparecer cando se afasta a auga")]
    [Min(0.05f)] public float duracionDesaparecer = 1.2f;

    [Header("Afundimento")]
    [Tooltip("Metros que baixa a esfera desde chea ata baleira")]
    [Min(0f)] public float afundimentoMaximo = 0.12f;
    [Tooltip("Velocidade coa que a esfera segue o afundimento da recollida (m/s)")]
    [Min(0.01f)] public float velocidadeAfundimento = 0.3f;
    [Tooltip("Velocidade coa que a esfera segue a area cando se escarba debaixo (m/s)")]
    [Min(0.01f)] public float velocidadeTerreo = 2f;
    [Tooltip("Metros extra que baixa ao esgotarse, antes de desaparecer")]
    [Min(0f)] public float afundimentoFinal = 0.3f;
    [Tooltip("Segundos que tarda en desaparecer baixo a area ao esgotarse")]
    [Min(0.05f)] public float duracionFinal = 0.6f;

    [Header("Son")]
    [Tooltip("Segundos mínimos entre sons de recollida")]
    [Min(0.05f)] public float intervaloSon = 0.4f;

    // Contacto: tempo que se considera que segue o contacto sen novo aviso
    private const float ContactoMargen = 0.12f;
    // Escarbar avisa cada SandDigger.digRate (0,2 s): marxe algo maior
    private const float EscarbadoMargen = 0.35f;

    // Grupos activos, para que a ferramenta de escarbar os atope sen buscar na escena
    private static readonly System.Collections.Generic.List<AmeixaController> activos =
        new System.Collections.Generic.List<AmeixaController>();
    private static Transform xogador;
    private static Collider colliderXogador;
    private static PlayerControllerPlaya controladorXogador;
    private static Terrain terreo;

    public int AmeixasIniciais { get; private set; }
    public int AmeixasRestantes { get; private set; }
    // Tocando o grupo co corpo ou coa ferramenta (sen mirar se escarba)
    public bool EnContacto => Time.time - ultimoContacto <= ContactoMargen
        || Time.time - ultimoEscarbado <= EscarbadoMargen;
    // Só se recolle tocando o grupo E agachado escarbando
    public bool Recollendo => EnContacto && XogadorEscarbando();

    private AudioSource audioSource;
    private AudioClip collectSound;
    private SphereCollider sphereCollider;
    private Collider triggerCollider;
    // Punto da area onde está o grupo (altura actual do terreo + alturaSobreTerreo)
    private Vector3 posicionBase;
    private Vector3 centroColliderInicial;
    private float ultimoContacto = float.NegativeInfinity;
    private float ultimoEscarbado = float.NegativeInfinity;
    private float acumulado;
    private float ultimoSon = float.NegativeInfinity;
    private bool esgotado;
    private float tempoEsgotado;
    private float yAoEsgotar;
    private bool desaparecendo;
    private float alturaTerreoOrixinal = float.NaN;
    private Vector3 escalaInicial;

    private void Awake()
    {
        int max = Mathf.Max(minAmeixasGrupo, maxAmeixasGrupo);
        AmeixasIniciais = Random.Range(minAmeixasGrupo, max + 1);
        AmeixasRestantes = AmeixasIniciais;

        // Ritmo propio do grupo, sesgado a valores baixos (o máximo sae rara vez)
        float min = Mathf.Min(minAmeixasPorSegundo, maxAmeixasPorSegundo);
        float maxRitmo = Mathf.Max(minAmeixasPorSegundo, maxAmeixasPorSegundo);
        ameixasPorSegundo = min + (maxRitmo - min) * Mathf.Pow(Random.value, potenciaRitmo);

        sphereCollider = GetComponent<SphereCollider>();
        triggerCollider = GetComponent<Collider>();
    }

    private void Start()
    {
        audioSource = GetComponent<AudioSource>();
        if (audioSource == null)
        {
            Debug.LogError("AudioSource no encontrado!");
        }

        collectSound = Resources.Load<AudioClip>("Audio/FX/Coins");
        if (collectSound == null)
        {
            Debug.LogError("No se encontró el audio en Resources/Audio/FX/Coins");
        }

        if (sphereCollider != null)
        {
            centroColliderInicial = sphereCollider.center;
        }

        // Pousa a esfera na area desde o primeiro fotograma
        ActualizarBase();
        // Altura da praia aquí (sen o burato que se abra ao escarbar), para mirar a marea
        alturaTerreoOrixinal = posicionBase.y - alturaSobreTerreo;
        escalaInicial = transform.localScale;
        Vector3 inicio = transform.position;
        inicio.y = posicionBase.y;
        transform.position = inicio;
        ManterColliderNoSitio();

        if (GameManager.Instance != null)
        {
            GameManager.Instance.RegisterAmeixa(AmeixasIniciais);
        }
        else
        {
            Debug.LogWarning("GameManager instance  no encontrada!");
        }
    }

    private void OnEnable()
    {
        activos.Add(this);
    }

    private void OnDisable()
    {
        activos.Remove(this);
    }

    // Terreo baixo o grupo (o da praia instánciase ao cargar a escena)
    private static Terrain TerreoEn(Vector3 punto)
    {
        if (terreo != null && DentroDoTerreo(terreo, punto))
        {
            return terreo;
        }

        terreo = null;
        foreach (Terrain t in Terrain.activeTerrains)
        {
            if (DentroDoTerreo(t, punto))
            {
                terreo = t;
                break;
            }
        }
        return terreo;
    }

    private static bool DentroDoTerreo(Terrain t, Vector3 punto)
    {
        if (t == null || t.terrainData == null)
        {
            return false;
        }
        Vector3 local = punto - t.transform.position;
        Vector3 tam = t.terrainData.size;
        return local.x >= 0f && local.z >= 0f && local.x <= tam.x && local.z <= tam.z;
    }

    // Altura actual da area debaixo do grupo (segue o que rebaixe o SandDigger)
    private void ActualizarBase()
    {
        Vector3 pos = transform.position;
        Terrain t = TerreoEn(pos);
        float y = t != null
            ? t.SampleHeight(pos) + t.transform.position.y + alturaSobreTerreo
            : (posicionBase == Vector3.zero ? pos.y : posicionBase.y);
        posicionBase = new Vector3(pos.x, y, pos.z);
    }

    public Vector3 PosicionBase => posicionBase;

    // SandDigger avisa cando escarba: os grupos baixo a ferramenta cóntanse en contacto
    public static void NotificarEscarbado(Vector3 punto, float radio)
    {
        float radio2 = radio * radio;
        for (int i = 0; i < activos.Count; i++)
        {
            AmeixaController grupo = activos[i];
            Vector3 d = grupo.transform.position - punto;
            d.y = 0f;
            if (d.sqrMagnitude <= radio2)
            {
                grupo.ultimoEscarbado = Time.time;
            }
        }
    }

    private static bool BuscarXogador()
    {
        if (xogador != null)
        {
            return true;
        }

        GameObject go = GameObject.FindGameObjectWithTag("Player");
        if (go == null)
        {
            return false;
        }
        xogador = go.transform;
        colliderXogador = go.GetComponent<Collider>();
        controladorXogador = go.GetComponent<PlayerControllerPlaya>();
        return true;
    }

    // Agachado escarbando: a acción escarbar (drive) está premida. É o mesmo sinal que
    // agacha o personaxe (animación "Escarbando" e cápsula á metade) e abre o burato
    public static bool XogadorEscarbando()
    {
        if (!BuscarXogador() || controladorXogador == null)
        {
            return false;
        }
        return controladorXogador.enabled && controladorXogador.escarbando;
    }

    // O corpo do xogador toca o grupo
    private void ComprobarXogadorEnriba()
    {
        if (!BuscarXogador())
        {
            return;
        }

        Vector3 d = xogador.position - posicionBase;
        d.y = 0f;
        if (d.sqrMagnitude > radioContacto * radioContacto)
        {
            return;
        }

        float pes = colliderXogador != null ? colliderXogador.bounds.min.y : xogador.position.y;
        if (Mathf.Abs(pes - posicionBase.y) <= alturaContacto)
        {
            ultimoContacto = Time.time;
        }
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ultimoContacto = Time.time;
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Player"))
        {
            ultimoContacto = Time.time;
        }
    }

    private void Update()
    {
        ActualizarBase();

        if (esgotado)
        {
            AfundirAoEsgotar();
            return;
        }

        if (ForaDaOrilla())
        {
            Desaparecer();
            return;
        }

        ComprobarXogadorEnriba();
        if (Recollendo)
        {
            Recoller();
        }

        // Altura da area (que pode baixar ao escarbar) menos o afundimento
        // progresivo segundo o que xa se sacou do grupo
        float sacado = 1f - AmeixasRestantes / (float)AmeixasIniciais;
        float yObxectivo = posicionBase.y - afundimentoMaximo * sacado;
        Vector3 pos = transform.position;
        // Se a area baixou máis do que xa afundira, segue o terreo máis rápido
        float velocidade = pos.y - yObxectivo > afundimentoMaximo + 0.01f
            ? Mathf.Max(velocidadeTerreo, velocidadeAfundimento)
            : velocidadeAfundimento;
        pos.y = Mathf.MoveTowards(pos.y, yObxectivo, velocidade * Time.deltaTime);
        transform.position = pos;

        ManterColliderNoSitio();
    }

    private void Recoller()
    {
        GameManager game = GameManager.Instance;
        if (game == null || !game.RecollidaActiva)
        {
            return;
        }

        acumulado += ameixasPorSegundo * Time.deltaTime;
        int cantidade = Mathf.Min((int)acumulado, AmeixasRestantes);
        if (cantidade <= 0)
        {
            return;
        }

        acumulado -= cantidade;
        AmeixasRestantes -= cantidade;
        game.CollectAmeixa(cantidade);
        TocarSon();

        if (AmeixasRestantes <= 0)
        {
            Esgotar();
        }
    }

    // A esfera baixa pero a zona de contacto queda á altura da area,
    // para que se poida seguir sacando do mesmo sitio
    private void ManterColliderNoSitio()
    {
        if (sphereCollider == null)
        {
            return;
        }

        Vector3 baixada = posicionBase - transform.position;
        sphereCollider.center = centroColliderInicial + transform.InverseTransformVector(baixada);
    }

    private void TocarSon()
    {
        if (collectSound == null || audioSource == null)
        {
            return;
        }

        if (Time.time - ultimoSon < intervaloSon)
        {
            return;
        }

        ultimoSon = Time.time;
        audioSource.PlayOneShot(collectSound);
    }

    // A liña da auga afastouse: a area quedou seca de máis ou moi cuberta
    private bool ForaDaOrilla()
    {
        if (!desaparecerForaDaOrilla || float.IsNaN(alturaTerreoOrixinal)
            || !TideSimulator.TryGetAlturaAguaEn(transform.position, out float agua))
        {
            return false;
        }
        return alturaTerreoOrixinal > agua + maxSobreAgua || alturaTerreoOrixinal < agua - maxBaixoAgua;
    }

    // Afúndese e desvanécese sen dar ameixas
    private void Desaparecer()
    {
        desaparecendo = true;
        Esgotar();
    }

    private void Esgotar()
    {
        esgotado = true;
        tempoEsgotado = 0f;
        yAoEsgotar = transform.position.y - posicionBase.y;
        if (triggerCollider != null)
        {
            triggerCollider.enabled = false;
        }
    }

    private void AfundirAoEsgotar()
    {
        tempoEsgotado += Time.deltaTime;
        float t = Mathf.Clamp01(tempoEsgotado / (desaparecendo ? duracionDesaparecer : duracionFinal));
        if (desaparecendo)
        {
            transform.localScale = escalaInicial * (1f - 0.7f * t);
        }
        // Relativo á area actual, por se se segue escarbando mentres desaparece
        float yFinal = -afundimentoMaximo - afundimentoFinal;
        Vector3 pos = transform.position;
        pos.y = posicionBase.y + Mathf.Lerp(yAoEsgotar, yFinal, t * t);
        transform.position = pos;

        if (t >= 1f)
        {
            // Agarda a que remate o son antes de destruír
            float espera = !desaparecendo && collectSound != null ? Mathf.Max(0f, collectSound.length - duracionFinal) : 0f;
            Renderer render = GetComponent<Renderer>();
            if (render != null)
            {
                render.enabled = false;
            }
            enabled = false;
            Destroy(gameObject, espera);
        }
    }
}
