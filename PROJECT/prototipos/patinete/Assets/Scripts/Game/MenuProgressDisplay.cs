using TMPro;
using UnityEngine;

// Opcional: pon este compoñente nun TMP_Text do menú para amosar o progreso gardado.
// Refréscase cada vez que se activa (ao abrir o menú e ao volver a el).
// Con Cowboy Movie SDF usar só maiúsculas sen tiles nin Ñ nin €.
public class MenuProgressDisplay : MonoBehaviour
{
    public TMP_Text texto;
    [Tooltip("{0} = kg de ameixas, {1} = diñeiro")]
    public string formato = "AMEIXAS {0}    CARTOS {1}";

    private void OnEnable()
    {
        ProgressService.Changed += Refresh;
        Refresh();
    }

    private void OnDisable()
    {
        ProgressService.Changed -= Refresh;
    }

    public void Refresh()
    {
        if (texto == null)
        {
            texto = GetComponent<TMP_Text>();
        }

        if (texto == null)
        {
            return;
        }

        texto.text = string.Format(formato,
            ProgressService.FormatKg(ProgressService.CollectedKg).ToUpperInvariant(),
            ProgressService.FormatMoney(ProgressService.MoneyCents).Replace("€", "EUR"));
    }
}
