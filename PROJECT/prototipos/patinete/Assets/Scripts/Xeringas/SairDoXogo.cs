using UnityEngine;

// Pecha o xogo (v20). No Editor para o Play; na build pecha a aplicación.
// Úsase no título do arcade (ESC / B) e na pausa (Q / Y).
public static class SairDoXogo
{
    public static void Sair()
    {
        Time.timeScale = 1f;
        AudioListener.pause = false;
#if UNITY_EDITOR
        var t = System.Type.GetType("UnityEditor.EditorApplication, UnityEditor");
        if (t != null) { t.GetProperty("isPlaying").SetValue(null, false); return; }
#endif
        Application.Quit();
    }
}
