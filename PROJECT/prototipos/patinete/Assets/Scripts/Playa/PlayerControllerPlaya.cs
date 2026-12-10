using System.Collections;
using UnityEngine;

public class PlayerControllerPlaya : MonoBehaviour
{
    public Animator animator;
    CharacterController CC;
    PlayerInput PI;
    ClickToMove clickToMove;
    float clickStuckTimer = 0f; // tiempo sin avanzar hacia el destino (p. ej. contra un muro)
    public float runningSpeed;
    public float moveSpeed;
    public float gravity = 9.81f;
    public float rotateDump;
    [Range(1, 5)] public float jumpHeight = 1f;
    [Range(0, 1f)] public float thresholdGrounded = 0.3f;
    public bool escarbando = false;

    [Header("Knockback Settings")]
    public float knockbackDistance = 20f;
    public float knockbackMaxHeight = 1.5f;
    public float knockbackDuration = 1f;
    public float knockbackRotationSpeed = 10f;
    //public float maxSlopeAngle = 45f;

    [Header("Afogamento (o tempo e a burbulla están en AguaXogador)")]
    [Tooltip("Segundos que dura a animación de morte antes de quedar flotando e do aviso")]
    [Range(0.3f, 6f)] public float duracionMorteAfogado = 2.2f;
    [Tooltip("Velocidade da animación de patalear (Treading Water) mentres a burbulla conta atrás")]
    [Range(0.5f, 4f)] public float velocidadePatalexo = 1.9f;

    [Header("Corpo flotando (despois de afogarse)")]
    [Tooltip("Boca arriba (a pose final de Death01 xa queda boca arriba)")]
    public bool flotarBocaArriba = true;
    [Tooltip("Altura do pivote do xogador sobre a superficie. A animación de morte (Death01) deixa o corpo tombado uns 0,85 m por debaixo do pivote: con 0,85 o torso queda na superficie")]
    [Range(0f, 2f)] public float alturaFlotacion = 0.85f;
    [Tooltip("Velocidade da deriva (m/s)")]
    [Range(0f, 1f)] public float velocidadeDeriva = 0.12f;
    [Tooltip("Graos de balanceo")]
    [Range(0f, 20f)] public float amplitudeBalanceo = 5f;
    [Tooltip("Balanceos por segundo")]
    [Range(0.05f, 2f)] public float frecuenciaBalanceo = 0.35f;

    private float normalHeight;
    private float verticalVelocity;
    private float groundedTimer = 0f;
    private Vector3 totalMovement;
    private Vector3 airMovementDirection; // Nueva variable para almacenar la dirección del movimiento en el aire
    private bool keepAirMovement = false; // Controlar si debemos mantener el movimiento aéreo
    private bool isGrounded = true;
    private bool isLanding = false;
    private float landingDelay = 0f;
    private bool isTouchingWater = false;
    private CarPatrolling carPatrolling;
    // AUDIO
    private AudioPlayer Audio;

    private bool isCollision = false;
    private bool isDead = false;
    private AguaXogador agua;
    private bool animTenEnAgua;
    private bool animTenVelocidadeAgua;
    private bool animTenPataleando;

    public bool EstaMorto => isDead;

    // Bloqueado por unha acción (p. ex. romper o saco): non se move nin salta nin escarba;
    // se "agachado", fai a animación de escarbar (agachado xunto ao saco)
    public bool Bloqueado { get; private set; }
    private bool bloqueoAgachado;
    private Coroutine corrutinaDor;
    // Pés na auga: anda amodo e non pode correr nin saltar
    public bool EnAgua => agua != null && agua.EnAgua;

    // Aviso de muerte: la escena decide qué mostrar (DeathMessage)
    public static event System.Action PlayerDied;

    void Awake()
    {
        PI = gameObject.GetComponent<PlayerInput>();
        CC = gameObject.GetComponent<CharacterController>();
        // Click-to-move y su indicador (flecha) se añaden automáticamente si no existen
        clickToMove = gameObject.GetComponent<ClickToMove>();
        if (clickToMove == null)
        {
            clickToMove = gameObject.AddComponent<ClickToMove>();
        }
        if (gameObject.GetComponent<CursorDestino>() == null)
        {
            gameObject.AddComponent<CursorDestino>();
        }
        normalHeight = CC.height;
        GameObject car = GameObject.FindGameObjectWithTag("Enemy");
        if (car != null)
        {
            carPatrolling = car.GetComponent<CarPatrolling>();
        }
        Audio = gameObject.GetComponent<AudioPlayer>();

        // Auga do mar: andar amodo, escuma e burbulla de aire
        agua = gameObject.GetComponent<AguaXogador>();
        if (agua == null)
        {
            agua = gameObject.AddComponent<AguaXogador>();
        }
        if (animator != null)
        {
            foreach (AnimatorControllerParameter p in animator.parameters)
            {
                if (p.name == "EnAgua" && p.type == AnimatorControllerParameterType.Bool) animTenEnAgua = true;
                if (p.name == "VelocidadeAgua" && p.type == AnimatorControllerParameterType.Float) animTenVelocidadeAgua = true;
                if (p.name == "Pataleando" && p.type == AnimatorControllerParameterType.Bool) animTenPataleando = true;
            }
        }
    }

    void Update()
    {
        if (isDead)
        {
            return;
        }

        totalMovement = Vector3.zero;

        if (Bloqueado)
        {
            ActualizarBloqueado();
            return;
        }

        escarbando = PI.escarbando;

        // Si el jugador mueve el joystick/pulsa teclas, cancelar el destino click
        if (clickToMove != null && clickToMove.isMovingToTarget && PI.movement.magnitude > 0.1f)
        {
            clickToMove.CancelMoveTarget();
        }

        ApplyGravity();
        CalculateMovementRotate();
        HandleJump();
        HandleWaterEffect();
        ApplyFinalMovement();
        SetAnimations();
        PlayFX();
        CheckGrounded();
    }

    // Bloquea ou libera o control. agachado: anima escarbando (sen escarbar de verdade)
    public void Bloquear(bool bloquear, bool agachado = true)
    {
        Bloqueado = bloquear && !isDead;
        bloqueoAgachado = agachado;
        escarbando = false;
        if (Bloqueado && clickToMove != null)
        {
            clickToMove.CancelMoveTarget();
        }
        if (!Bloqueado && animator != null)
        {
            animator.SetBool("Escarbando", PI != null && PI.escarbando);
        }
    }

    // Xira cara a un punto (só no plano)
    public void MirarA(Vector3 punto)
    {
        Vector3 d = punto - transform.position;
        d.y = 0f;
        if (d.sqrMagnitude > 0.0001f)
        {
            transform.rotation = Quaternion.LookRotation(d.normalized, Vector3.up);
        }
    }

    private void ActualizarBloqueado()
    {
        escarbando = false;
        if (clickToMove != null && clickToMove.isMovingToTarget)
        {
            clickToMove.CancelMoveTarget();
        }
        ApplyGravity();
        ApplyFinalMovement();
        animator.SetFloat("Movement", 0f, 0.1f, Time.deltaTime);
        animator.SetBool("Escarbando", bloqueoAgachado);
        animator.SetBool("isGrounded", true);
        CC.height = normalHeight;
        if (Audio != null) Audio.Stop();
        CheckGrounded();
    }

    // Xesto de dor (córtase coa navalla): usa o clip de Mixamo "Dolor" do Animator (trigger "Dolor",
    // Assets/Animations/Downloads/Dolor). Se o Animator non o ten, reserva procedural: o modelo
    // encóllese cara atrás un intre.
    public void Dor(float duracion = 0.6f, float graos = 28f)
    {
        if (animator != null && AnimatorTenParametro("Dolor"))
        {
            animator.ResetTrigger("Dolor");
            animator.SetTrigger("Dolor");
            return;
        }
        if (corrutinaDor != null) StopCoroutine(corrutinaDor);
        corrutinaDor = StartCoroutine(XestoDor(duracion, graos));
    }

    private IEnumerator XestoDor(float duracion, float graos)
    {
        Transform modelo = animator != null ? animator.transform : null;
        if (modelo == null || modelo == transform) yield break;
        Quaternion orixinal = Quaternion.identity;
        float t = 0f;
        while (t < duracion)
        {
            t += Time.deltaTime;
            float k = t / duracion;
            // golpe rápido cara atrás, tremor e volta suave
            float curva = Mathf.Sin(Mathf.Min(1f, k * 4f) * Mathf.PI * 0.5f) * (1f - k);
            float tremor = Mathf.Sin(t * 60f) * 4f * (1f - k);
            modelo.localRotation = orixinal * Quaternion.Euler(-graos * curva, tremor, 0f);
            yield return null;
        }
        modelo.localRotation = orixinal;
        corrutinaDor = null;
    }

    private void OnTriggerEnter(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            StartWaterEffect(other);
        }

        if (other.CompareTag("Enemy"))
        {
            Vector3 closestPoint = other.transform.position;
            Vector3 collisionPoint = new Vector3(closestPoint.x, transform.position.y, closestPoint.z);
            EnemyCollision(collisionPoint);
        }
    }

    private void OnTriggerStay(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            // TODO 
        }
    }

    private void OnTriggerExit(Collider other)
    {
        if (other.CompareTag("Water"))
        {
            isTouchingWater = false;
            // TODO
        }
    }

    private void StartLanding()
    {
        isLanding = true;
        animator.SetBool("Landing", isLanding);
        StartCoroutine(LandingCoroutine());
    }

    private IEnumerator LandingCoroutine()
    {

        landingDelay = landingDelay > 1.5f ? 1.5f : landingDelay;
        yield return new WaitForSeconds(landingDelay);
        EndLanding();
    }

    private void EndLanding()
    {
        isLanding = false;
        isGrounded = true;
        animator.SetBool("Landing", isLanding);
    }


    private void ApplyGravity()
    {
        if (!CC.isGrounded)
        {
            verticalVelocity -= gravity * Time.deltaTime;
        }
        else
        {
            verticalVelocity = -0.5f;
        }
        totalMovement += Vector3.up * verticalVelocity * Time.deltaTime;
    }

    private void CalculateMovementRotate()
    {
        if (isLanding) return;

        Vector3 movement;
        float speed;

        // --- CLICK TO MOVE ---
        // Si hay un destino activo de click-to-move y estamos en el suelo
        if (clickToMove != null && clickToMove.isMovingToTarget && isGrounded)
        {
            // Dirección hacia el destino (solo horizontal)
            Vector3 targetFlat = new Vector3(clickToMove.moveTarget.Value.x, transform.position.y, clickToMove.moveTarget.Value.z);
            Vector3 direction = (targetFlat - transform.position).normalized;

            // Si ya llegamos, cancelar destino
            if (clickToMove.HasArrivedAtTarget(transform.position))
            {
                clickToMove.CancelMoveTarget();
                movement = Vector3.zero;
                speed = 0;
            }
            else
            {
                // Doble clic: corre al destino (como si pulsaras correr)
                speed = clickToMove.isDoubleClick && !EnAgua ? runningSpeed : moveSpeed;
                speed = PI.escarbando ? moveSpeed * 0.5f : speed;
                speed = VelocidadeEnAgua(speed);
                movement = direction;

                // Destino inalcanzable (muro, roca...): si no avanzamos, se cancela
                Vector3 v = CC.velocity;
                clickStuckTimer = new Vector2(v.x, v.z).magnitude < 0.2f ? clickStuckTimer + Time.deltaTime : 0f;
                if (clickStuckTimer > 0.6f)
                {
                    clickStuckTimer = 0f;
                    clickToMove.CancelMoveTarget();
                }
            }
        }
        else
        {
            // --- CONTROL NORMAL (joystick / teclas) ---
            clickStuckTimer = 0f;
            if (isGrounded || !keepAirMovement)
            {
                movement = CalculateMovementFromCamera();
                airMovementDirection = movement.normalized;
            }
            else
            {
                movement = airMovementDirection * PI.movement.magnitude;
            }

            speed = PI.isRunning && !EnAgua ? runningSpeed : moveSpeed;
            speed = PI.escarbando ? moveSpeed * 0.5f : speed;
            speed = VelocidadeEnAgua(speed);
        }

        totalMovement += movement * speed * Time.deltaTime;

        if (movement != Vector3.zero)
        {
            transform.rotation = Quaternion.Slerp(transform.rotation, Quaternion.LookRotation(movement), Time.deltaTime * rotateDump);
        }
    }

    // Na auga só anda, e máis amodo canto máis fonda (factor de AguaXogador)
    private float VelocidadeEnAgua(float speed)
    {
        return EnAgua ? Mathf.Min(speed, moveSpeed * agua.FactorVelocidade) : speed;
    }

    private void CheckGrounded()
    {
        if (!CC.isGrounded)
        {
            groundedTimer += Time.deltaTime;
            if (groundedTimer >= thresholdGrounded)
            {
                isGrounded = false;
                keepAirMovement = true;
                landingDelay = groundedTimer - thresholdGrounded;
            }
        }
        else
        {
            if (groundedTimer >= thresholdGrounded)
            {
                StartLanding();
            }
            else
            {
                isGrounded = true;
            }
            groundedTimer = 0f;
            keepAirMovement = false;
        }
    }

    private void HandleJump()
    {
        if (PI.jump > 0 && !PI.escarbando && CC.isGrounded && !isLanding && !EnAgua)
        {
            animator.SetTrigger("Jump");
            isGrounded = false;
            keepAirMovement = true;
            verticalVelocity = Mathf.Sqrt(jumpHeight * 2f * gravity);
            totalMovement += Vector3.up * verticalVelocity * Time.deltaTime;
        }
    }

    // Nuevo método para iniciar el efecto de agua
    private void StartWaterEffect(Collider other)
    {
        // TODO  isTouchingWater = true;
        Debug.Log("¡Entró en agua!");
    }

    // Nuevo método para manejar el efecto de agua
    private void HandleWaterEffect()
    {
        isTouchingWater = EnAgua;
    }

    // Sen aire (AguaXogador): afógase
    public void Afogar()
    {
        if (isDead || isCollision) return;
        StartCoroutine(Drown());
    }

    private bool AnimatorTenParametro(string nome)
    {
        if (animator == null || string.IsNullOrEmpty(nome)) return false;
        foreach (AnimatorControllerParameter p in animator.parameters)
        {
            if (p.name == nome) return true;
        }
        return false;
    }

    // Mesmo final ca o atropelo: sen control, isDead e PlayerDied (DeathMessage
    // amosa «ACABOUSE O CONTO» e escarbar volve ao menú)
    private IEnumerator Drown()
    {
        isDead = true;
        escarbando = false;
        PI.enabled = false;
        if (clickToMove != null)
        {
            clickToMove.CancelMoveTarget();
            clickToMove.enabled = false;
        }
        if (Audio != null) Audio.Stop();

        animator.SetBool("Escarbando", false);
        animator.SetFloat("Movement", 0f);
        // Remata coa animación de morte que xa hai (Atropello); o pataleo (Afogamento)
        // xa se estivo reproducindo mentres a burbulla contaba
        if (animTenPataleando) animator.SetBool("Pataleando", false);
        animator.SetTrigger("Muerte");

        // Sen física que o afunda: queda na auga
        CC.enabled = false;
        Rigidbody rb = GetComponent<Rigidbody>();
        if (rb != null)
        {
            rb.linearVelocity = Vector3.zero;
            rb.isKinematic = true;
        }

        yield return new WaitForSeconds(duracionMorteAfogado);

        // O último fotograma da animación de morte queda conxelado e o corpo flota
        animator.speed = 0f;
        PlayerDied?.Invoke();
        yield return Flotar();
    }

    // Corpo flotando na superficie: segue a marea, mécese e vai á deriva
    private IEnumerator Flotar()
    {
        // A pose final de Death01 xa está tombada coa raíz sen xirar, así que non se inclina a raíz 90 graos:
        // iso poñía o corpo vertical, cabeza abaixo, mergullado. Só se conserva o rumbo.
        Vector3 fwd = transform.forward; fwd.y = 0f;
        if (fwd.sqrMagnitude < 0.001f) fwd = Vector3.forward;
        float yaw = Quaternion.LookRotation(fwd.normalized, Vector3.up).eulerAngles.y;
        Quaternion tombado = Quaternion.Euler(0f, yaw, 0f);
        transform.rotation = tombado;
        Vector3 deriva = Quaternion.Euler(0f, yaw + 90f, 0f) * Vector3.forward;
        float t = 0f;
        while (true)
        {
            t += Time.deltaTime;
            Vector3 pos = transform.position + deriva * velocidadeDeriva * Time.deltaTime;
            if (TideSimulator.TryGetAlturaAguaEn(pos, out float agua))
            {
                float obxectivo = agua + alturaFlotacion + 0.04f * Mathf.Sin(t * frecuenciaBalanceo * 2f * Mathf.PI);
                pos.y = Mathf.Lerp(pos.y, obxectivo, 1f - Mathf.Exp(-3f * Time.deltaTime));
            }
            transform.position = pos;

            float balanceo = amplitudeBalanceo * Mathf.Sin(t * frecuenciaBalanceo * 2f * Mathf.PI);
            float cabeceo = amplitudeBalanceo * 0.5f * Mathf.Sin(t * frecuenciaBalanceo * 1.3f * 2f * Mathf.PI + 1f);
            Quaternion obxectivoRot = tombado * Quaternion.Euler(cabeceo, 0f, balanceo);
            transform.rotation = Quaternion.Slerp(transform.rotation, obxectivoRot, 1f - Mathf.Exp(-2f * Time.deltaTime));
            yield return null;
        }
    }

    /// <summary>
    /// Indica si el jugador se está moviendo (por joystick/teclas O por click-to-move).
    /// </summary>
    private bool IsMoving()
    {
        return (PI.movement != Vector2.zero || (clickToMove != null && clickToMove.isMovingToTarget))
                && CC.velocity.magnitude > 0.1f;
    }

    /// <summary>
    /// Indica si el jugador debería correr (por joystick/teclas O por doble clic).
    /// </summary>
    private bool IsRunning()
    {
        if (EnAgua) return false; // na auga nunca corre (tampouco co dobre clic)
        if (PI.isRunning) return true;
        return clickToMove != null && clickToMove.isMovingToTarget && clickToMove.isDoubleClick;
    }

    private void SetAnimations()
    {
        float targetSpeed = 0;

        if (!isLanding || !isGrounded)
        {
            targetSpeed = IsMoving() ? (IsRunning() ? 1 : 0.5f) : 0;
        }

        animator.SetFloat("Movement", targetSpeed, 0.15f, Time.deltaTime);
        animator.SetBool("Escarbando", PI.escarbando);
        CC.height = !isGrounded ? normalHeight / 1.9f : normalHeight;
        CC.height = PI.escarbando ? normalHeight / 1.9f : normalHeight;
        animator.SetBool("isGrounded", isGrounded);
        if (animTenEnAgua) animator.SetBool("EnAgua", EnAgua);
        // O Animator avalía entre Update e LateUpdate: esta escritura é a que usa o estado Afogamento.
        // Coa cabeza baixo a auga (Pataleando) o pataleo vai rápido (velocidadePatalexo).
        if (animTenVelocidadeAgua)
        {
            bool pataleando = agua != null && agua.Pataleando;
            animator.SetFloat("VelocidadeAgua", pataleando ? velocidadePatalexo : (EnAgua && agua != null ? agua.FactorVelocidade : 1f));
        }
    }

    // Chamado por AguaXogador cada fotograma (en LateUpdate, despois deste Update)
    public void ActualizarAnimacionAuga(bool enAgua, bool pataleando)
    {
        if (animator == null) return;
        if (animTenEnAgua) animator.SetBool("EnAgua", enAgua);
        if (animTenPataleando) animator.SetBool("Pataleando", pataleando && !isDead);
        if (animTenVelocidadeAgua)
        {
            animator.SetFloat("VelocidadeAgua", pataleando ? velocidadePatalexo : (enAgua && agua != null ? agua.FactorVelocidade : 1f));
        }
    }

    //AUDIO
    private void PlayFX()
    {

        bool moving = IsMoving();
        bool running = IsRunning();

        if (!PI.escarbando && moving && running && isGrounded && !isLanding)
        {
            Audio.LoadClip("pasos_317ms");
            Audio.Play(true);
        }

        if (!PI.escarbando && moving && !running && isGrounded && !isLanding)
        {
            Audio.LoadClip("pasos_500ms");
            Audio.Play(true);
        }

        if (PI.escarbando)
        {
            Audio.LoadClip("Dig");
            Audio.Play(true);
        }

        if (isLanding)
        {
            Audio.LoadClip("Landing");
            Audio.Play(false);
        }

        if (!PI.escarbando && !moving && !isLanding && !isCollision || !isGrounded && !isLanding || !PI.enabled && !CC.enabled)
        {
            Audio.Stop();
        }
    }

    private void EnemyCollision(Vector3 collisionPoint)
    {
        isCollision = true;
        // Al chocar se acaba el click-to-move (y su flecha)
        if (clickToMove != null)
        {
            clickToMove.CancelMoveTarget();
            clickToMove.enabled = false;
        }
        animator.SetTrigger("Muerte");
        carPatrolling.SetState(CarPatrolling.AgentState.Patrolling);
        StartCoroutine(PerformKnockback(collisionPoint));
        Audio.LoadClip("CarCrash");
        Audio.Play(false);
    }

    //FIX el jugador se mueve en direccion contraria 
    private IEnumerator PerformKnockback(Vector3 collisionPoint)
    {
        CC.enabled = false;
        // Calcular dirección del knockback
        Vector3 knockbackDirection = (transform.position - collisionPoint).normalized;
        knockbackDirection.y = 0;
        knockbackDirection.Normalize();

        // Calcular rotación para mirar hacia el punto de impacto
        Vector3 lookDirection = collisionPoint - transform.position;
        lookDirection.y = 0;
        Quaternion targetRotation = Quaternion.LookRotation(lookDirection);

        // Posiciones iniciales
        Vector3 startPosition = transform.position;
        Vector3 targetPosition = startPosition + knockbackDirection * knockbackDistance;
        float elapsedTime = 0f;

        // TODO calcular targetPosition.y del terreno en conde cae el jugador  

        // Efecto de knockback
        while (elapsedTime < knockbackDuration)
        {
            elapsedTime += Time.deltaTime;
            float progress = elapsedTime / knockbackDuration;

            // Movimiento horizontal (lineal)
            Vector3 horizontalPos = Vector3.Lerp(startPosition, targetPosition, progress);

            // Componente vertical (parábola)
            float verticalPos = Mathf.Sin(progress * Mathf.PI) * knockbackMaxHeight;

            // Aplicar movimiento combinado
            transform.position = new Vector3(horizontalPos.x, startPosition.y + verticalPos, horizontalPos.z);

            // Rotación progresiva
            transform.rotation = Quaternion.Slerp(transform.rotation, targetRotation, knockbackRotationSpeed * Time.deltaTime);

            yield return null;
        }

        // Asegurar posición final correcta
        transform.position = new Vector3(targetPosition.x, startPosition.y, targetPosition.z);

        PI.enabled = false;
        CC.enabled = true;

        isLanding = true;
        isCollision = false;
        isDead = true;
        PlayerDied?.Invoke();
        Audio.LoadClip("Landing");
        Audio.Play(false);
        groundedTimer = 1;
    }

    private Vector3 CalculateMovementFromCamera()
    {
        Vector3 forward = Camera.main.transform.forward;
        Vector3 right = Camera.main.transform.right;
        forward.y = 0;
        right.y = 0;
        forward.Normalize();
        right.Normalize();
        return forward * PI.movement.y + right * PI.movement.x;
    }

    private void ApplyFinalMovement()
    {
        if (CC.enabled)
        {
            CC.Move(totalMovement);
        }
    }

    /*void OnDrawGizmos()
        {
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, Vector3.down * 0.5f);
        } */
}
