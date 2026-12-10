using System.Collections;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

// Pantalla de carga entre escenas: fondo negro, título e obxectivo da escena
// con Cowboy Movie SDF e unha barra de progreso. Créase por código, fóra de
// MainMenuRoot, e sobrevive aos cambios de escena (DontDestroyOnLoad).
public class LoadingScreen : MonoBehaviour
{
    private const string FontPath = "Fonts/Cowboy Movie SDF";
    private static readonly Color Gold = new Color(1f, 0.78f, 0.25f, 1f);

    private static LoadingScreen instance;

    private CanvasGroup group;
    private TMP_Text titleText;
    private TMP_Text objectiveText;
    private RectTransform barFill;
    private Image barFillImage;
    private float progress;

    public static LoadingScreen Get()
    {
        if (instance == null)
        {
            GameObject go = new GameObject("LoadingScreen");
            DontDestroyOnLoad(go);
            instance = go.AddComponent<LoadingScreen>();
            instance.Build();
            go.SetActive(false);
        }
        return instance;
    }

    public bool IsVisible => gameObject.activeSelf;

    private void Build()
    {
        Canvas canvas = gameObject.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = 1000;

        CanvasScaler scaler = gameObject.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920, 1080);
        scaler.matchWidthOrHeight = 0.5f;

        gameObject.AddComponent<GraphicRaycaster>(); // bloquea clics mentres carga
        group = gameObject.AddComponent<CanvasGroup>();
        group.blocksRaycasts = true;

        Image background = CreateRect("Fondo", transform).gameObject.AddComponent<Image>();
        Stretch(background.rectTransform);
        background.color = Color.black;

        TMP_FontAsset font = Resources.Load<TMP_FontAsset>(FontPath);
        if (font == null)
        {
            Debug.LogWarning($"Non se atopou a fonte Resources/{FontPath}");
        }

        titleText = CreateText("Titulo", font, 110, new Vector2(0, 170), new Vector2(1600, 160));
        objectiveText = CreateText("Obxectivo", font, 46, new Vector2(0, -40), new Vector2(1500, 300));
        objectiveText.lineSpacing = 10;

        RectTransform barBack = CreateRect("Barra", transform);
        barBack.anchoredPosition = new Vector2(0, -250);
        barBack.sizeDelta = new Vector2(640, 10);
        Image barBackImage = barBack.gameObject.AddComponent<Image>();
        barBackImage.color = new Color(Gold.r, Gold.g, Gold.b, 0.2f);

        barFill = CreateRect("Recheo", barBack);
        barFill.anchorMin = new Vector2(0, 0);
        barFill.anchorMax = new Vector2(0, 1);
        barFill.pivot = new Vector2(0, 0.5f);
        barFill.anchoredPosition = Vector2.zero;
        barFill.sizeDelta = new Vector2(0, 0);
        barFillImage = barFill.gameObject.AddComponent<Image>();
        barFillImage.color = Gold;
    }

    private TMP_Text CreateText(string name, TMP_FontAsset font, float size, Vector2 position, Vector2 box)
    {
        RectTransform rect = CreateRect(name, transform);
        rect.anchoredPosition = position;
        rect.sizeDelta = box;
        TextMeshProUGUI text = rect.gameObject.AddComponent<TextMeshProUGUI>();
        if (font != null)
        {
            text.font = font;
        }
        text.fontSize = size;
        text.fontStyle |= FontStyles.UpperCase; // Cowboy só ten maiúsculas
        text.color = Gold;
        text.alignment = TextAlignmentOptions.Center;
        text.textWrappingMode = TextWrappingModes.Normal;
        text.raycastTarget = false;
        return text;
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        GameObject go = new GameObject(name, typeof(RectTransform));
        go.transform.SetParent(parent, false);
        return (RectTransform)go.transform;
    }

    private static void Stretch(RectTransform rect)
    {
        rect.anchorMin = Vector2.zero;
        rect.anchorMax = Vector2.one;
        rect.offsetMin = Vector2.zero;
        rect.offsetMax = Vector2.zero;
    }

    public void Show(string title, string objective)
    {
        StopAllCoroutines();
        titleText.text = title;
        objectiveText.text = objective;
        group.alpha = 1f;
        SetProgress(0f);
        gameObject.SetActive(true);
    }

    public void SetProgress(float value)
    {
        progress = Mathf.Clamp01(Mathf.Max(progress, value));
        if (value <= 0f)
        {
            progress = 0f;
        }
        barFill.sizeDelta = new Vector2(((RectTransform)barFill.parent).rect.width * progress, 0);
    }

    private void Update()
    {
        // Latexo suave para que se note que está traballando
        float pulse = 0.75f + 0.25f * Mathf.Sin(Time.unscaledTime * 6f);
        barFillImage.color = new Color(Gold.r, Gold.g, Gold.b, pulse);
    }

    public IEnumerator Hide(float fadeSeconds = 0.4f)
    {
        float start = Time.unscaledTime;
        while (Time.unscaledTime - start < fadeSeconds)
        {
            group.alpha = 1f - (Time.unscaledTime - start) / fadeSeconds;
            yield return null;
        }
        group.alpha = 0f;
        gameObject.SetActive(false);
    }
}
