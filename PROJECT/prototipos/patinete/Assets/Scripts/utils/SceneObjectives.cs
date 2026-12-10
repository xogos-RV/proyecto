// Título e obxectivo de cada escena de xogo, para a pantalla de carga.
// Só maiúsculas e sen tiles: Cowboy Movie SDF non ten rasterizadas
// as minúsculas nin as vogais acentuadas (saen en branco).
public static class SceneObjectives
{
    public static string Title(string sceneName)
    {
        switch (sceneName)
        {
            case "Playa": return "A PRAIA";
            case "Patinete": return "O REPARTO";
            default: return sceneName.ToUpperInvariant();
        }
    }

    public static string Objective(string sceneName)
    {
        switch (sceneName)
        {
            case "Playa":
                return "RECOLLE AMEIXAS NA AREA.\nMINIMO " + FormatKgUpper(ProgressService.KgObjetivoPlaya)
                    + " PARA VENDER NO REPARTO.\nCANTAS MAIS, MELLOR.\nCRUZA O PORTAL PARA IR AO REPARTO.";
            case "Patinete":
                return "REPARTE AS AMEIXAS EN PATINETE.\nLEVAS " + FormatKgUpper(ProgressService.CollectedKg) + ".";
            default:
                return string.Empty;
        }
    }

    private static string FormatKgUpper(float kg)
    {
        // 1 KG, 1,245 KG
        string text = ProgressService.FormatKg(kg).ToUpperInvariant();
        return text.Replace(",000 ", " ");
    }
}
