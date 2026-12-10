using System.Collections;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.InputSystem;

// Navegación entre o menú (Main) e as escenas de xogo, que se cargan en aditivo.
// - A cámara e o AudioListener que están activos non se apagan ata que a escena
//   nova xa ten os seus: así non hai ningún fotograma sen cámara.
// - Mentres carga sae unha pantalla de carga co obxectivo da escena.
// - O progreso gárdase ao cambiar de escena e ao volver ao menú.
public class SceneController : MonoBehaviour
{
    private static SceneController instance;

    // Mentres un minixogo usa Escape / B para saír (p. ex. romper o saco) non se abre a pausa
    public static bool PausaBloqueada { get; set; }

    [Tooltip("Segundos mínimos que se ve a pantalla de carga, para poder ler o obxectivo")]
    [SerializeField] private float minLoadingSeconds = 2f;

    // Componentes clave
    private AudioListener menuAudioListener;
    private AudioListener gameAudioListener;
    private Camera menuCamera;
    private Camera gameCamera;

    // Referencias a obxectos
    private GameObject mainMenuRoot;
    private GameObject eventSystem;

    // Estados
    private Scene gameScene;
    private Scene previousGameScene;
    private string loadingSceneName;
    private bool isGamePaused = false;
    private bool isTransitioning = false;

    private bool HasGameScene => gameScene.IsValid() && gameScene.isLoaded;

    private void Awake()
    {
        // Implementación Singleton
        if (instance == null)
        {
            instance = this;
            DontDestroyOnLoad(gameObject);
            InitializeReferences();
            ProgressService.Load();
        }
        else
        {
            Destroy(gameObject);
        }
    }

    private void InitializeReferences()
    {
        // Busca os obxectos clave por nome
        mainMenuRoot = GameObject.Find("MainMenuRoot");
        eventSystem = GameObject.Find("EventSystem");

        if (mainMenuRoot == null)
        {
            Debug.LogError("No se encontró MainMenuRoot en la escena");
        }

        menuCamera = Camera.main;
        if (menuCamera == null && mainMenuRoot != null)
        {
            menuCamera = mainMenuRoot.GetComponentInChildren<Camera>(true);
        }

        // O AudioListener do menú pode estar na cámara ou neste mesmo obxecto
        menuAudioListener = menuCamera != null ? menuCamera.GetComponent<AudioListener>() : null;
        if (menuAudioListener == null)
        {
            menuAudioListener = GetComponent<AudioListener>();
        }
        if (menuAudioListener == null && mainMenuRoot != null)
        {
            menuAudioListener = mainMenuRoot.GetComponentInChildren<AudioListener>(true);
        }

        if (menuAudioListener != null)
            menuAudioListener.enabled = true;
    }

    // Pausa: Escape ou Start do mando alternan; B (botón leste) do mando volve á partida
    private void Update()
    {
        if (!HasGameScene || isTransitioning || PausaBloqueada)
        {
            return;
        }

        Gamepad pad = Gamepad.current;
        bool toggle = Input.GetKeyDown(KeyCode.Escape)
            || (pad != null && pad.startButton.wasPressedThisFrame);
        bool back = isGamePaused && pad != null && pad.buttonEast.wasPressedThisFrame;

        if (toggle)
        {
            if (isGamePaused)
                ResumeGame();
            else
                PauseGame();
        }
        else if (back)
        {
            ResumeGame();
        }
    }

    // Desde o menú: carga a escena de xogo, ou continúa se xa hai unha en pausa
    public void LoadGameScene(string sceneName)
    {
        if (isTransitioning)
        {
            return;
        }

        if (HasGameScene)
        {
            ResumeGame();
            return;
        }

        StartCoroutine(TransitionTo(sceneName));
    }

    // Desde unha escena de xogo a outra (p. ex. o portal da praia ao reparto)
    public void ChangeGameScene(string sceneName)
    {
        if (isTransitioning)
        {
            return;
        }

        StartCoroutine(TransitionTo(sceneName));
    }

    private IEnumerator TransitionTo(string sceneName)
    {
        isTransitioning = true;
        ProgressService.SaveIfDirty(0f);

        LoadingScreen loading = LoadingScreen.Get();
        loading.Show(SceneObjectives.Title(sceneName), SceneObjectives.Objective(sceneName));
        float start = Time.unscaledTime;

        // A escena anterior queda conxelada debaixo da pantalla de carga
        Time.timeScale = 0;
        yield return null; // un fotograma para que se pinte a pantalla de carga

        previousGameScene = gameScene;
        loadingSceneName = sceneName;
        SceneManager.sceneLoaded += OnGameSceneLoaded;

        AsyncOperation asyncLoad = SceneManager.LoadSceneAsync(sceneName, LoadSceneMode.Additive);
        if (asyncLoad == null)
        {
            SceneManager.sceneLoaded -= OnGameSceneLoaded;
            Debug.LogError($"Non se puido cargar a escena '{sceneName}'. Está en Build Settings?");
            Time.timeScale = 1;
            yield return loading.Hide();
            isTransitioning = false;
            yield break;
        }

        while (!asyncLoad.isDone)
        {
            loading.SetProgress(asyncLoad.progress * 0.8f);
            yield return null;
        }

        // Descarga a escena de xogo anterior (a súa cámara xa está apagada)
        if (previousGameScene.IsValid() && previousGameScene.isLoaded)
        {
            AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(previousGameScene);
            while (asyncUnload != null && !asyncUnload.isDone)
            {
                loading.SetProgress(0.8f + asyncUnload.progress * 0.2f);
                yield return null;
            }
        }
        previousGameScene = default;
        loading.SetProgress(1f);

        Time.timeScale = 1;
        isGamePaused = false;

        while (Time.unscaledTime - start < minLoadingSeconds)
        {
            yield return null;
        }

        yield return loading.Hide();
        isTransitioning = false;
    }

    // Chámase xusto ao activarse a escena nova, despois dos seus Awake e antes dos Start:
    // a cámara nova xa existe, así que aquí se cambia de cámara e de AudioListener sen oco,
    // e o que se instancie durante a partida queda na escena de xogo e descárgase con ela.
    private void OnGameSceneLoaded(Scene scene, LoadSceneMode mode)
    {
        if (mode != LoadSceneMode.Additive || scene.name != loadingSceneName)
        {
            return;
        }

        SceneManager.sceneLoaded -= OnGameSceneLoaded;
        SceneManager.SetActiveScene(scene);
        gameScene = scene;

        Camera newCamera = FindCameraInScene(scene);
        AudioListener newListener = newCamera != null ? newCamera.GetComponent<AudioListener>() : null;
        if (newListener == null)
        {
            newListener = FindObjectInScene<AudioListener>(scene);
        }

        // Apaga o anterior: menú ou escena de xogo previa
        if (menuAudioListener != null) menuAudioListener.enabled = false;
        if (menuCamera != null) menuCamera.enabled = false;
        if (gameAudioListener != null) gameAudioListener.enabled = false;
        if (gameCamera != null) gameCamera.enabled = false;
        if (mainMenuRoot != null) mainMenuRoot.SetActive(false);

        // Activa o novo
        gameCamera = newCamera;
        gameAudioListener = newListener;
        if (gameCamera != null) gameCamera.enabled = true;
        if (gameAudioListener != null) gameAudioListener.enabled = true;

        if (gameCamera == null)
        {
            Debug.LogWarning($"A escena '{scene.name}' non ten cámara");
        }
    }

    private void PauseGame()
    {
        Time.timeScale = 0;
        isGamePaused = true;
        ProgressService.SaveIfDirty(0f);

        // Activa componentes del menú
        if (menuAudioListener != null) menuAudioListener.enabled = true;
        if (menuCamera != null) menuCamera.enabled = true;

        // Desactiva componentes del juego
        if (gameAudioListener != null) gameAudioListener.enabled = false;
        if (gameCamera != null) gameCamera.enabled = false;

        // Muestra el menú
        if (mainMenuRoot != null)
            mainMenuRoot.SetActive(true);
    }

    private void ResumeGame()
    {
        Time.timeScale = 1;
        isGamePaused = false;

        // Activa componentes del juego antes de apagar los del menú
        if (gameCamera != null) gameCamera.enabled = true;
        if (gameAudioListener != null) gameAudioListener.enabled = true;

        // Desactiva componentes del menú
        if (menuAudioListener != null) menuAudioListener.enabled = false;
        if (menuCamera != null) menuCamera.enabled = false;

        // Oculta el menú
        if (mainMenuRoot != null)
            mainMenuRoot.SetActive(false);
    }

    // Fin de partida: muestra el menú y descarga la escena de juego (con su HUD)
    public void ReturnToMenu()
    {
        if (isTransitioning || !HasGameScene)
        {
            return;
        }

        StartCoroutine(UnloadGameScene());
    }

    private IEnumerator UnloadGameScene()
    {
        isTransitioning = true;
        ProgressService.SaveIfDirty(0f);

        Scene sceneToUnload = gameScene;
        gameScene = default;

        Time.timeScale = 1;
        isGamePaused = false;
        Cursor.visible = true;
        Cursor.lockState = CursorLockMode.None;

        // Activa componentes del menú antes de apagar los del juego
        if (menuCamera != null) menuCamera.enabled = true;
        if (gameAudioListener != null) gameAudioListener.enabled = false;
        if (menuAudioListener != null) menuAudioListener.enabled = true;
        gameCamera = null;
        gameAudioListener = null;

        // Muestra el menú
        if (mainMenuRoot != null)
        {
            mainMenuRoot.SetActive(true);
            SceneManager.SetActiveScene(mainMenuRoot.scene);
        }

        if (sceneToUnload.IsValid() && sceneToUnload.isLoaded)
        {
            AsyncOperation asyncUnload = SceneManager.UnloadSceneAsync(sceneToUnload);
            while (asyncUnload != null && !asyncUnload.isDone)
            {
                yield return null;
            }
        }

        // Ao descargarse, o GameManager garda o que quedase pendente
        ProgressService.SaveIfDirty(0f);
        isTransitioning = false;
    }

    // A cámara principal da escena: a etiquetada MainCamera e activa, se a hai
    private Camera FindCameraInScene(Scene scene)
    {
        Camera fallback = null;
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            foreach (Camera cam in obj.GetComponentsInChildren<Camera>(true))
            {
                if (cam.CompareTag("MainCamera") && cam.gameObject.activeInHierarchy)
                    return cam;
                if (fallback == null && cam.gameObject.activeInHierarchy)
                    fallback = cam;
            }
        }
        return fallback != null ? fallback : FindObjectInScene<Camera>(scene);
    }

    private T FindObjectInScene<T>(Scene scene) where T : Component
    {
        foreach (GameObject obj in scene.GetRootGameObjects())
        {
            T component = obj.GetComponentInChildren<T>(true);
            if (component != null)
                return component;
        }
        return null;
    }
}
