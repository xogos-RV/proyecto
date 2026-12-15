using UnityEngine;
using UnityEngine.InputSystem;

// Modo percorrido para probar o decorado: F1 ou Select/View do mando activa e desactiva unha
// cámara libre. Mentres está activa o xogo queda en pausa (xeringas e tempo parados).
// Teclado e rato: WASD, rato para mirar, Q/E baixar/subir, Shift correr.
// Mando: stick esquerdo mover, stick dereito mirar, gatillos subir (RT) / baixar (LT), L3 correr.
public class CamaraLibreXeringas : MonoBehaviour
{
    public Camera camaraXogo;
    public Camera camaraLibre;
    public EfectoDrogado efecto;

    [Header("Movemento")]
    public float velocidade = 3.5f;
    [Tooltip("Multiplicador ao correr (Shift / L3)")]
    public float multiplicadorCorrer = 3f;
    [Tooltip("Graos por píxel de rato")]
    public float sensibilidadeRato = 0.12f;
    [Tooltip("Graos por segundo co stick dereito")]
    public float sensibilidadeMando = 110f;
    [Range(0f, 0.9f)] public float zonaMorta = 0.15f;

    public bool Activa { get; private set; }

    private float yaw, pitch;
    private CursorLockMode lockPrevio;
    private bool cursorPrevio;

    private void Awake()
    {
        if (camaraLibre != null) camaraLibre.gameObject.SetActive(false);
    }

    private void Update()
    {
        if (PulsouAlternar()) Alternar();
        if (Activa) Mover(Time.unscaledDeltaTime);
    }

    private static bool PulsouAlternar()
    {
        if (Keyboard.current != null && Keyboard.current.f1Key.wasPressedThisFrame) return true;
        foreach (Gamepad g in Gamepad.all)
        {
            if (g.selectButton.wasPressedThisFrame) return true;
        }
        return false;
    }

    // Coloca a cámara libre nun punto de vista concreto (probas / capturas dende Pipeline)
    public void Colocar(Vector3 posicion, float novoYaw, float novoPitch)
    {
        if (!Activa) PorActiva(true);
        yaw = novoYaw;
        pitch = novoPitch;
        camaraLibre.transform.SetPositionAndRotation(posicion, Quaternion.Euler(pitch, yaw, 0f));
    }

    public void Alternar()
    {
        PorActiva(!Activa);
    }

    public void PorActiva(bool valor)
    {
        if (camaraLibre == null || camaraXogo == null || Activa == valor) return;
        Activa = valor;
        if (Activa)
        {
            camaraLibre.transform.SetPositionAndRotation(camaraXogo.transform.position, Quaternion.Euler(camaraXogo.transform.eulerAngles.x, camaraXogo.transform.eulerAngles.y, 0f));
            camaraLibre.fieldOfView = 60f;
            Vector3 e = camaraLibre.transform.eulerAngles;
            yaw = e.y;
            pitch = e.x > 180f ? e.x - 360f : e.x;
            camaraLibre.gameObject.SetActive(true);
            camaraXogo.enabled = false;
            lockPrevio = Cursor.lockState;
            cursorPrevio = Cursor.visible;
            Cursor.lockState = CursorLockMode.Locked;
            Cursor.visible = false;
        }
        else
        {
            camaraXogo.enabled = true;
            camaraLibre.gameObject.SetActive(false);
            Cursor.lockState = lockPrevio;
            Cursor.visible = cursorPrevio;
        }
        if (efecto != null) efecto.PorApagado(Activa);
    }

    private void Mover(float dt)
    {
        Vector3 mov = Vector3.zero;
        Vector2 mirar = Vector2.zero;
        bool correr = false;

        Keyboard k = Keyboard.current;
        if (k != null)
        {
            if (k.wKey.isPressed) mov.z += 1f;
            if (k.sKey.isPressed) mov.z -= 1f;
            if (k.dKey.isPressed) mov.x += 1f;
            if (k.aKey.isPressed) mov.x -= 1f;
            if (k.eKey.isPressed) mov.y += 1f;
            if (k.qKey.isPressed) mov.y -= 1f;
            correr |= k.leftShiftKey.isPressed || k.rightShiftKey.isPressed;
        }
        Mouse m = Mouse.current;
        if (m != null) mirar += m.delta.ReadValue() * sensibilidadeRato;

        foreach (Gamepad g in Gamepad.all)
        {
            Vector2 l = ZonaMorta(g.leftStick.ReadValue());
            Vector2 r = ZonaMorta(g.rightStick.ReadValue());
            mov.x += l.x; mov.z += l.y;
            mov.y += g.rightTrigger.ReadValue() - g.leftTrigger.ReadValue();
            mirar += r * (sensibilidadeMando * dt);
            correr |= g.leftStickButton.isPressed;
        }

        yaw += mirar.x;
        pitch = Mathf.Clamp(pitch - mirar.y, -89f, 89f);
        Transform t = camaraLibre.transform;
        t.rotation = Quaternion.Euler(pitch, yaw, 0f);

        mov = Vector3.ClampMagnitude(mov, 1.5f);
        float v = velocidade * (correr ? multiplicadorCorrer : 1f);
        Vector3 desp = t.right * mov.x + t.forward * mov.z + Vector3.up * mov.y;
        t.position += desp * (v * dt);
    }

    private Vector2 ZonaMorta(Vector2 v)
    {
        float mag = v.magnitude;
        if (mag < zonaMorta) return Vector2.zero;
        return v.normalized * Mathf.InverseLerp(zonaMorta, 1f, Mathf.Min(1f, mag));
    }

    private void OnDisable()
    {
        if (Activa) PorActiva(false);
    }
}
