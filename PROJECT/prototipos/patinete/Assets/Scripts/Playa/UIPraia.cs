using System.Collections.Generic;
using TMPro;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

// Axudas para crear UI e efectos en código (saco, minixogo da navalla...).
// Fonte: toda a UI usa Cowboy Movie SDF (a mesma do menú). O asset é estático e leva o xogo de
// caracteres completo (ASCII, letras galegas, €...), así que non se modifica en execución.
public static class UIPraia
{
    private static TMP_FontAsset cowboy;
    private static Sprite branco;
    private static readonly Dictionary<string, Sprite> cache = new Dictionary<string, Sprite>();

    public static TMP_FontAsset Liberation => TMP_Settings.defaultFontAsset;

    public static TMP_FontAsset Cowboy
    {
        get
        {
            if (cowboy == null) cowboy = Resources.Load<TMP_FontAsset>("Fonts/Cowboy Movie SDF");
            return cowboy;
        }
    }

    // A fonte do xogo (Cowboy; só se non se atopa, a de TMP por defecto)
    public static TMP_FontAsset Fonte => Cowboy != null ? Cowboy : Liberation;

    public static void PorTexto(TMP_Text t, string texto, bool preferirCowboy)
    {
        if (t == null) return;
        TMP_FontAsset f = Fonte;
        if (f != null && t.font != f) t.font = f;
        t.fontStyle |= FontStyles.UpperCase; // Cowboy só ten maiúsculas (as minúsculas están baleiras no TTF)
        t.text = texto;
    }

    public static Sprite Branco
    {
        get
        {
            if (branco == null)
            {
                Texture2D tex = new Texture2D(4, 4, TextureFormat.RGBA32, false);
                Color[] px = new Color[16];
                for (int i = 0; i < 16; i++) px[i] = Color.white;
                tex.SetPixels(px);
                tex.Apply();
                branco = Sprite.Create(tex, new Rect(0, 0, 4, 4), new Vector2(0.5f, 0.5f));
            }
            return branco;
        }
    }

    public static Sprite Circulo(int tam = 128, float suavidade = 0.9f, bool anel = false)
    {
        string k = "c" + tam + "_" + suavidade + "_" + anel;
        if (!cache.TryGetValue(k, out Sprite s) || s == null)
        {
            Texture2D tex = TexturaCirculo(tam, suavidade, anel);
            s = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
            cache[k] = s;
        }
        return s;
    }

    // Gota (de sangue): círculo abaixo e punta arriba
    public static Sprite Gota(int tam = 128)
    {
        string k = "gota" + tam;
        if (!cache.TryGetValue(k, out Sprite s) || s == null)
        {
            Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
            tex.wrapMode = TextureWrapMode.Clamp;
            float r = tam * 0.3f;
            Vector2 c = new Vector2(tam * 0.5f, r + 2f);
            float puntaY = tam - 2f;
            for (int y = 0; y < tam; y++)
            {
                for (int x = 0; x < tam; x++)
                {
                    Vector2 p = new Vector2(x + 0.5f, y + 0.5f);
                    float d = Vector2.Distance(p, c) - r;
                    if (p.y > c.y)
                    {
                        // ancho que se estreita ata a punta
                        float k01 = Mathf.Clamp01((p.y - c.y) / (puntaY - c.y));
                        float ancho = r * Mathf.Sqrt(1f - k01) * (1f - k01 * 0.15f);
                        d = Mathf.Min(d, Mathf.Abs(p.x - c.x) - ancho);
                    }
                    float a = Mathf.Clamp01(0.5f - d);
                    tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
                }
            }
            tex.Apply();
            s = Sprite.Create(tex, new Rect(0, 0, tam, tam), new Vector2(0.5f, 0.5f));
            cache[k] = s;
        }
        return s;
    }

    public static Texture2D TexturaCirculo(int tam, float suavidade, bool anel)
    {
        Texture2D tex = new Texture2D(tam, tam, TextureFormat.RGBA32, false);
        tex.wrapMode = TextureWrapMode.Clamp;
        float r = tam * 0.5f;
        for (int y = 0; y < tam; y++)
        {
            for (int x = 0; x < tam; x++)
            {
                float d = Vector2.Distance(new Vector2(x + 0.5f, y + 0.5f), new Vector2(r, r)) / r;
                float a = Mathf.Clamp01((1f - d) / Mathf.Max(0.01f, 1f - suavidade));
                if (anel) a *= Mathf.Clamp01((d - 0.8f) / 0.06f);
                tex.SetPixel(x, y, new Color(1f, 1f, 1f, a));
            }
        }
        tex.Apply();
        return tex;
    }

    public static Canvas CrearCanvas(string nome, int orde, Scene escena)
    {
        GameObject go = new GameObject(nome);
        if (escena.IsValid()) SceneManager.MoveGameObjectToScene(go, escena);
        Canvas canvas = go.AddComponent<Canvas>();
        canvas.renderMode = RenderMode.ScreenSpaceOverlay;
        canvas.sortingOrder = orde;
        CanvasScaler scaler = go.AddComponent<CanvasScaler>();
        scaler.uiScaleMode = CanvasScaler.ScaleMode.ScaleWithScreenSize;
        scaler.referenceResolution = new Vector2(1920f, 1080f);
        scaler.matchWidthOrHeight = 0.5f;
        return canvas;
    }

    public static RectTransform CrearRect(Transform pai, string nome, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        GameObject go = new GameObject(nome, typeof(RectTransform));
        go.transform.SetParent(pai, false);
        RectTransform rt = (RectTransform)go.transform;
        rt.anchorMin = rt.anchorMax = ancla;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = pos;
        rt.sizeDelta = tam;
        return rt;
    }

    public static Image CrearImaxe(Transform pai, string nome, Sprite sprite, Color cor, Vector2 ancla, Vector2 pos, Vector2 tam)
    {
        RectTransform rt = CrearRect(pai, nome, ancla, pos, tam);
        Image img = rt.gameObject.AddComponent<Image>();
        img.sprite = sprite != null ? sprite : Branco;
        img.color = cor;
        img.raycastTarget = false;
        return img;
    }

    public static TextMeshProUGUI CrearTexto(Transform pai, string nome, string texto, float tam, Color cor,
        bool preferirCowboy, Vector2 ancla, Vector2 pos, Vector2 caixa)
    {
        RectTransform rt = CrearRect(pai, nome, ancla, pos, caixa);
        TextMeshProUGUI t = rt.gameObject.AddComponent<TextMeshProUGUI>();
        t.raycastTarget = false;
        t.textWrappingMode = TextWrappingModes.NoWrap;
        t.alignment = TextAlignmentOptions.Center;
        t.fontSize = tam;
        t.color = cor;
        PorTexto(t, texto, preferirCowboy);
        return t;
    }

    public static Material MaterialParticulas(Texture2D tex)
    {
        Shader sh = Shader.Find("Universal Render Pipeline/Particles/Unlit");
        if (sh == null) sh = Shader.Find("Sprites/Default");
        Material m = new Material(sh);
        m.mainTexture = tex;
        if (m.HasProperty("_BaseMap")) m.SetTexture("_BaseMap", tex);
        if (m.HasProperty("_BaseColor")) m.SetColor("_BaseColor", Color.white);
        if (m.HasProperty("_Surface")) { m.SetFloat("_Surface", 1f); m.SetFloat("_Blend", 0f); }
        m.SetOverrideTag("RenderType", "Transparent");
        m.SetInt("_SrcBlend", (int)UnityEngine.Rendering.BlendMode.SrcAlpha);
        m.SetInt("_DstBlend", (int)UnityEngine.Rendering.BlendMode.OneMinusSrcAlpha);
        m.SetInt("_ZWrite", 0);
        m.EnableKeyword("_SURFACE_TYPE_TRANSPARENT");
        m.renderQueue = 3100;
        return m;
    }
}
