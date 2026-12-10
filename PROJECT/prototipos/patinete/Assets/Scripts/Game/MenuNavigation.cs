using UnityEngine;
using UnityEngine.EventSystems;
using UnityEngine.UI;
using System.Collections.Generic;

// Menú principal (e de pausa). A navegación faina o EventSystem co
// InputSystemUIInputModule, así funciona igual con teclado (frechas / Intro),
// mando (stick esquerdo e cruceta, botón sur para aceptar) e rato.
// - Sempre hai un botón seleccionado ao abrir o menú e ao volver a el.
// - O rato selecciona ao pasar por riba, pero nunca deixa a selección baleira.
// - O Selector (a man) segue ao botón seleccionado.
public class MenuNavigation : MonoBehaviour
{
    private RectTransform selector;
    private List<RectTransform> menuOptions;
    private List<Button> menuButtons;
    private int currentIndex = 0;

    private AudioSource audioSource;
    private AudioClip backgroundMusic;
    private AudioClip changeOptionSound;
    private AudioClip selectSound;

    private void Awake()
    {
        selector = GameObject.FindGameObjectWithTag("Selector").GetComponent<RectTransform>();
        Transform buttonsParent = transform.Find("Buttons");
        menuOptions = new List<RectTransform>();
        menuButtons = new List<Button>();

        foreach (Transform child in buttonsParent)
        {
            if (child.TryGetComponent<RectTransform>(out var option))
            {
                menuOptions.Add(option);
                menuButtons.Add(child.GetComponent<Button>());
            }
        }

        ConfigureButtons();

        // Inicializa AudioSource
        audioSource = gameObject.AddComponent<AudioSource>();
        audioSource.loop = true;

        // Carga los archivos de audio desde Resources
        backgroundMusic = Resources.Load<AudioClip>("Audio/invierno");
        changeOptionSound = Resources.Load<AudioClip>("Audio/FX/Landing");
        selectSound = Resources.Load<AudioClip>("Audio/FX/Bell");

        // Reproduce la música de fondo
        if (backgroundMusic != null)
        {
            audioSource.clip = backgroundMusic;
            audioSource.Play();
        }
        else
        {
            Debug.LogError("No se encontró invierno.mp3 en Resources/Audio");
        }

        UpdateSelectorPosition();
    }

    // Navegación explícita arriba/abaixo (circular) e clic que executa a opción.
    // Substitúe o onClick gardado na escena (apuntaba a un obxecto baleiro)
    private void ConfigureButtons()
    {
        int n = menuButtons.Count;
        for (int i = 0; i < n; i++)
        {
            Button button = menuButtons[i];
            if (button == null) continue;

            Navigation nav = new Navigation
            {
                mode = Navigation.Mode.Explicit,
                selectOnUp = menuButtons[(i - 1 + n) % n],
                selectOnDown = menuButtons[(i + 1) % n]
            };
            button.navigation = nav;

            int index = i;
            button.onClick = new Button.ButtonClickedEvent();
            button.onClick.AddListener(() => Submit(index));
        }
    }

    private void OnEnable()
    {
        SelectCurrent();
    }

    private void Update()
    {
        EventSystem es = EventSystem.current;
        if (es == null || menuButtons.Count == 0) return;

        // O rato selecciona o botón que ten debaixo
        Vector2? mouse = MousePosition();
        if (mouse.HasValue && MouseMoved(mouse.Value))
        {
            for (int i = 0; i < menuOptions.Count; i++)
            {
                if (RectTransformUtility.RectangleContainsScreenPoint(menuOptions[i], mouse.Value, UICamera()))
                {
                    if (es.currentSelectedGameObject != menuOptions[i].gameObject)
                        es.SetSelectedGameObject(menuOptions[i].gameObject);
                    break;
                }
            }
        }

        GameObject selected = es.currentSelectedGameObject;
        int index = selected != null ? menuOptions.FindIndex(o => o.gameObject == selected) : -1;

        if (index < 0)
        {
            // Un clic fóra ou outro panel deixou a selección baleira: recupérase
            SelectCurrent();
            return;
        }

        if (index != currentIndex)
        {
            currentIndex = index;
            UpdateSelectorPosition();
            PlaySound(changeOptionSound);
        }
    }

    private Camera UICamera()
    {
        Canvas canvas = GetComponentInParent<Canvas>();
        if (canvas == null || canvas.renderMode == RenderMode.ScreenSpaceOverlay) return null;
        return canvas.worldCamera;
    }

    private Vector2 lastMouse = new Vector2(float.NaN, float.NaN);

    private bool MouseMoved(Vector2 pos)
    {
        bool moved = !float.IsNaN(lastMouse.x) && (pos - lastMouse).sqrMagnitude > 0.5f;
        lastMouse = pos;
        return moved;
    }

    private static Vector2? MousePosition()
    {
#if ENABLE_INPUT_SYSTEM
        var mouse = UnityEngine.InputSystem.Mouse.current;
        if (mouse != null) return mouse.position.ReadValue();
#endif
        return null;
    }

    private void SelectCurrent()
    {
        if (menuOptions == null || menuOptions.Count == 0) return;
        currentIndex = Mathf.Clamp(currentIndex, 0, menuOptions.Count - 1);
        EventSystem es = EventSystem.current;
        if (es != null)
        {
            es.SetSelectedGameObject(menuOptions[currentIndex].gameObject);
        }
        UpdateSelectorPosition();
    }

    private void UpdateSelectorPosition()
    {
        if (menuOptions.Count == 0 || selector == null) return;
        Vector2 optionPosition = menuOptions[currentIndex].anchoredPosition;
        selector.anchoredPosition = new Vector2(
            optionPosition.x - 100f,
            optionPosition.y
        );
    }

    // Aceptar (Intro, botón sur do mando ou clic)
    private void Submit(int index)
    {
        currentIndex = index;
        UpdateSelectorPosition();
        PlaySound(selectSound);
        OnSelectOption();
    }

    private void OnSelectOption()
    {
        string selectedButtonName = menuOptions[currentIndex].name;

        switch (selectedButtonName)
        {
            case "Play":
                FindAnyObjectByType<SceneController>().LoadGameScene("Playa");
                break;
            case "Exit":
                #if UNITY_EDITOR
                UnityEditor.EditorApplication.isPlaying = false;
                #else
                Application.Quit();
                #endif
                break;
        }
    }

    private void PlaySound(AudioClip clip)
    {
        if (clip != null)
        {
            audioSource.PlayOneShot(clip);
        }
        else
        {
            Debug.LogError("No se encontró el archivo de audio del menú");
        }
    }
}
