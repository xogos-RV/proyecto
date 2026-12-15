using System;
using UnityEngine;
using UnityEngine.InputSystem;
using UnityEngine.InputSystem.Utilities;
using UnityEngine.SceneManagement;

// Attract mode do menú (estilo recreativa): tras "segundosInactividade" sen tocar nada no menú
// principal, carga Xeringas en modo repetición coa mellor partida gardada. Ao acabar ou ao pulsar
// algo, a repetición volve ao menú. Se non hai repeticións non fai nada.
// Instálase só (RuntimeInitializeOnLoadMethod): non hai que tocar Main.unity.
public class AtraccionMenu : MonoBehaviour
{
    public static AtraccionMenu Instance { get; private set; }
    public static string UltimoEstado = "";

    [Tooltip("Segundos sen entrada no menú antes de lanzar a demo")]
    [Min(1f)] public float segundosInactividade = 20f;
    [Tooltip("Escena na que se reproduce")]
    public string escena = "Xeringas";
    public bool activo = true;

    public float Inactivo => inactivo;

    private float inactivo;
    private IDisposable sub;
    private GameObject raizMenu;
    private SceneController sc;
    private float tBuscar;
    private Vector2 ratoPrev = new Vector2(float.NaN, float.NaN);

    [RuntimeInitializeOnLoadMethod(RuntimeInitializeLoadType.AfterSceneLoad)]
    private static void Instalar()
    {
        if (Instance != null) return;
        GameObject go = new GameObject("AtraccionMenu");
        DontDestroyOnLoad(go);
        go.AddComponent<AtraccionMenu>();
    }

    private void Awake()
    {
        if (Instance != null && Instance != this) { Destroy(gameObject); return; }
        Instance = this;
    }

    private void OnEnable() { sub = InputSystem.onAnyButtonPress.Call(_ => inactivo = 0f); }
    private void OnDisable() { sub?.Dispose(); sub = null; }

    // Só conta no menú principal: Main cargada, sen escena de xogo e co menú visible
    private bool EnMenu()
    {
        if (SceneManager.sceneCount != 1 || Time.timeScale <= 0f) return false;
        if (raizMenu == null || sc == null)
        {
            tBuscar -= Time.unscaledDeltaTime;
            if (tBuscar > 0f) return false;
            tBuscar = 1f;
            if (raizMenu == null) raizMenu = GameObject.Find("MainMenuRoot");
            if (sc == null) sc = FindAnyObjectByType<SceneController>();
            if (raizMenu == null || sc == null) return false;
        }
        return raizMenu.activeInHierarchy;
    }

    private void Update()
    {
        if (!activo || !EnMenu()) { inactivo = 0f; return; }
        Mouse m = Mouse.current;
        if (m != null)
        {
            Vector2 p = m.position.ReadValue();
            if (!float.IsNaN(ratoPrev.x) && (p - ratoPrev).sqrMagnitude > 4f) inactivo = 0f;
            ratoPrev = p;
        }
        Gamepad g = Gamepad.current;
        if (g != null && (g.leftStick.ReadValue().sqrMagnitude > 0.04f || g.rightStick.ReadValue().sqrMagnitude > 0.04f)) inactivo = 0f;

        inactivo += Time.unscaledDeltaTime;
        if (inactivo >= segundosInactividade)
        {
            inactivo = 0f;
            Lanzar();
        }
    }

    public bool Lanzar()
    {
        string ruta = RepeticionXeringas.MellorRepeticion();
        if (string.IsNullOrEmpty(ruta)) { UltimoEstado = "sen repeticions"; return false; }
        RepeticionXeringas.PendenteAtraccion = true;
        bool ok = RepeticionXeringas.Reproducir(ruta, escena);
        UltimoEstado = ok ? "lanzada " + ruta : "erro";
        Debug.Log("[Atraccion] " + UltimoEstado);
        return ok;
    }
}
