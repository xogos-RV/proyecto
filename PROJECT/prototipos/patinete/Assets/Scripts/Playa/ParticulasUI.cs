using System.Collections.Generic;
using UnityEngine;
using UnityEngine.UI;

// Pequeno sistema de partículas para UI (Canvas en Overlay, onde non se ven os ParticleSystem):
// chispas, fume... Cada partícula é unha Image reutilizada. Coordenadas locais ao RectTransform.
public class ParticulasUI : MonoBehaviour
{
    public struct Config
    {
        public int cantidade;
        public float angMin, angMax;        // graos (0 = dereita, 90 = arriba)
        public float velMin, velMax;        // píxeles / s
        public float vidaMin, vidaMax;      // s
        public float tam0, tam1;            // tamaño inicial e final (px; nas raias é a grosura)
        public float gravidade;             // px / s² (negativa = cae)
        public float freo;                  // perda de velocidade por segundo (0 = nada)
        public float espallamento;          // radio de nacemento
        public Color cor0, cor1;
        public bool raia;                   // alongada na dirección da velocidade
        public Sprite sprite;
    }

    private class P
    {
        public Image img;
        public Vector2 pos, vel;
        public float idade, vida, tam0, tam1, grav, freo;
        public Color c0, c1;
        public bool raia;
    }

    private readonly List<P> vivas = new List<P>();
    private readonly Stack<Image> libres = new Stack<Image>();

    public int Vivas => vivas.Count;

    public void Emitir(Vector2 pos, Config c)
    {
        for (int i = 0; i < c.cantidade; i++)
        {
            if (vivas.Count > 400) return;
            P p = new P();
            p.img = libres.Count > 0 ? libres.Pop() : CrearImaxe();
            p.img.gameObject.SetActive(true);
            p.img.sprite = c.sprite != null ? c.sprite : UIPraia.Branco;
            float ang = Random.Range(c.angMin, c.angMax) * Mathf.Deg2Rad;
            float v = Random.Range(c.velMin, c.velMax);
            p.vel = new Vector2(Mathf.Cos(ang), Mathf.Sin(ang)) * v;
            p.pos = pos + Random.insideUnitCircle * c.espallamento;
            p.vida = Random.Range(c.vidaMin, c.vidaMax);
            p.tam0 = c.tam0 * Random.Range(0.75f, 1.25f);
            p.tam1 = c.tam1 * Random.Range(0.75f, 1.25f);
            p.grav = c.gravidade;
            p.freo = c.freo;
            p.c0 = c.cor0;
            p.c1 = c.cor1;
            p.raia = c.raia;
            Pon(p);
            vivas.Add(p);
        }
    }

    public void Limpar()
    {
        foreach (P p in vivas)
        {
            if (p.img == null) continue;
            p.img.gameObject.SetActive(false);
            libres.Push(p.img);
        }
        vivas.Clear();
    }

    private void OnDisable()
    {
        Limpar();
    }

    private Image CrearImaxe()
    {
        Image img = UIPraia.CrearImaxe(transform, "P", UIPraia.Branco, Color.white, new Vector2(0.5f, 0.5f), Vector2.zero, new Vector2(8f, 8f));
        return img;
    }

    private void Update()
    {
        float dt = Time.deltaTime;
        if (dt <= 0f) return;
        for (int i = vivas.Count - 1; i >= 0; i--)
        {
            P p = vivas[i];
            p.idade += dt;
            if (p.idade >= p.vida || p.img == null)
            {
                if (p.img != null)
                {
                    p.img.gameObject.SetActive(false);
                    libres.Push(p.img);
                }
                vivas.RemoveAt(i);
                continue;
            }
            p.vel += new Vector2(0f, p.grav) * dt;
            if (p.freo > 0f) p.vel *= Mathf.Max(0f, 1f - p.freo * dt);
            p.pos += p.vel * dt;
            Pon(p);
        }
    }

    private static void Pon(P p)
    {
        float k = Mathf.Clamp01(p.idade / p.vida);
        float tam = Mathf.Lerp(p.tam0, p.tam1, k);
        RectTransform rt = p.img.rectTransform;
        rt.anchoredPosition = p.pos;
        if (p.raia)
        {
            float v = p.vel.magnitude;
            rt.sizeDelta = new Vector2(Mathf.Max(tam, tam * 1.2f + v * 0.035f), tam);
            rt.localRotation = Quaternion.Euler(0f, 0f, Mathf.Atan2(p.vel.y, p.vel.x) * Mathf.Rad2Deg);
        }
        else
        {
            rt.sizeDelta = new Vector2(tam, tam);
            rt.localRotation = Quaternion.identity;
        }
        p.img.color = Color.Lerp(p.c0, p.c1, k);
    }
}
