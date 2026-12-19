using System;
using UnityEngine;

// Sons de Xiringas (identificadores dos eventos)
public enum SomXer
{
    LanzarCarga, LanzarSoltar, Agarrar,
    ImpactoCarne, ImpactoParede, ImpactoChan, RouboCarteira,
    PatineteChegada, Pasos, Ronquido,
    Latido, Zumbido, WhooshAvance, Desmaio,
    Disparo, Disparos, Vitoria, Derrota,
    Moedas, Billetes,
    ArcadeMoeda, ArcadeMover, ArcadeConfirmar, ArcadeGameOver,
    Ambiente,
    BotellaChan, BotellaCamello, HachaChan, HachaCamello,
    GemidoCamello, GemidoXogador
}

// Táboa de sons: clips (variantes), volume e pitch por evento. Créase / actualízase co constructor
// (Tools/Xeringas/Construir sons) en Assets/Resources/Audio/SonsXeringas.asset e carga SonsXeringas.
[CreateAssetMenu(fileName = "SonsXeringas", menuName = "Xeringas/Sons")]
public class SonsXeringasConfig : ScriptableObject
{
    [Serializable]
    public class Entrada
    {
        public string nome;
        public SomXer son;
        [Tooltip("Variantes: escóllese unha ao chou (sen repetir a anterior)")]
        public AudioClip[] clips = new AudioClip[0];
        [Range(0f, 1.5f)] public float volume = 1f;
        [Tooltip("Variación aleatoria do pitch (±)")]
        [Range(0f, 0.3f)] public float pitchAleatorio = 0.05f;
        [Tooltip("Soa 3D (posicional) cando se chama cunha posición")]
        public bool espacial;
    }

    [Tooltip("Grupo do mixer (Resources/Audio/XeringasMixer) ao que van os efectos")]
    public string grupoSfx = "SFX";
    [Tooltip("Volume xeral dos efectos")]
    [Range(0f, 1f)] public float volumeMestre = 1f;
    public Entrada[] entradas = new Entrada[0];
}
