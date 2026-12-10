using UnityEngine;
using TMPro;

// Estado da praia: ameixas recollidas (en kg) e obxectivo para pasar ao reparto.
// As ameixas recollidas son persistentes (ProgressService): cárganse ao empezar
// e gárdanse mentres cambian, ao cruzar o portal e ao volver ao menú.
public class GameManager : MonoBehaviour
{
    public static GameManager Instance { get; private set; }

    public const float KgPorAmeixa = ProgressService.KgPerClam;

    [Header("Obxectivo")]
    [Tooltip("Kg mínimos de ameixas para poder pasar ao reparto")]
    public float kgObjetivo = ProgressService.KgObjetivoPlaya;

    [Header("Game Stats")]
    [Tooltip("Ameixas que había nos grupos xerados nesta partida")]
    public int totalAmeixas = 0;
    [Tooltip("Ameixas recollidas en total (gardadas entre partidas)")]
    public int collectedAmeixas = 0;

    [Header("Gardado")]
    [Tooltip("Segundos mínimos entre gardados mentres se recolle")]
    public float autosaveInterval = 2f;

    public TMP_Text statsText;

    public float CollectedKg => collectedAmeixas * KgPorAmeixa;
    public float KgRestantes => Mathf.Max(0f, kgObjetivo - CollectedKg);
    public bool ObjetivoCumplido => CollectedKg + 0.0001f >= kgObjetivo;

    // Despois de morrer xa non se recolle
    public bool RecollidaActiva { get; private set; } = true;

    private void Awake()
    {
        if (Instance == null)
        {
            Instance = this;
        }
        else
        {
            Destroy(gameObject);
            return;
        }

        collectedAmeixas = ProgressService.CollectedClams;

        // "0,000 kg" non colle na caixa do marcador pensada para unidades: sen saltos de liña
        if (statsText != null)
        {
            statsText.textWrappingMode = TextWrappingModes.NoWrap;
        }
    }

    private void OnEnable()
    {
        PlayerControllerPlaya.PlayerDied += OnPlayerDied;
    }

    private void OnDisable()
    {
        PlayerControllerPlaya.PlayerDied -= OnPlayerDied;
    }

    private void OnDestroy()
    {
        if (Instance == this)
        {
            ProgressService.SaveIfDirty(0f);
            Instance = null;
        }
    }

    private void OnPlayerDied()
    {
        RecollidaActiva = false;
        ProgressService.SaveIfDirty(0f);
    }

    void Update()
    {
        if (statsText != null)
        {
            statsText.text = FormatKg(CollectedKg);
        }

        ProgressService.SaveIfDirty(autosaveInterval);
    }

    public static string FormatKg(float kg)
    {
        return ProgressService.FormatKg(kg);
    }

    // Un grupo novo na area con "amount" ameixas
    public void RegisterAmeixa(int amount = 1)
    {
        totalAmeixas += amount;
    }

    public void CollectAmeixa(int amount = 1)
    {
        if (amount <= 0 || !RecollidaActiva)
        {
            return;
        }

        bool antes = ObjetivoCumplido;
        collectedAmeixas += amount;
        ProgressService.AddClams(amount);

        if (!antes && ObjetivoCumplido)
        {
            Debug.Log($"Obxectivo da praia cumprido: {FormatKg(CollectedKg)}. O portal xa leva ao reparto.");
        }
    }

    // Despois de mover ameixas ao saco ou de recuperalas: o marcador volve ler o gardado
    public void SincronizarCoProgreso()
    {
        collectedAmeixas = ProgressService.CollectedClams;
    }

    public void DestroyAmeixa()
    {
        if (collectedAmeixas <= 0)
        {
            return;
        }

        collectedAmeixas--;
        ProgressService.AddClams(-1);
    }
}
