using UnityEngine;
using System.Collections;
using System.Collections.Generic;

// Xera grupos de ameixas arredor do xogador, só na liña onde o plano do mar
// (TideSimulator, sobe e baixa coa marea) corta o terreo: a area ten que estar
// nunha franxa estreita arredor do nivel actual da auga (de -alturaBaixoAgua a
// +alturaSobreAgua), e só sobre as capas permitidas (area), nunca en rocha nin
// vexetación. Cando a auga se afasta, os grupos desaparecen (AmeixaController)
// e van saíndo outros ao longo da nova liña de auga.
public class GeneradorAlrededorJugador : MonoBehaviour
{
    [Header("Configuración del Jugador")]
    [Tooltip("Tag del objeto jugador")]
    public string playerTag = "Player";

    [Header("Configuración de Generación")]
    [Tooltip("Prefab a generar")]
    public GameObject prefabToSpawn;

    [Tooltip("Intervalo entre generaciones (segundos)")]
    [Range(0.1f, 60f)]
    public float spawnInterval = 5f;

    [Tooltip("Radio mínimo desde el jugador")]
    [Range(1f, 50f)]
    public float minRadius = 5f;

    [Tooltip("Radio máximo desde el jugador")]
    [Range(1f, 100f)]
    public float maxRadius = 15f;

    [Header("Configuración de Terreno")]
    [Tooltip("Nombre de la capa de terreno objetivo")]
    public string targetTextureName = "Sand_TerrainLayer"; // "AmeixasLayer";

    [Tooltip("Capas de terreo onde poden saír ameixas (a de arriba tamén conta). "
        + "As que non estean aquí (Rock, Grass_B, Pebbles...) quedan excluídas")]
    public string[] capasPermitidas = { "Sand_TerrainLayer", "AmeixasLayer" };

    [Tooltip("Peso mínimo (suma das capas permitidas) no punto para xerar")]
    [Range(0.1f, 1f)]
    public float textureThreshold = 0.5f;

    [Header("Orilla")]
    [Tooltip("Só xerar na franxa da orilla (entre a auga e uns metros de area por enriba)")]
    public bool soloNaOrilla = true;

    [Tooltip("Metros de area por enriba da superficie do mar onde aínda saen")]
    [Range(0.05f, 3f)]
    public float alturaSobreAgua = 0.4f;

    [Tooltip("Metros por debaixo da superficie do mar onde aínda poden saír (area mollada)")]
    [Range(0f, 1f)]
    public float alturaBaixoAgua = 0.15f;

    [Tooltip("Marxe extra fóra da franxa antes de que un grupo desapareza (para que non desapareza nada máis saír)")]
    [Range(0f, 1f)]
    public float marxeDesaparecer = 0.1f;

    [Tooltip("Grupos que intenta crear en cada xeración")]
    [Range(1, 10)]
    public int gruposPorXeracion = 3;

    [Tooltip("Altura da auga se na escena non hai TideSimulator")]
    public float alturaAguaSenMarea = 1.97f;

    [Tooltip("Intentos por xeración para atopar un punto válido")]
    [Range(10, 1000)]
    public int intentosMaximos = 300;

    [Tooltip("Profundidad bajo la superficie")]
    [Range(0.01f, 1f)]
    public float spawnDepth = 0.1f;

    private const string NameObject = "AmeixasColection";
    private const string GeneratePath = "Generate";
    private Terrain terrain;
    private TerrainData terrainData;
    private readonly List<int> indicesPermitidos = new List<int>();
    private GameObject player;
    private Coroutine spawningCoroutine;

    private void Start()
    {
        player = GameObject.FindGameObjectWithTag(playerTag);
        if (player == null)
        {
            Debug.LogError($"No se encontró objeto con tag '{playerTag}'");
            return;
        }

        terrain = Terrain.activeTerrain;
        if (terrain == null)
        {
            Debug.LogError("No se encontró terreno activo!");
            return;
        }

        terrainData = terrain.terrainData;
        FindTargetTextureIndex();

        spawningCoroutine = StartCoroutine(SpawnObjectsContinuously());
    }

    private void OnDisable()
    {
        if (spawningCoroutine != null)
        {
            StopCoroutine(spawningCoroutine);
        }
    }

    private void FindTargetTextureIndex()
    {
        indicesPermitidos.Clear();
        TerrainLayer[] capas = terrainData.terrainLayers;
        for (int i = 0; i < capas.Length; i++)
        {
            if (capas[i] == null) continue;
            string nome = capas[i].name;
            bool permitida = nome == targetTextureName;
            if (capasPermitidas != null)
            {
                foreach (string c in capasPermitidas)
                {
                    if (c == nome) permitida = true;
                }
            }
            if (permitida)
            {
                indicesPermitidos.Add(i);
            }
        }

        if (indicesPermitidos.Count == 0)
        {
            Debug.LogError($"Ningunha capa de terreno permitida para ameixas ('{targetTextureName}', {string.Join(", ", capasPermitidas ?? new string[0])})");
        }
    }

    // Altura actual da superficie do mar
    public float AlturaAgua()
    {
        return TideSimulator.TryGetAlturaAgua(out float altura) ? altura : alturaAguaSenMarea;
    }

    // Altura do plano visible do mar na vertical do punto (o plano está inclinado)
    public float AlturaAguaEn(Vector3 punto)
    {
        return TideSimulator.TryGetAlturaAguaEn(punto, out float altura) ? altura : alturaAguaSenMarea;
    }

    // A area está na franxa da orilla: entre (auga - alturaBaixoAgua) e (auga + alturaSobreAgua)
    public bool EnOrilla(float alturaTerreo)
    {
        return EnOrilla(alturaTerreo, AlturaAgua());
    }

    public bool EnOrilla(float alturaTerreo, float agua)
    {
        if (!soloNaOrilla) return true;
        return alturaTerreo >= agua - alturaBaixoAgua && alturaTerreo <= agua + alturaSobreAgua;
    }

    private IEnumerator SpawnObjectsContinuously()
    {
        while (true)
        {
            yield return new WaitForSeconds(spawnInterval);

            if (player == null || prefabToSpawn == null) continue;

            for (int i = 0; i < Mathf.Max(1, gruposPorXeracion); i++)
            {
                TrySpawnObjectAroundPlayer();
            }
        }
    }

    private void TrySpawnObjectAroundPlayer()
    {
        Vector3 playerPos = player.transform.position;
        int attempts = 0;
        int maxAttempts = Mathf.Max(1, intentosMaximos); // Para evitar bucles infinitos

        while (attempts < maxAttempts)
        {
            attempts++;

            // Calcular posición aleatoria en círculo alrededor del jugador
            Vector2 randomCircle = Random.insideUnitCircle.normalized * Random.Range(minRadius, maxRadius);
            Vector3 spawnPos = new Vector3(
                playerPos.x + randomCircle.x,
                0,
                playerPos.z + randomCircle.y);

            // Dentro do terreo, na orilla e sobre area
            if (!DentroDoTerreo(spawnPos)) continue;
            float alturaTerreo = terrain.SampleHeight(spawnPos) + terrain.transform.position.y;
            if (!EnOrilla(alturaTerreo, AlturaAguaEn(spawnPos))) continue;

            if (IsPositionOnTargetTexture(spawnPos))
            {
                GameObject generateParent = GameObject.Find(GeneratePath);
                if (generateParent == null)
                {
                    generateParent = new GameObject(GeneratePath);
                }

                GameObject parentObject = GameObject.Find(NameObject);
                if (parentObject == null)
                {
                    parentObject = new GameObject(NameObject);
                    parentObject.transform.parent = generateParent.transform;
                }

                // O AmeixaController pousa a esfera na area (medio enterrada) e a fai seguir o terreo
                float surfaceHeight = alturaTerreo;
                Vector3 finalPos = new Vector3(
                    spawnPos.x,
                    surfaceHeight - spawnDepth,
                    spawnPos.z);

                GameObject newObject = Instantiate(prefabToSpawn, finalPos, Quaternion.identity);
                newObject.transform.parent = parentObject.transform;
                AmeixaController grupo = newObject.GetComponent<AmeixaController>();
                if (grupo != null)
                {
                    grupo.desaparecerForaDaOrilla = soloNaOrilla;
                    grupo.maxSobreAgua = alturaSobreAgua + marxeDesaparecer;
                    grupo.maxBaixoAgua = alturaBaixoAgua + marxeDesaparecer;
                }
                break; // Objeto generado, salir del bucle
            }
        }
    }

    private bool DentroDoTerreo(Vector3 worldPos)
    {
        Vector3 local = worldPos - terrain.transform.position;
        return local.x >= 0f && local.z >= 0f && local.x < terrainData.size.x && local.z < terrainData.size.z;
    }

    private bool IsPositionOnTargetTexture(Vector3 worldPos)
    {
        if (indicesPermitidos.Count == 0) return false; // sen capa de area non se xera

        Vector3 terrainLocalPos = worldPos - terrain.transform.position;
        Vector2 normalizedPos = new Vector2(
            terrainLocalPos.x / terrainData.size.x,
            terrainLocalPos.z / terrainData.size.z);

        float[,,] alphamap = terrainData.GetAlphamaps(
            (int)(normalizedPos.x * terrainData.alphamapWidth),
            (int)(normalizedPos.y * terrainData.alphamapHeight),
            1, 1);

        float peso = 0f;
        foreach (int i in indicesPermitidos)
        {
            peso += alphamap[0, 0, i];
        }
        return peso >= textureThreshold;
    }
}