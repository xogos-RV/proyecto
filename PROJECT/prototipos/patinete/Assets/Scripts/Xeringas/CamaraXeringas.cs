using UnityEngine;

// Cámara do minixogo: detrás do brazo, segue en X (con límites) e tamén en Z/Y porque é filla do
// "Xogador", que avanza polo corredor. Engade o balanceo e a respiración do FOV do efecto drogado.
public class CamaraXeringas : MonoBehaviour
{
    public BrazoXeringas brazo;
    public EfectoDrogado efecto;
    [Tooltip("Fracción do movemento do brazo que segue a cámara (1 = o brazo sempre no centro)")]
    [Range(0f, 1f)] public float seguimento = 0.6f;
    [Tooltip("A cámara non sae de [-limiteX, limiteX]")]
    public float limiteX = 2.6f;
    [Tooltip("Tempo de suavizado do seguimento (s)")]
    public float suavizado = 0.25f;

    private Camera cam;
    private Vector3 posBase;
    private Quaternion rotBase;
    private float fovBase;
    private float vx;

    private void Awake()
    {
        cam = GetComponent<Camera>();
        posBase = transform.localPosition; // relativa ao Xogador (que só se move en Z e Y)
        rotBase = transform.localRotation;
        fovBase = cam != null ? cam.fieldOfView : 45f;
    }

    public void AxustarBase(float novoY, float novoZ)
    {
        posBase = new Vector3(posBase.x, novoY, novoZ);
        transform.localPosition = new Vector3(transform.localPosition.x, novoY, novoZ);
    }

    public float ObxectivoX(float xBrazo) => Mathf.Clamp(xBrazo * seguimento, -limiteX, limiteX);

    private void LateUpdate()
    {
        float obxectivo = brazo != null ? ObxectivoX(brazo.X) : posBase.x;
        float x = Mathf.SmoothDamp(transform.localPosition.x, obxectivo, ref vx, suavizado);
        transform.localPosition = new Vector3(x, posBase.y, posBase.z);
        float roll = efecto != null ? efecto.Roll : 0f;
        transform.localRotation = rotBase * Quaternion.Euler(0f, 0f, roll);
        if (cam != null) cam.fieldOfView = fovBase + (efecto != null ? efecto.FovExtra : 0f);
    }
}
