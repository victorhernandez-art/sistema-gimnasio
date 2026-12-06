namespace GymWeb.Models;

public class LicenciaModulo
{
    public int IdLicenciaModulo { get; set; }
    public string Modulo { get; set; } = "";
    public string PcId { get; set; } = "";
    public string ClaveActivacion { get; set; } = "";
    public DateTime FechaActivacion { get; set; }
    public DateTime? FechaExpiracion { get; set; }
    public bool Activo { get; set; } = true;
}
