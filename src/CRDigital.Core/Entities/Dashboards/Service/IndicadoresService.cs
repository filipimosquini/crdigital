namespace CRDigital.Core.Entities.Dashboards.Service;

public static class IndicadoresService
{
    public static double? Numero(string? texto)
    {
        return double.TryParse(texto?.Replace(',', '.'), System.Globalization.NumberStyles.Float,
            System.Globalization.CultureInfo.InvariantCulture, out var valor) && double.IsFinite(valor)
            ? valor : null;
    }

    public static string? Cor(string nome, double? valor, double? verde, double? amarelo)
    {
        if (valor is null || verde is null || amarelo is null)
        {
            return null;
        }

        if (nome.Equals("OEE", StringComparison.OrdinalIgnoreCase))
        {
            return valor >= verde ? "VERDE" : valor >= amarelo ? "AMARELO" : "VERMELHO";
        }

        return valor <= verde ? "VERDE" : valor <= amarelo ? "AMARELO" : "VERMELHO";
    }
}
