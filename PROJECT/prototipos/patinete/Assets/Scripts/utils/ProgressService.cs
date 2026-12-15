using System;
using System.Globalization;
using System.IO;
using UnityEngine;

// Progreso persistente da partida: diñeiro e ameixas recollidas.
// Gárdase en JSON en Application.persistentDataPath/progress.json.
[Serializable]
public class GameProgress
{
    public int version = 1;
    public int moneyCents = 0;      // diñeiro en céntimos, para non arrastrar erros de float. Pode ser negativo: débeda ("fiado")
    public int collectedClams = 0;  // ameixas en stock para vender no reparto (o peso sae de aquí)
    // Saco da praia: ao morrer, todo o que levaba o xogador queda aquí ata que rompa o saco
    public int sackClams = 0;
    public int sackMoneyCents = 0;
}

public static class ProgressService
{
    public const string FileName = "progress.json";

    // Unha ameixa pesa uns 15 g
    public const float KgPerClam = 0.015f;

    // Mínimo que hai que levar da praia para poder vender no reparto
    public const float KgObjetivoPlaya = 1f;

    private static GameProgress data;
    private static bool dirty;
    private static float lastSaveTime = float.NegativeInfinity;

    public static event Action Changed;

    public static string FilePath => Path.Combine(Application.persistentDataPath, FileName);

    public static GameProgress Data
    {
        get
        {
            if (data == null)
            {
                Load();
            }
            return data;
        }
    }

    public static int CollectedClams => Data.collectedClams;
    public static float CollectedKg => Data.collectedClams * KgPerClam;
    public static int MoneyCents => Data.moneyCents;
    public static int SackClams => Data.sackClams;
    public static float SackKg => Data.sackClams * KgPerClam;
    public static int SackMoneyCents => Data.sackMoneyCents;
    public static bool SackTenBotin => Data.sackClams > 0 || Data.sackMoneyCents > 0;
    public static bool IsDirty => dirty;
    // Diñeiro negativo: débeda que se arrastra ás partidas novas
    public static bool TenFiado => Data.moneyCents < 0;

    // Sen recarga de dominio ao entrar en Play, os estáticos sobreviven: limpámolos
    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.SubsystemRegistration)]
    private static void ResetStatics()
    {
        data = null;
        dirty = false;
        lastSaveTime = float.NegativeInfinity;
        Changed = null;
        Application.quitting -= OnQuitting;
        Application.quitting += OnQuitting;
    }

    private static void OnQuitting()
    {
        SaveIfDirty(0f);
    }

    public static void Load()
    {
        data = null;
        try
        {
            if (File.Exists(FilePath))
            {
                data = JsonUtility.FromJson<GameProgress>(File.ReadAllText(FilePath));
            }
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Non se puido ler o progreso ({FilePath}): {e.Message}");
        }

        if (data == null)
        {
            data = new GameProgress();
        }

        dirty = false;
        Changed?.Invoke();
    }

    public static void AddClams(int amount)
    {
        if (amount == 0)
        {
            return;
        }

        Data.collectedClams = Mathf.Max(0, Data.collectedClams + amount);
        MarkDirty();
    }

    public static void AddMoneyCents(int amount)
    {
        if (amount == 0)
        {
            return;
        }

        Data.moneyCents += amount;
        MarkDirty();
    }

    // Para o reparto: vende (retira) ameixas do stock
    public static int RemoveClams(int amount)
    {
        int removed = Mathf.Clamp(amount, 0, Data.collectedClams);
        AddClams(-removed);
        return removed;
    }

    // Ao morrer: as ameixas e o diñeiro do xogador pasan ao saco (acumúlase co que xa tiña)
    // e o xogador queda a 0. A débeda (diñeiro negativo) non vai ao saco: queda co xogador.
    // Devolve as ameixas movidas.
    public static int MoveAllToSack()
    {
        int clams = Data.collectedClams;
        int cents = Mathf.Max(0, Data.moneyCents);
        if (clams == 0 && cents == 0)
        {
            return 0;
        }

        Data.sackClams += clams;
        Data.sackMoneyCents += cents;
        Data.collectedClams = 0;
        Data.moneyCents -= cents;
        MarkDirty();
        Save();
        return clams;
    }

    // Saco roto: o botín volve ao xogador e o saco queda baleiro. Devolve as ameixas recuperadas.
    public static int RecoverSack()
    {
        int clams = Data.sackClams;
        int cents = Data.sackMoneyCents;
        if (clams == 0 && cents == 0)
        {
            return 0;
        }

        Data.collectedClams += clams;
        Data.moneyCents += cents;
        Data.sackClams = 0;
        Data.sackMoneyCents = 0;
        MarkDirty();
        Save();
        return clams;
    }

    private static void MarkDirty()
    {
        dirty = true;
        Changed?.Invoke();
    }

    // Garda se hai cambios e pasaron polo menos minInterval segundos desde o último gardado.
    // Mentres se recollen ameixas (5/s) evita escribir o ficheiro en cada ameixa.
    public static void SaveIfDirty(float minInterval)
    {
        if (!dirty)
        {
            return;
        }

        if (Time.unscaledTime - lastSaveTime < minInterval)
        {
            return;
        }

        Save();
    }

    public static void Save()
    {
        try
        {
            string path = FilePath;
            string tmp = path + ".tmp";
            File.WriteAllText(tmp, JsonUtility.ToJson(Data, true));
            if (File.Exists(path))
            {
                File.Delete(path);
            }
            File.Move(tmp, path);
            dirty = false;
            lastSaveTime = Time.unscaledTime;
        }
        catch (Exception e)
        {
            Debug.LogWarning($"Non se puido gardar o progreso ({FilePath}): {e.Message}");
        }
    }

    // Partida nova: bórrase todo agás a débeda. Se o diñeiro era negativo ("fiado"), a partida
    // nova empeza con esa débeda; o diñeiro positivo non se conserva.
    public static void NovaPartida()
    {
        int fiado = Mathf.Min(0, Data.moneyCents);
        data = new GameProgress();
        data.moneyCents = fiado;
        MarkDirty();
        Save();
    }

    // Para probas: borra o progreso gardado. Por defecto mantén a débeda (o fiado sobrevive)
    public static void ResetProgress(bool manterFiado = true)
    {
        if (manterFiado)
        {
            NovaPartida();
            return;
        }
        data = new GameProgress();
        MarkDirty();
        Save();
    }

    // 0,450 kg (coma decimal; 3 decimais porque cada ameixa son 15 g)
    public static string FormatKg(float kg)
    {
        return kg.ToString("0.000", CultureInfo.InvariantCulture).Replace('.', ',') + " kg";
    }

    public static string FormatMoney(int cents)
    {
        return (cents / 100f).ToString("0.00", CultureInfo.InvariantCulture).Replace('.', ',') + " €";
    }
}
