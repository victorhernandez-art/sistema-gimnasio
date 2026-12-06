using GymWeb.Helpers;
using GymWeb.Models;
using Microsoft.AspNetCore.Mvc;
using Microsoft.EntityFrameworkCore;

namespace GymWeb.Controllers;

public class ReportesController : AuthController
{
    private readonly GymContext _db;
    private readonly IWebHostEnvironment _env;
    private readonly ModuleLicenseService _moduleLicenses;

    public ReportesController(GymContext db, IWebHostEnvironment env, ModuleLicenseService moduleLicenses)
    {
        _db = db;
        _env = env;
        _moduleLicenses = moduleLicenses;
    }

    public async Task<IActionResult> Index()
    {
        ViewData["Title"] = "Reportes";
        ViewBag.BalanceActivo = IsSuperAdmin
            && await _moduleLicenses.IsEnabledAsync("MOD-BALANCE-MENSUAL");
        return View();
    }

    [RequireModule("MOD-BALANCE-MENSUAL")]
    public async Task<IActionResult> Balance(string? mes)
    {
        if (!IsSuperAdmin)
        {
            return RedirectToAction(nameof(Index));
        }

        ViewData["Title"] = "Balance mensual";

        string mesVal = mes ?? DateTime.Today.ToString("yyyy-MM");
        if (!DateTime.TryParseExact(mesVal + "-01", "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var primerDia))
        {
            primerDia = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            mesVal = primerDia.ToString("yyyy-MM");
        }

        DateTime fDesde = primerDia.Date;
        DateTime fHasta = primerDia.AddMonths(1).Date;
        var cultura = new System.Globalization.CultureInfo("es-MX");

        var pagos = await _db.Pagos
            .Include(p => p.IdSocioNavigation)
            .Include(p => p.IdMembresiaNavigation)
            .Where(p => p.FechaCreacion.HasValue &&
                        p.FechaCreacion.Value >= fDesde &&
                        p.FechaCreacion.Value < fHasta &&
                        p.IdEstado == 1)
            .ToListAsync();

        var ventas = await _db.Detallesalida
            .Include(d => d.IdSalidaNavigation)
            .Include(d => d.IdProductoNavigation)
            .Where(d => d.IdSalidaNavigation != null &&
                        d.IdSalidaNavigation.IdEstado == 1 &&
                        d.IdSalidaNavigation.EsCredito != true &&
                        d.IdSalidaNavigation.FechaCreacion.HasValue &&
                        d.IdSalidaNavigation.FechaCreacion.Value >= fDesde &&
                        d.IdSalidaNavigation.FechaCreacion.Value < fHasta)
            .ToListAsync();

        var visitas = await _db.Registros
            .Where(r => r.IdSocio == null &&
                        r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDesde &&
                        r.FechaCreacion.Value < fHasta)
            .ToListAsync();

        var gastos = await _db.Gastos
            .AsNoTracking()
            .Where(g => g.IdEstado == 1 &&
                        g.Fecha >= fDesde &&
                        g.Fecha < fHasta)
            .OrderByDescending(g => g.Fecha)
            .ThenByDescending(g => g.IdGasto)
            .ToListAsync();

        var gastosPorCategoria = gastos
            .GroupBy(g => g.Categoria)
            .Select(g => new { Categoria = g.Key, Total = g.Sum(x => x.Monto) })
            .OrderByDescending(x => x.Total)
            .ToList();

        var gastosPorMetodo = gastos
            .GroupBy(g => g.MetodoPago)
            .Select(g => new { Metodo = g.Key, Total = g.Sum(x => x.Monto) })
            .OrderByDescending(x => x.Total)
            .ToList();

        decimal totalPagos = pagos.Sum(p => p.Monto);
        decimal totalVentas = ventas.Sum(v => (v.PrecioUnitario ?? 0m) * v.Cantidad);
        decimal totalVisitas = visitas.Sum(v => v.PrecioVisita);
        decimal totalIngresos = totalPagos + totalVentas + totalVisitas;
        decimal totalGastos = gastos.Sum(g => g.Monto);

        var ingresosPorMetodo = new[]
        {
            new
            {
                Metodo = "Efectivo",
                Total = pagos.Where(p => string.IsNullOrWhiteSpace(p.MetodoPago) || p.MetodoPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto)
                    + ventas.Where(v => string.IsNullOrWhiteSpace(v.IdSalidaNavigation?.MetodoPago) || v.IdSalidaNavigation.MetodoPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase)).Sum(v => (v.PrecioUnitario ?? 0m) * v.Cantidad)
                    + totalVisitas
            },
            new
            {
                Metodo = "Tarjeta",
                Total = pagos.Where(p => string.Equals(p.MetodoPago, "Tarjeta", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto)
                    + ventas.Where(v => string.Equals(v.IdSalidaNavigation?.MetodoPago, "Tarjeta", StringComparison.OrdinalIgnoreCase)).Sum(v => (v.PrecioUnitario ?? 0m) * v.Cantidad)
            },
            new
            {
                Metodo = "Transferencia",
                Total = pagos.Where(p => string.Equals(p.MetodoPago, "Transferencia", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto)
                    + ventas.Where(v => string.Equals(v.IdSalidaNavigation?.MetodoPago, "Transferencia", StringComparison.OrdinalIgnoreCase)).Sum(v => (v.PrecioUnitario ?? 0m) * v.Cantidad)
            }
        };

        ViewBag.Mes = mesVal;
        ViewBag.MesDisplay = primerDia.ToString("MMMM yyyy", cultura);
        ViewBag.Pagos = pagos;
        ViewBag.Ventas = ventas;
        ViewBag.Visitas = visitas;
        ViewBag.Gastos = gastos;
        ViewBag.TotalPagos = totalPagos;
        ViewBag.TotalVentas = totalVentas;
        ViewBag.TotalVisitas = totalVisitas;
        ViewBag.TotalIngresos = totalIngresos;
        ViewBag.TotalGastos = totalGastos;
        ViewBag.TotalNeto = totalIngresos - totalGastos;
        ViewBag.GastosPorCategoria = gastosPorCategoria;
        ViewBag.GastosPorMetodo = gastosPorMetodo;
        ViewBag.IngresosPorMetodo = ingresosPorMetodo;
        return View();
    }

    [RequireModule("MOD-BALANCE-MENSUAL")]
    public async Task<IActionResult> ExportarBalance(string? mes)
    {
        if (!IsSuperAdmin)
        {
            return RedirectToAction(nameof(Index));
        }

        string mesVal = mes ?? DateTime.Today.ToString("yyyy-MM");
        if (!DateTime.TryParseExact(mesVal + "-01", "yyyy-MM-dd",
            System.Globalization.CultureInfo.InvariantCulture,
            System.Globalization.DateTimeStyles.None, out var primerDia))
        {
            primerDia = new DateTime(DateTime.Today.Year, DateTime.Today.Month, 1);
            mesVal = primerDia.ToString("yyyy-MM");
        }

        DateTime fDesde = primerDia.Date;
        DateTime fHasta = primerDia.AddMonths(1).Date;
        var cultura = new System.Globalization.CultureInfo("es-MX");

        var pagos = await _db.Pagos
            .Include(p => p.IdSocioNavigation)
            .Include(p => p.IdMembresiaNavigation)
            .Where(p => p.FechaCreacion.HasValue &&
                        p.FechaCreacion.Value >= fDesde &&
                        p.FechaCreacion.Value < fHasta &&
                        p.IdEstado == 1)
            .OrderBy(p => p.FechaCreacion)
            .ToListAsync();

        var ventas = await _db.Detallesalida
            .Include(d => d.IdSalidaNavigation)
            .Include(d => d.IdProductoNavigation)
            .Where(d => d.IdSalidaNavigation != null &&
                        d.IdSalidaNavigation.IdEstado == 1 &&
                        d.IdSalidaNavigation.EsCredito != true &&
                        d.IdSalidaNavigation.FechaCreacion.HasValue &&
                        d.IdSalidaNavigation.FechaCreacion.Value >= fDesde &&
                        d.IdSalidaNavigation.FechaCreacion.Value < fHasta)
            .OrderBy(d => d.IdSalidaNavigation!.FechaCreacion)
            .ToListAsync();

        var visitas = await _db.Registros
            .Where(r => r.IdSocio == null &&
                        r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDesde &&
                        r.FechaCreacion.Value < fHasta)
            .OrderBy(r => r.FechaCreacion)
            .ToListAsync();

        var gastos = await _db.Gastos
            .AsNoTracking()
            .Where(g => g.IdEstado == 1 &&
                        g.Fecha >= fDesde &&
                        g.Fecha < fHasta)
            .OrderBy(g => g.Fecha)
            .ToListAsync();

        decimal totalPagos = pagos.Sum(p => p.Monto);
        decimal totalVentas = ventas.Sum(v => (v.PrecioUnitario ?? 0m) * v.Cantidad);
        decimal totalVisitas = visitas.Sum(v => v.PrecioVisita);
        decimal totalIngresos = totalPagos + totalVentas + totalVisitas;
        decimal totalGastos = gastos.Sum(g => g.Monto);
        decimal totalNeto = totalIngresos - totalGastos;

        var cfg = await _db.Configuracions.FirstOrDefaultAsync();
        string gymNombre = !string.IsNullOrWhiteSpace(cfg?.NombreGimnacio)
            ? cfg.NombreGimnacio
            : AppSettings.GymNombre;
        byte[]? logoBytes = await ExcelReportHelper.GetLogoBytesAsync(_db, _env);

        string periodoLabel = primerDia.ToString("MMMM yyyy", cultura);
        byte[] xlsxBytes = ExcelReportHelper.GenerarBalanceMensualXlsx(
            periodoLabel,
            gymNombre,
            logoBytes,
            totalPagos,
            totalVentas,
            totalVisitas,
            totalIngresos,
            totalGastos,
            totalNeto,
            gastos,
            pagos,
            ventas,
            visitas);

        return File(
            xlsxBytes,
            "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet",
            $"balance_mensual_{mesVal}.xlsx");
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireModule("MOD-BALANCE-MENSUAL")]
    public async Task<IActionResult> AgregarGasto(
        DateTime fecha,
        string concepto,
        string? categoria,
        decimal monto,
        string? metodoPago,
        string? notas,
        string? mes)
    {
        if (!IsSuperAdmin)
        {
            TempData["Error"] = "Solo el SuperAdministrador puede registrar gastos.";
            return RedirectToAction(nameof(Balance), new { mes });
        }
        if (fecha == DateTime.MinValue)
            fecha = DateTime.Today;
        if (string.IsNullOrWhiteSpace(concepto))
        {
            TempData["Error"] = "El concepto del gasto es obligatorio.";
            return RedirectToAction(nameof(Balance), new { mes });
        }
        if (monto <= 0)
        {
            TempData["Error"] = "El monto del gasto debe ser mayor a cero.";
            return RedirectToAction(nameof(Balance), new { mes });
        }
        if (!string.IsNullOrWhiteSpace(mes) &&
            DateTime.TryParseExact(mes + "-01", "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var mesSeleccionado))
        {
            if (fecha.Year != mesSeleccionado.Year || fecha.Month != mesSeleccionado.Month)
            {
                TempData["Error"] = $"La fecha del gasto debe pertenecer al mes seleccionado ({mesSeleccionado:MMMM yyyy}).";
                return RedirectToAction(nameof(Balance), new { mes });
            }
        }

        _db.Gastos.Add(new Gasto
        {
            Fecha = fecha.Date,
            Concepto = concepto.Trim(),
            Categoria = string.IsNullOrWhiteSpace(categoria) ? "Otro" : categoria.Trim(),
            Monto = decimal.Round(monto, 2),
            MetodoPago = string.IsNullOrWhiteSpace(metodoPago) ? "Efectivo" : metodoPago.Trim(),
            Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim(),
            IdEstado = 1,
            IdUsuarioCreo = UsuarioId,
            FechaCreacion = DateTime.Now
        });
        await _db.SaveChangesAsync();
        TempData["Success"] = "Gasto registrado correctamente.";
        return RedirectToAction(nameof(Balance), new { mes = mes ?? fecha.ToString("yyyy-MM") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireModule("MOD-BALANCE-MENSUAL")]
    public async Task<IActionResult> EditarGasto(
        int id,
        DateTime fecha,
        string concepto,
        string? categoria,
        decimal monto,
        string? metodoPago,
        string? notas,
        string? mes)
    {
        if (!IsSuperAdmin)
        {
            TempData["Error"] = "Solo el SuperAdministrador puede editar gastos.";
            return RedirectToAction(nameof(Balance), new { mes });
        }
        if (string.IsNullOrWhiteSpace(concepto))
        {
            TempData["Error"] = "El concepto del gasto es obligatorio.";
            return RedirectToAction(nameof(Balance), new { mes });
        }
        if (monto <= 0)
        {
            TempData["Error"] = "El monto del gasto debe ser mayor a cero.";
            return RedirectToAction(nameof(Balance), new { mes });
        }

        var gasto = await _db.Gastos.FirstOrDefaultAsync(g => g.IdGasto == id && g.IdEstado == 1);
        if (gasto == null)
        {
            TempData["Error"] = "No se encontró el gasto.";
            return RedirectToAction(nameof(Balance), new { mes });
        }

        if (!string.IsNullOrWhiteSpace(mes) &&
            DateTime.TryParseExact(mes + "-01", "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var mesSeleccionado))
        {
            if (fecha.Year != mesSeleccionado.Year || fecha.Month != mesSeleccionado.Month)
            {
                TempData["Error"] = $"La fecha del gasto debe pertenecer al mes seleccionado ({mesSeleccionado:MMMM yyyy}).";
                return RedirectToAction(nameof(Balance), new { mes });
            }
        }

        gasto.Fecha = fecha.Date;
        gasto.Concepto = concepto.Trim();
        gasto.Categoria = string.IsNullOrWhiteSpace(categoria) ? "Otro" : categoria.Trim();
        gasto.Monto = decimal.Round(monto, 2);
        gasto.MetodoPago = string.IsNullOrWhiteSpace(metodoPago) ? "Efectivo" : metodoPago.Trim();
        gasto.Notas = string.IsNullOrWhiteSpace(notas) ? null : notas.Trim();

        await _db.SaveChangesAsync();
        TempData["Success"] = "Gasto actualizado correctamente.";
        return RedirectToAction(nameof(Balance), new { mes = mes ?? gasto.Fecha.ToString("yyyy-MM") });
    }

    [HttpPost]
    [ValidateAntiForgeryToken]
    [RequireModule("MOD-BALANCE-MENSUAL")]
    public async Task<IActionResult> EliminarGasto(int id, string? mes)
    {
        if (!IsSuperAdmin)
        {
            TempData["Error"] = "Solo el SuperAdministrador puede eliminar gastos.";
            return RedirectToAction(nameof(Balance), new { mes });
        }
        var gasto = await _db.Gastos.FirstOrDefaultAsync(g => g.IdGasto == id);
        if (gasto == null)
        {
            TempData["Error"] = "No se encontró el gasto.";
            return RedirectToAction(nameof(Balance), new { mes });
        }

        gasto.IdEstado = 0;
        await _db.SaveChangesAsync();
        TempData["Success"] = "Gasto eliminado.";
        return RedirectToAction(nameof(Balance), new { mes = mes ?? gasto.Fecha.ToString("yyyy-MM") });
    }

    public async Task<IActionResult> Visitas(DateTime? desde, DateTime? hasta)
    {
        ViewData["Title"] = "Reporte de Visitas";
        DateTime fDesde = (desde ?? DateTime.Today.AddMonths(-1)).Date;
        DateTime fHasta = (hasta ?? DateTime.Today).Date.AddDays(1);
        ViewBag.Desde = (desde ?? DateTime.Today.AddMonths(-1)).ToString("yyyy-MM-dd");
        ViewBag.Hasta = (hasta ?? DateTime.Today).ToString("yyyy-MM-dd");
        var list = await _db.Registros
            .Include(r => r.IdSocioNavigation)
            .Where(r => r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDesde &&
                        r.FechaCreacion.Value < fHasta)
            .OrderByDescending(r => r.FechaCreacion)
            .ToListAsync();
        return View(list);
    }

    private async Task<decimal> ObtenerPrecioVisitaDiaAsync()
    {
        var todasMembresias = await _db.Membresia
            .Where(m => m.IdEstado == 1)
            .OrderByDescending(m => m.FechaCreacion)
            .ThenByDescending(m => m.IdMembresia)
            .ToListAsync();

        var memVisita = todasMembresias.FirstOrDefault(m => 
            !string.IsNullOrWhiteSpace(m.Nombre) && 
            (m.Nombre.Contains("visita", StringComparison.OrdinalIgnoreCase) || 
             m.Nombre.Contains("día", StringComparison.OrdinalIgnoreCase) || 
             m.Nombre.Contains("dia", StringComparison.OrdinalIgnoreCase)));

        if (memVisita != null && memVisita.Precio.HasValue && memVisita.Precio.Value > 0)
            return memVisita.Precio.Value;

        var mem1Dia = todasMembresias.FirstOrDefault(m => m.Meses == 1 && m.Precio.HasValue && m.Precio.Value > 0);
        if (mem1Dia != null)
            return mem1Dia.Precio!.Value;

        var config = await _db.Configuracions.FirstOrDefaultAsync();
        return config?.PrecioVisita ?? 0m;
    }

    public async Task<IActionResult> CorteDia(DateTime? fecha, string? mes, string modo = "dia")
    {
        ViewData["Title"] = "Corte del Período";
        string mesVal = mes ?? DateTime.Today.ToString("yyyy-MM");
        DateTime desde, hasta;
        if (modo == "mes")
        {
            if (DateTime.TryParseExact(mesVal + "-01", "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var primerDia))
            { desde = primerDia; hasta = primerDia.AddMonths(1).AddDays(-1); }
            else { desde = hasta = DateTime.Today; }
        }
        else { modo = "dia"; desde = hasta = fecha ?? DateTime.Today; }

        var esCultura = new System.Globalization.CultureInfo("es-MX");
        ViewBag.Modo         = modo;
        ViewBag.Mes          = mesVal;
        ViewBag.Fecha        = desde.ToString("yyyy-MM-dd");
        ViewBag.FechaDisplay = modo == "mes" ? desde.ToString("MMMM yyyy", esCultura) : desde.ToString("dd/MM/yyyy");

        var precioVisita = await ObtenerPrecioVisitaDiaAsync();
        ViewBag.PrecioConfig = modo == "dia" ? precioVisita : 0m;

        DateTime fDesde = desde.Date;
        DateTime fHasta = hasta.Date.AddDays(1);

        var ventas = await _db.Detallesalida
            .Include(d => d.IdProductoNavigation)
            .Include(d => d.IdSalidaNavigation)
            .Where(d => d.IdSalidaNavigation != null &&
                        d.IdSalidaNavigation.IdEstado == 1 &&
                        d.IdSalidaNavigation.FechaCreacion.HasValue &&
                        d.IdSalidaNavigation.FechaCreacion.Value >= fDesde &&
                        d.IdSalidaNavigation.FechaCreacion.Value < fHasta)
            .OrderBy(d => d.IdSalidaNavigation!.FechaCreacion)
            .ToListAsync();

        var visitas = await _db.Registros
            .Where(r => r.IdSocio == null &&
                        r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDesde &&
                        r.FechaCreacion.Value < fHasta)
            .OrderBy(r => r.FechaCreacion)
            .ToListAsync();

        var pagos = await _db.Pagos
            .Include(p => p.IdSocioNavigation)
            .Include(p => p.IdMembresiaNavigation)
            .Where(p => p.FechaCreacion.HasValue &&
                        p.FechaCreacion.Value >= fDesde &&
                        p.FechaCreacion.Value < fHasta)
            .OrderBy(p => p.FechaCreacion)
            .ToListAsync();

        ViewBag.Ventas  = ventas;
        ViewBag.Visitas = visitas;
        ViewBag.Pagos   = pagos;
        return View();
    }

    public async Task<IActionResult> ExportarVisitas(
        DateTime? desde,
        DateTime? hasta,
        string tipoAcceso = "todos",
        bool colHora = true,
        bool colMonto = true)
    {
        DateTime fDesde = (desde ?? DateTime.Today.AddMonths(-1)).Date;
        DateTime fHasta = (hasta ?? DateTime.Today).Date.AddDays(1);

        var query = _db.Registros
            .Include(r => r.IdSocioNavigation)
            .Where(r => r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDesde &&
                        r.FechaCreacion.Value < fHasta);

        string tNorm = (tipoAcceso ?? "todos").Trim().ToLowerInvariant();
        if (tNorm == "socios") query = query.Where(r => r.IdSocio != null);
        else if (tNorm == "visitas_dia") query = query.Where(r => r.IdSocio == null);

        var list = await query.OrderByDescending(r => r.FechaCreacion).ToListAsync();
        string periodoLabel = $"{fDesde:dd/MM/yyyy} al {fHasta.AddDays(-1):dd/MM/yyyy}";

        var opts = new VisitasExportOptions
        {
            TipoAcceso = tNorm,
            IncluirHora = colHora,
            IncluirMonto = colMonto
        };

        var cfg = await _db.Configuracions.FirstOrDefaultAsync();
        string gymNombre = !string.IsNullOrWhiteSpace(cfg?.NombreGimnacio) ? cfg.NombreGimnacio : AppSettings.GymNombre;
        byte[]? logoBytes = await ExcelReportHelper.GetLogoBytesAsync(_db, _env);

        var xlsxBytes = ExcelReportHelper.GenerarVisitasGeneralXlsx(list, periodoLabel, gymNombre, logoBytes, opts);
        return File(xlsxBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"visitas_{DateTime.Today:yyyyMMdd}.xlsx");
    }

    public async Task<IActionResult> ExportarCorte(
        DateTime? fecha,
        string? mes,
        string modo = "dia",
        string formato = "excel",
        DateTime? desdeRango = null,
        DateTime? hastaRango = null,
        string metodoFiltro = "todos",
        bool incArqueo = true,
        bool incVisitas = true,
        bool incVentas = true,
        bool incGanancia = false,
        bool incPagos = true)
    {
        string mesVal = mes ?? DateTime.Today.ToString("yyyy-MM");
        DateTime desde, hasta;
        if (modo == "rango" && desdeRango.HasValue && hastaRango.HasValue && desdeRango.Value.Date <= hastaRango.Value.Date)
        {
            desde = desdeRango.Value.Date;
            hasta = hastaRango.Value.Date;
        }
        else if (modo == "mes")
        {
            if (DateTime.TryParseExact(mesVal + "-01", "yyyy-MM-dd",
                System.Globalization.CultureInfo.InvariantCulture,
                System.Globalization.DateTimeStyles.None, out var primerDia))
            { desde = primerDia; hasta = primerDia.AddMonths(1).AddDays(-1); }
            else { desde = hasta = DateTime.Today; }
        }
        else { modo = "dia"; desde = hasta = fecha ?? DateTime.Today; }

        DateTime fDesde = desde.Date;
        DateTime fHasta = hasta.Date.AddDays(1);

        var ventas = await _db.Detallesalida
            .Include(d => d.IdProductoNavigation)
            .Include(d => d.IdSalidaNavigation)
            .Where(d => d.IdSalidaNavigation != null &&
                        d.IdSalidaNavigation.IdEstado == 1 &&
                        d.IdSalidaNavigation.FechaCreacion.HasValue &&
                        d.IdSalidaNavigation.FechaCreacion.Value >= fDesde &&
                        d.IdSalidaNavigation.FechaCreacion.Value < fHasta)
            .OrderBy(d => d.IdSalidaNavigation!.FechaCreacion).ToListAsync();

        var visitas = await _db.Registros
            .Where(r => r.IdSocio == null &&
                        r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDesde &&
                        r.FechaCreacion.Value < fHasta)
            .OrderBy(r => r.FechaCreacion).ToListAsync();

        var pagos = await _db.Pagos
            .Include(p => p.IdSocioNavigation)
            .Include(p => p.IdMembresiaNavigation)
            .Where(p => p.FechaCreacion.HasValue &&
                        p.FechaCreacion.Value >= fDesde &&
                        p.FechaCreacion.Value < fHasta)
            .OrderBy(p => p.FechaCreacion).ToListAsync();

        string mFiltro = (metodoFiltro ?? "todos").Trim();
        if (!string.IsNullOrWhiteSpace(mFiltro) && !mFiltro.Equals("todos", StringComparison.OrdinalIgnoreCase))
        {
            if (!mFiltro.Equals("Efectivo", StringComparison.OrdinalIgnoreCase))
            {
                visitas = new List<Registro>(); // Las visitas de día son efectivo
            }
            ventas = ventas.Where(v => v.IdSalidaNavigation?.EsCredito != true &&
                string.Equals(v.IdSalidaNavigation?.MetodoPago ?? "Efectivo", mFiltro, StringComparison.OrdinalIgnoreCase)).ToList();
            pagos = pagos.Where(p => string.Equals(p.MetodoPago ?? "Efectivo", mFiltro, StringComparison.OrdinalIgnoreCase)).ToList();
        }

        var esCultura = new System.Globalization.CultureInfo("es-MX");
        string periodo = modo switch
        {
            "mes"   => desde.ToString("MMMM_yyyy", esCultura),
            "rango" => $"{desde:yyyyMMdd}_al_{hasta:yyyyMMdd}",
            _       => desde.ToString("yyyyMMdd")
        };
        string periodoLabel = modo switch
        {
            "mes"   => desde.ToString("MMMM yyyy", esCultura),
            "rango" => $"{desde:dd/MM/yyyy} al {hasta:dd/MM/yyyy}",
            _       => desde.ToString("dd/MM/yyyy")
        };
        if (!mFiltro.Equals("todos", StringComparison.OrdinalIgnoreCase))
        {
            periodoLabel += $" (Solo {mFiltro})";
        }
        string tipoCorte = modo == "mes" ? "Mes" : (modo == "rango" ? "Período" : "Día");
        decimal totVisitas = visitas.Sum(v => v.PrecioVisita);
        decimal totVentasContado = ventas.Where(d => d.IdSalidaNavigation?.EsCredito != true).Sum(d => (d.PrecioUnitario ?? 0) * d.Cantidad);
        decimal totVentasCredito = ventas.Where(d => d.IdSalidaNavigation?.EsCredito == true).Sum(d => (d.PrecioUnitario ?? 0) * d.Cantidad);
        decimal totPagos   = pagos.Sum(p => p.Monto);
        decimal totGeneral = totVisitas + totVentasContado + totPagos;

        // Si solicitan formato CSV plano tradicional
        if (string.Equals(formato, "csv", StringComparison.OrdinalIgnoreCase))
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("Corte del " + tipoCorte + ": " + periodoLabel);
            sb.AppendLine();
            sb.AppendLine("VISITAS DE DÍA");
            sb.AppendLine("Fecha,Hora,Visitante,Monto");
            foreach (var v in visitas)
            {
                string vf = v.FechaCreacion?.ToString("dd/MM/yyyy") ?? "";
                string vh = v.FechaCreacion?.ToString("HH:mm") ?? "";
                sb.AppendLine(vf + "," + vh + "," + CsvEsc(v.NombreVisita) + "," + v.PrecioVisita.ToString("N2"));
            }
            sb.AppendLine("SUBTOTAL," + totVisitas.ToString("N2"));
            sb.AppendLine();
            sb.AppendLine("VENTAS DE PRODUCTOS");
            sb.AppendLine("Fecha,Hora,Producto,Método,Cantidad,Total,Ganancia");
            foreach (var d in ventas)
            {
                string vf   = d.IdSalidaNavigation?.FechaCreacion?.ToString("dd/MM/yyyy") ?? "";
                string vh   = d.IdSalidaNavigation?.FechaCreacion?.ToString("HH:mm") ?? "";
                bool esCredito = d.IdSalidaNavigation?.EsCredito == true;
                string metodo = esCredito ? "A Crédito" : "Contado";
                decimal tot = (d.PrecioUnitario ?? 0) * d.Cantidad;
                decimal gan = ((d.PrecioUnitario ?? 0) - (d.IdProductoNavigation?.Costo ?? 0)) * d.Cantidad;
                sb.AppendLine(vf + "," + vh + "," + CsvEsc(d.IdProductoNavigation?.Nombre) + "," + metodo + "," + d.Cantidad + "," + tot.ToString("N2") + "," + gan.ToString("N2"));
            }
            sb.AppendLine("SUBTOTAL EN CAJA (CONTADO)," + totVentasContado.ToString("N2"));
            if (totVentasCredito > 0)
            {
                sb.AppendLine("SUBTOTAL A CRÉDITO (NO SUMA A CAJA)," + totVentasCredito.ToString("N2"));
            }
            sb.AppendLine();
            sb.AppendLine("PAGOS DE MEMBRESÍAS");
            sb.AppendLine("Fecha,Hora,Socio,Plan,Método,Monto");
            foreach (var p in pagos)
            {
                string pf     = p.FechaCreacion?.ToString("dd/MM/yyyy") ?? "";
                string ph     = p.FechaCreacion?.ToString("HH:mm") ?? "";
                string nombre = p.IdSocioNavigation != null
                    ? p.IdSocioNavigation.Nombre + " " + p.IdSocioNavigation.Paterno : "";
                string plan   = p.IdMembresiaNavigation?.Nombre ?? (!string.IsNullOrWhiteSpace(p.Notas) ? p.Notas : "Abono / Cobro");
                sb.AppendLine(pf + "," + ph + "," + CsvEsc(nombre) + "," + CsvEsc(plan) + "," + CsvEsc(p.MetodoPago) + "," + p.Monto.ToString("N2"));
            }
            sb.AppendLine("SUBTOTAL," + totPagos.ToString("N2"));
            sb.AppendLine();
            sb.AppendLine("TOTAL GENERAL EN CAJA," + totGeneral.ToString("N2"));

            var bytes = new System.Text.UTF8Encoding(true).GetBytes(sb.ToString());
            return File(bytes, "text/csv", "corte_" + periodo + ".csv");
        }

        // ========================================================
        // FORMATO PROFESIONAL EXCEL (.xlsx) CON LOGO NATIVO
        // ========================================================
        var opts = new CorteExportOptions
        {
            MetodoFiltro = mFiltro,
            IncluirArqueoMetodos = incArqueo,
            IncluirVisitas = incVisitas,
            IncluirVentas = incVentas,
            IncluirGananciaProductos = IsSuperAdmin && incGanancia,
            IncluirPagosMembresias = incPagos
        };

        var cfg = await _db.Configuracions.FirstOrDefaultAsync();
        string gymNombre = !string.IsNullOrWhiteSpace(cfg?.NombreGimnacio) ? cfg.NombreGimnacio : AppSettings.GymNombre;
        byte[]? logoBytes = await ExcelReportHelper.GetLogoBytesAsync(_db, _env);

        var xlsxBytes = ExcelReportHelper.GenerarCorteXlsx(visitas, ventas, pagos, gymNombre, tipoCorte, periodoLabel, logoBytes, opts);
        return File(xlsxBytes, "application/vnd.openxmlformats-officedocument.spreadsheetml.sheet", $"corte_{periodo}.xlsx");
    }

    private static string CsvEsc(string? s) => s == null ? "" : "\"" + s.Replace("\"", "\"\"") + "\"";

    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> AplicarPrecio(DateTime fecha, decimal precio)
    {
        if (precio <= 0)
        {
            TempData["Error"] = "El precio en Configuración es $0.00. Primero configure el precio de visita de día.";
            return RedirectToAction(nameof(CorteDia), new { fecha = fecha.ToString("yyyy-MM-dd") });
        }
        DateTime fDia = fecha.Date;
        DateTime fDiaSig = fecha.Date.AddDays(1);
        var visitas = await _db.Registros
            .Where(r => r.IdSocio == null &&
                        r.FechaCreacion.HasValue &&
                        r.FechaCreacion.Value >= fDia &&
                        r.FechaCreacion.Value < fDiaSig &&
                        r.PrecioVisita == 0)
            .ToListAsync();
        if (!visitas.Any())
        {
            TempData["Info"] = "Todas las visitas del día ya tienen precio asignado.";
            return RedirectToAction(nameof(CorteDia), new { fecha = fecha.ToString("yyyy-MM-dd") });
        }
        foreach (var v in visitas) v.PrecioVisita = precio;
        await _db.SaveChangesAsync();
        TempData["Success"] = $"Se actualizaron {visitas.Count} visita(s) a ${precio:N2} c/u — Total: ${visitas.Count * precio:N2}";
        return RedirectToAction(nameof(CorteDia), new { fecha = fecha.ToString("yyyy-MM-dd") });
    }

    public async Task<IActionResult> Asistencia(int? idSocio, DateTime? desde, DateTime? hasta)
    {
        ViewData["Title"] = "Asistencia por Socio";
        DateTime dtDesde = (desde ?? DateTime.Today.AddMonths(-1)).Date;
        DateTime dtHasta = (hasta ?? DateTime.Today).Date.AddDays(1);

        ViewBag.Desde = (desde ?? DateTime.Today.AddMonths(-1)).ToString("yyyy-MM-dd");
        ViewBag.Hasta = (hasta ?? DateTime.Today).ToString("yyyy-MM-dd");

        var socios = await _db.Socios.Where(s => s.IdEstado == 1)
            .OrderBy(s => s.Paterno).ThenBy(s => s.Nombre).ToListAsync();
        ViewBag.Socios = socios;
        ViewBag.IdSocio = idSocio;

        List<GymWeb.Models.Registro> registros = new();
        GymWeb.Models.Socio? socioSel = null;
        if (idSocio.HasValue)
        {
            socioSel = await _db.Socios.FindAsync(idSocio.Value);
            registros = await _db.Registros
                .Where(r => r.IdSocio == idSocio.Value &&
                            r.FechaCreacion.HasValue &&
                            r.FechaCreacion.Value >= dtDesde &&
                            r.FechaCreacion.Value < dtHasta)
                .OrderByDescending(r => r.FechaCreacion)
                .ToListAsync();
        }
        ViewBag.SocioSel = socioSel;
        return View(registros);
    }

    // ── OBTENER FECHAS YA ASISTIDAS DEL SOCIO (PARA EL CALENDARIO INTERACTIVO) ──
    [HttpGet]
    public async Task<IActionResult> ObtenerFechasAsistidas(int idSocio, int anio, int mes)
    {
        try
        {
            var dInicio = new DateTime(anio, mes, 1);
            var dFin = dInicio.AddMonths(1);
            var fechas = await _db.Registros
                .Where(r => r.IdSocio == idSocio && r.FechaCreacion.HasValue &&
                            r.FechaCreacion.Value >= dInicio && r.FechaCreacion.Value < dFin)
                .Select(r => r.FechaCreacion!.Value.ToString("yyyy-MM-dd"))
                .Distinct()
                .ToListAsync();

            return Json(new { ok = true, fechas });
        }
        catch (Exception ex)
        {
            return Json(new { ok = false, error = ex.Message, fechas = new List<string>() });
        }
    }

    // ── REGISTRAR ASISTENCIA MANUAL / HISTÓRICA (FECHAS PASADAS) ──
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> RegistrarAsistenciaManual(
        int idSocio,
        string modo, // "calendario" | "rango" | "individual"
        List<string>? fechasSeleccionadas,
        DateTime? fechaIndividual,
        string? horaEntrada,
        DateTime? fechaDesde,
        DateTime? fechaHasta,
        List<int>? diasSemana,
        string? desdeFiltro,
        string? hastaFiltro)
    {
        var socio = await _db.Socios.FindAsync(idSocio);
        if (socio == null)
        {
            TempData["Error"] = "Socio no encontrado.";
            return RedirectToAction(nameof(Asistencia), new { idSocio, desde = desdeFiltro, hasta = hastaFiltro });
        }

        TimeSpan hora = new TimeSpan(8, 0, 0); // 08:00 default
        if (!string.IsNullOrWhiteSpace(horaEntrada) && TimeSpan.TryParse(horaEntrada, out var parsedHora))
        {
            hora = parsedHora;
        }

        int agregadas = 0;
        int omitidasExistentes = 0;
        DateTime? minFechaAgregada = null;
        DateTime? maxFechaAgregada = null;

        if (modo == "calendario" || (fechasSeleccionadas != null && fechasSeleccionadas.Any()))
        {
            if (fechasSeleccionadas == null || !fechasSeleccionadas.Any())
            {
                TempData["Error"] = "Debes marcar al menos una fecha en el calendario.";
                return RedirectToAction(nameof(Asistencia), new { idSocio, desde = desdeFiltro, hasta = hastaFiltro });
            }

            var parsedDates = new List<DateTime>();
            foreach (var fStr in fechasSeleccionadas)
            {
                if (DateTime.TryParse(fStr, out var d))
                {
                    parsedDates.Add(d.Date);
                }
            }

            if (!parsedDates.Any())
            {
                TempData["Error"] = "Las fechas seleccionadas no tienen un formato válido.";
                return RedirectToAction(nameof(Asistencia), new { idSocio, desde = desdeFiltro, hasta = hastaFiltro });
            }

            var dMin = parsedDates.Min();
            var dMax = parsedDates.Max().AddDays(1);

            var existentes = await _db.Registros
                .Where(r => r.IdSocio == idSocio && r.FechaCreacion.HasValue &&
                            r.FechaCreacion.Value >= dMin && r.FechaCreacion.Value < dMax)
                .Select(r => r.FechaCreacion!.Value.Date)
                .ToListAsync();

            var hashExistentes = new HashSet<DateTime>(existentes);
            var nuevosRegistros = new List<Registro>();

            foreach (var f in parsedDates.Distinct().OrderBy(d => d))
            {
                if (hashExistentes.Contains(f))
                {
                    omitidasExistentes++;
                }
                else
                {
                    nuevosRegistros.Add(new Registro
                    {
                        IdSocio = idSocio,
                        FechaCreacion = f.Add(hora),
                        PrecioVisita = 0m
                    });
                    hashExistentes.Add(f);
                    agregadas++;

                    if (!minFechaAgregada.HasValue || f < minFechaAgregada.Value) minFechaAgregada = f;
                    if (!maxFechaAgregada.HasValue || f > maxFechaAgregada.Value) maxFechaAgregada = f;
                }
            }

            if (nuevosRegistros.Any())
            {
                _db.Registros.AddRange(nuevosRegistros);
                await _db.SaveChangesAsync();
            }
        }
        else if (modo == "individual")
        {
            if (!fechaIndividual.HasValue)
            {
                TempData["Error"] = "Debe especificar la fecha de asistencia.";
                return RedirectToAction(nameof(Asistencia), new { idSocio, desde = desdeFiltro, hasta = hastaFiltro });
            }

            var dtFinal = fechaIndividual.Value.Date.Add(hora);
            var dtMin = dtFinal.Date;
            var dtMax = dtMin.AddDays(1);

            bool yaExiste = await _db.Registros.AnyAsync(r => r.IdSocio == idSocio &&
                                                             r.FechaCreacion.HasValue &&
                                                             r.FechaCreacion.Value >= dtMin &&
                                                             r.FechaCreacion.Value < dtMax);

            if (yaExiste)
            {
                TempData["Warning"] = $"El socio ya contaba con una asistencia registrada el día {dtFinal:dd/MM/yyyy}.";
            }
            else
            {
                _db.Registros.Add(new Registro
                {
                    IdSocio = idSocio,
                    FechaCreacion = dtFinal,
                    PrecioVisita = 0m
                });
                await _db.SaveChangesAsync();
                agregadas++;
                minFechaAgregada = dtMin;
                maxFechaAgregada = dtMin;
            }
        }
        else // modo rango semanal
        {
            if (!fechaDesde.HasValue || !fechaHasta.HasValue || fechaDesde.Value > fechaHasta.Value)
            {
                TempData["Error"] = "El rango de fechas no es válido.";
                return RedirectToAction(nameof(Asistencia), new { idSocio, desde = desdeFiltro, hasta = hastaFiltro });
            }

            if (diasSemana == null || !diasSemana.Any())
            {
                TempData["Error"] = "Seleccione al menos un día de la semana.";
                return RedirectToAction(nameof(Asistencia), new { idSocio, desde = desdeFiltro, hasta = hastaFiltro });
            }

            var dInicio = fechaDesde.Value.Date;
            var dFin = fechaHasta.Value.Date.AddDays(1);

            var existentes = await _db.Registros
                .Where(r => r.IdSocio == idSocio && r.FechaCreacion.HasValue &&
                            r.FechaCreacion.Value >= dInicio && r.FechaCreacion.Value < dFin)
                .Select(r => r.FechaCreacion!.Value.Date)
                .ToListAsync();

            var hashExistentes = new HashSet<DateTime>(existentes);
            var nuevosRegistros = new List<Registro>();

            for (var curr = fechaDesde.Value.Date; curr <= fechaHasta.Value.Date; curr = curr.AddDays(1))
            {
                int dow = (int)curr.DayOfWeek;
                if (diasSemana.Contains(dow))
                {
                    if (hashExistentes.Contains(curr))
                    {
                        omitidasExistentes++;
                    }
                    else
                    {
                        nuevosRegistros.Add(new Registro
                        {
                            IdSocio = idSocio,
                            FechaCreacion = curr.Add(hora),
                            PrecioVisita = 0m
                        });
                        hashExistentes.Add(curr);
                        agregadas++;

                        if (!minFechaAgregada.HasValue || curr < minFechaAgregada.Value) minFechaAgregada = curr;
                        if (!maxFechaAgregada.HasValue || curr > maxFechaAgregada.Value) maxFechaAgregada = curr;
                    }
                }
            }

            if (nuevosRegistros.Any())
            {
                _db.Registros.AddRange(nuevosRegistros);
                await _db.SaveChangesAsync();
            }
        }

        if (agregadas > 0)
        {
            string msg = $"Se registraron exitosamente {agregadas} asistencia(s) para {socio.NombreCompleto}.";
            if (omitidasExistentes > 0)
                msg += $" ({omitidasExistentes} fecha(s) ya contaban con registro previo).";
            TempData["Success"] = msg;
        }
        else if (omitidasExistentes > 0)
        {
            TempData["Warning"] = "Las fechas seleccionadas ya contaban con asistencia registrada previa.";
        }

        LiveSyncService.NotifyVisitasChanged();

        string fDesde = desdeFiltro ?? "";
        string fHasta = hastaFiltro ?? "";
        if (minFechaAgregada.HasValue)
        {
            if (string.IsNullOrWhiteSpace(fDesde) || minFechaAgregada.Value < DateTime.Parse(fDesde))
            {
                fDesde = minFechaAgregada.Value.ToString("yyyy-MM-dd");
            }
        }
        if (maxFechaAgregada.HasValue)
        {
            if (string.IsNullOrWhiteSpace(fHasta) || maxFechaAgregada.Value > DateTime.Parse(fHasta))
            {
                fHasta = maxFechaAgregada.Value.ToString("yyyy-MM-dd");
            }
        }

        return RedirectToAction(nameof(Asistencia), new { idSocio, desde = fDesde, hasta = fHasta });
    }

    // ── ELIMINAR ASISTENCIA ERRÓNEA ──
    [HttpPost]
    [ValidateAntiForgeryToken]
    public async Task<IActionResult> EliminarAsistencia(int idRegistro, int idSocio, string? desde, string? hasta)
    {
        var reg = await _db.Registros.FindAsync(idRegistro);
        if (reg != null && reg.IdSocio == idSocio)
        {
            _db.Registros.Remove(reg);
            await _db.SaveChangesAsync();
            TempData["Success"] = "Asistencia eliminada correctamente.";
            LiveSyncService.NotifyVisitasChanged();
        }
        else
        {
            TempData["Error"] = "No se pudo encontrar el registro de asistencia.";
        }
        return RedirectToAction(nameof(Asistencia), new { idSocio, desde, hasta });
    }
}
