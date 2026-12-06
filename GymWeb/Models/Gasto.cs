namespace GymWeb.Models;

public class Gasto
{
    public int IdGasto { get; set; }
    public DateTime Fecha { get; set; }
    public string Concepto { get; set; } = "";
    public string Categoria { get; set; } = "Otro";
    public decimal Monto { get; set; }
    public string MetodoPago { get; set; } = "Efectivo";
    public string? Notas { get; set; }
    public int IdEstado { get; set; } = 1;
    public int? IdUsuarioCreo { get; set; }
    public DateTime FechaCreacion { get; set; } = DateTime.Now;
}
