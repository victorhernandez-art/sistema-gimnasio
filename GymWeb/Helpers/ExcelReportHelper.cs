using ClosedXML.Excel;
using GymWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace GymWeb.Helpers;

public class SociosExportOptions
{
    public string Filtro { get; set; } = "todos"; // todos | activos | inactivos | vigentes | vencidos
    public string Orden { get; set; } = "alfabetico"; // alfabetico | clave | vencimiento
    public bool IncluirDocumento { get; set; } = true;
    public bool IncluirTelefono { get; set; } = true;
    public bool IncluirEstado { get; set; } = true;
    public bool IncluirPlan { get; set; } = true;
    public bool IncluirVigencia { get; set; } = true;
    public bool IncluirDeuda { get; set; } = false;
    public bool IncluirObservaciones { get; set; } = false;
}

public class DeudoresExportOptions
{
    public string TipoDeuda { get; set; } = "todas"; // todas | membresias | productos
    public string Orden { get; set; } = "mayor_deuda"; // mayor_deuda | alfabetico | clave
    public bool IncluirDocumento { get; set; } = false;
    public bool IncluirTelefono { get; set; } = true;
    public bool IncluirPlanVigencia { get; set; } = true;
}

public class CorteExportOptions
{
    public string MetodoFiltro { get; set; } = "todos"; // todos | Efectivo | Transferencia | Tarjeta
    public bool IncluirArqueoMetodos { get; set; } = true;
    public bool IncluirVisitas { get; set; } = true;
    public bool IncluirVentas { get; set; } = true;
    public bool IncluirGananciaProductos { get; set; } = false;
    public bool IncluirPagosMembresias { get; set; } = true;
}

public class PagosExportOptions
{
    public bool IncluirResumenMetodos { get; set; } = true;
    public bool IncluirPlan { get; set; } = true;
    public bool IncluirMetodo { get; set; } = true;
    public bool IncluirCajero { get; set; } = false;
    public bool IncluirNotas { get; set; } = true;
}

public class VisitasExportOptions
{
    public string TipoAcceso { get; set; } = "todos"; // todos | socios | visitas_dia
    public bool IncluirHora { get; set; } = true;
    public bool IncluirMonto { get; set; } = true;
}

public class AsistenciaSocioExportOptions
{
    public bool IncluirResumenDiasSemana { get; set; } = true;
    public bool IncluirDiaSemana { get; set; } = true;
    public bool IncluirHora { get; set; } = true;
    public bool OrdenCronologico { get; set; } = false;
}

public static class ExcelReportHelper
{
    public static async Task<byte[]?> GetLogoBytesAsync(GymContext db, IWebHostEnvironment? env)
    {
        try
        {
            if (env != null)
            {
                var path = Path.Combine(env.WebRootPath, "img", "logo-custom.png");
                if (File.Exists(path))
                {
                    var bytes = await File.ReadAllBytesAsync(path);
                    if (bytes != null && bytes.Length > 0)
                        return bytes;
                }
            }

            var cfg = await db.Configuracions.FirstOrDefaultAsync();
            if (cfg?.Logo != null && cfg.Logo.Length > 0)
            {
                return cfg.Logo;
            }
        }
        catch { }

        return null;
    }

    private static void ConfigurarPaginaCarta(IXLWorksheet ws, XLPageOrientation orientacion = XLPageOrientation.Portrait)
    {
        ws.PageSetup.PaperSize = XLPaperSize.LetterPaper;
        ws.PageSetup.PageOrientation = orientacion;
        ws.PageSetup.FitToPages(1, 0);
        ws.PageSetup.Margins.Left = 0.45;
        ws.PageSetup.Margins.Right = 0.45;
        ws.PageSetup.Margins.Top = 0.55;
        ws.PageSetup.Margins.Bottom = 0.55;
        ws.PageSetup.Margins.Header = 0.3;
        ws.PageSetup.Margins.Footer = 0.3;
        ws.PageSetup.CenterHorizontally = true;
        ws.PageSetup.ShowGridlines = true;
    }

    public static string FormatoMonedaExcel()
    {
        var sim = string.IsNullOrWhiteSpace(AppSettings.MonedaSimbolo) ? "$" : AppSettings.MonedaSimbolo.Trim();
        return $"\"{sim}\"#,##0.00";
    }

    public static string FormatearMonedaTexto(decimal monto)
    {
        var sim = string.IsNullOrWhiteSpace(AppSettings.MonedaSimbolo) ? "$" : AppSettings.MonedaSimbolo.Trim();
        return $"{sim}{monto:N2}";
    }

    private static int AgregarEncabezado(IXLWorksheet ws, string gymNombre, string tituloReporte, string periodo, byte[]? logoBytes, int totalCols = 5)
    {
        ws.Row(1).Height = 22;
        ws.Row(2).Height = 20;
        ws.Row(3).Height = 18;
        ws.Row(4).Height = 10;

        int startDataRow = 5;

        if (logoBytes != null && logoBytes.Length > 0)
        {
            try
            {
                using var ms = new MemoryStream(logoBytes);
                var pic = ws.AddPicture(ms, "LogoGym");
                pic.MoveTo(ws.Cell(1, 1), 6, 6);
                pic.WithSize(130, 58);
            }
            catch { }

            int endCol = Math.Max(totalCols, 4);
            var r1 = ws.Range(1, 3, 1, endCol);
            r1.Merge();
            r1.Value = gymNombre.ToUpper();
            r1.Style.Font.Bold = true;
            r1.Style.Font.FontSize = 15;
            r1.Style.Font.FontColor = XLColor.FromHtml("#0F172A");

            var r2 = ws.Range(2, 3, 2, endCol);
            r2.Merge();
            r2.Value = tituloReporte;
            r2.Style.Font.Bold = true;
            r2.Style.Font.FontSize = 11;
            r2.Style.Font.FontColor = XLColor.FromHtml("#2563EB");

            var r3 = ws.Range(3, 3, 3, endCol);
            r3.Merge();
            r3.Value = $"Período / Filtro: {periodo}  |  Emisión: {DateTime.Now:dd/MM/yyyy HH:mm}";
            r3.Style.Font.FontSize = 9;
            r3.Style.Font.FontColor = XLColor.FromHtml("#64748B");

            ws.Column(1).Width = 12;
            ws.Column(2).Width = 14;
        }
        else
        {
            int endCol = Math.Max(totalCols, 4);
            var r1 = ws.Range(1, 1, 1, endCol);
            r1.Merge();
            r1.Value = gymNombre.ToUpper();
            r1.Style.Font.Bold = true;
            r1.Style.Font.FontSize = 15;
            r1.Style.Font.FontColor = XLColor.FromHtml("#0F172A");

            var r2 = ws.Range(2, 1, 2, endCol);
            r2.Merge();
            r2.Value = tituloReporte;
            r2.Style.Font.Bold = true;
            r2.Style.Font.FontSize = 11;
            r2.Style.Font.FontColor = XLColor.FromHtml("#2563EB");

            var r3 = ws.Range(3, 1, 3, endCol);
            r3.Merge();
            r3.Value = $"Período / Filtro: {periodo}  |  Emisión: {DateTime.Now:dd/MM/yyyy HH:mm}";
            r3.Style.Font.FontSize = 9;
            r3.Style.Font.FontColor = XLColor.FromHtml("#64748B");
        }

        return startDataRow;
    }

    // ── 1. DIRECTORIO CONFIGURABLE DE SOCIOS ──────────────────────────────────
    public static byte[] GenerarSociosXlsx(
        List<Socio> socios,
        string gymNombre,
        byte[]? logoBytes,
        SociosExportOptions? opts = null,
        Dictionary<int, SocioDeudorItemDto>? deudasDict = null,
        string? subtituloFiltro = null)
    {
        opts ??= new SociosExportOptions();
        deudasDict ??= new Dictionary<int, SocioDeudorItemDto>();

        var cols = new List<(string Header, double Width, XLAlignmentHorizontalValues Align)>();
        cols.Add(("Clave", 10, XLAlignmentHorizontalValues.Center));
        cols.Add(("Nombre Completo y Apellidos", 30, XLAlignmentHorizontalValues.Left));
        if (opts.IncluirDocumento)
        {
            cols.Add(("Tipo Doc.", 12, XLAlignmentHorizontalValues.Center));
            cols.Add(("N° Documento", 15, XLAlignmentHorizontalValues.Center));
        }
        if (opts.IncluirTelefono) cols.Add(("Teléfono", 15, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirEstado) cols.Add(("Estado", 12, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirPlan) cols.Add(("Plan / Membresía", 22, XLAlignmentHorizontalValues.Left));
        if (opts.IncluirVigencia) cols.Add(("Vigencia", 22, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirDeuda) cols.Add(("Saldo Deudor", 15, XLAlignmentHorizontalValues.Right));
        if (opts.IncluirObservaciones) cols.Add(("Observaciones", 24, XLAlignmentHorizontalValues.Left));

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Socios");
        ConfigurarPaginaCarta(ws, cols.Count > 6 ? XLPageOrientation.Landscape : XLPageOrientation.Portrait);

        string etiquetaSub = string.IsNullOrWhiteSpace(subtituloFiltro)
            ? $"Total: {socios.Count} socios"
            : $"{subtituloFiltro} ({socios.Count} socios)";
        int row = AgregarEncabezado(ws, gymNombre, "DIRECTORIO DE SOCIOS", etiquetaSub, logoBytes, cols.Count);

        for (int i = 0; i < cols.Count; i++)
        {
            var cell = ws.Cell(row, i + 1);
            cell.Value = cols[i].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = cols[i].Align;
        }
        ws.Row(row).Height = 24;

        int dataStartRow = row + 1;
        decimal sumaDeudaMostrada = 0m;
        var hoyDt = DateTime.Today;

        foreach (var s in socios)
        {
            row++;
            ws.Row(row).Height = 20;
            bool esActivo = s.IdEstado == 1;
            int c = 1;

            ws.Cell(row, c).Value = s.IdSocio.ToString("D4");
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(row, c).Style.Font.Bold = true;
            c++;

            ws.Cell(row, c).Value = s.NombreCompleto;
            ws.Cell(row, c).Style.Font.Bold = true;
            c++;

            if (opts.IncluirDocumento)
            {
                ws.Cell(row, c).Value = !string.IsNullOrWhiteSpace(s.TipoDocumento) ? s.TipoDocumento : "S/N";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;

                ws.Cell(row, c).Value = !string.IsNullOrWhiteSpace(s.NumeroDocumento) ? s.NumeroDocumento : "—";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirTelefono)
            {
                ws.Cell(row, c).Value = string.IsNullOrWhiteSpace(s.Telefono) ? "—" : s.Telefono;
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirEstado)
            {
                var cellEst = ws.Cell(row, c);
                cellEst.Value = esActivo ? "ACTIVO" : "INACTIVO";
                cellEst.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                cellEst.Style.Font.Bold = true;
                cellEst.Style.Font.FontColor = esActivo ? XLColor.FromHtml("#16A34A") : XLColor.FromHtml("#DC2626");
                c++;
            }

            var ultimaMem = s.Sociomembresia
                .Where(sm => sm.IdEstado == 1)
                .OrderByDescending(sm => sm.FechaInicioMembresia ?? sm.FechaCreacion)
                .ThenByDescending(sm => sm.IdSocioMembresia)
                .FirstOrDefault();

            if (opts.IncluirPlan)
            {
                ws.Cell(row, c).Value = ultimaMem?.IdMembresiaNavigation?.Nombre ?? "Sin membresía";
                c++;
            }

            if (opts.IncluirVigencia)
            {
                var cellVig = ws.Cell(row, c);
                if (ultimaMem != null && (ultimaMem.FechaInicioMembresia ?? ultimaMem.FechaCreacion).HasValue)
                {
                    var fIni = (ultimaMem.FechaInicioMembresia ?? ultimaMem.FechaCreacion)!.Value.Date;
                    int dias = ultimaMem.IdMembresiaNavigation?.Meses ?? 30;
                    var fFin = dias > 1 ? fIni.AddDays(dias - 1) : fIni;
                    cellVig.Value = $"{fIni:dd/MM/yyyy} al {fFin:dd/MM/yyyy}";
                    if (fFin < hoyDt) cellVig.Style.Font.FontColor = XLColor.FromHtml("#DC2626");
                }
                else
                {
                    cellVig.Value = "—";
                }
                cellVig.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirDeuda)
            {
                decimal deuda = deudasDict.TryGetValue(s.IdSocio, out var dDto) ? dDto.DeudaTotal : 0m;
                sumaDeudaMostrada += deuda;
                var cellDeuda = ws.Cell(row, c);
                cellDeuda.Value = (double)deuda;
                cellDeuda.Style.NumberFormat.Format = FormatoMonedaExcel();
                cellDeuda.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                if (deuda > 0)
                {
                    cellDeuda.Style.Font.Bold = true;
                    cellDeuda.Style.Font.FontColor = XLColor.FromHtml("#DC2626");
                }
                c++;
            }

            if (opts.IncluirObservaciones)
            {
                ws.Cell(row, c).Value = string.IsNullOrWhiteSpace(s.Observaciones) ? "—" : s.Observaciones;
                c++;
            }

            if ((row - dataStartRow) % 2 == 1)
            {
                ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
            }
        }

        if (opts.IncluirDeuda && socios.Count > 0)
        {
            int colDeudaIdx = cols.FindIndex(x => x.Header == "Saldo Deudor") + 1;
            if (colDeudaIdx > 1)
            {
                row++;
                ws.Row(row).Height = 23;
                ws.Range(row, 1, row, colDeudaIdx - 1).Merge().Value = "TOTAL SALDO DEUDOR EN LISTADO:";
                ws.Range(row, 1, row, colDeudaIdx - 1).Style.Font.Bold = true;
                ws.Range(row, 1, row, colDeudaIdx - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");

                var cTotD = ws.Cell(row, colDeudaIdx);
                cTotD.Value = (double)sumaDeudaMostrada;
                cTotD.Style.NumberFormat.Format = FormatoMonedaExcel();
                cTotD.Style.Font.Bold = true;
                cTotD.Style.Font.FontColor = XLColor.FromHtml("#DC2626");
            }
        }

        var dataRange = ws.Range(dataStartRow - 1, 1, Math.Max(row, dataStartRow), cols.Count);
        dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        dataRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        dataRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#1E293B");

        for (int i = 0; i < cols.Count; i++)
        {
            ws.Column(i + 1).Width = cols[i].Width;
        }

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }

    // ── 2. HISTORIAL DE PAGOS CONFIGURABLE ────────────────────────────────────
    public static byte[] GenerarPagosXlsx(
        List<Pago> pagos,
        string gymNombre,
        string periodo,
        byte[]? logoBytes,
        PagosExportOptions? opts = null)
    {
        opts ??= new PagosExportOptions();

        var cols = new List<(string Header, double Width, XLAlignmentHorizontalValues Align)>();
        cols.Add(("Fecha", 13, XLAlignmentHorizontalValues.Center));
        cols.Add(("Socio / Cliente", 26, XLAlignmentHorizontalValues.Left));
        if (opts.IncluirPlan) cols.Add(("Plan / Concepto", 22, XLAlignmentHorizontalValues.Left));
        if (opts.IncluirMetodo) cols.Add(("Método de Pago", 15, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirCajero) cols.Add(("Atendió / Cajero", 18, XLAlignmentHorizontalValues.Center));
        cols.Add(("Monto", 15, XLAlignmentHorizontalValues.Right));
        if (opts.IncluirNotas) cols.Add(("Observaciones", 24, XLAlignmentHorizontalValues.Left));

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Pagos");
        ConfigurarPaginaCarta(ws, cols.Count > 6 ? XLPageOrientation.Landscape : XLPageOrientation.Portrait);

        int row = AgregarEncabezado(ws, gymNombre, "HISTORIAL DE PAGOS Y COBRANZA", periodo, logoBytes, cols.Count);

        if (opts.IncluirResumenMetodos && pagos.Count > 0)
        {
            decimal totEf = pagos.Where(p => string.IsNullOrEmpty(p.MetodoPago) || p.MetodoPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto);
            decimal totTr = pagos.Where(p => p.MetodoPago != null && p.MetodoPago.Equals("Transferencia", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto);
            decimal totTa = pagos.Where(p => p.MetodoPago != null && p.MetodoPago.Equals("Tarjeta", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto);
            decimal totOt = pagos.Sum(p => p.Monto) - (totEf + totTr + totTa);

            row++;
            ws.Row(row).Height = 28;
            ws.Cell(row, 1).Value = $"EFECTIVO\n{FormatearMonedaTexto(totEf)}";
            ws.Cell(row, 2).Value = $"TRANSFERENCIA\n{FormatearMonedaTexto(totTr)}";
            int cTar = Math.Min(3, cols.Count);
            ws.Cell(row, cTar).Value = $"TARJETA\n{FormatearMonedaTexto(totTa)}" + (totOt > 0 ? $" | Otro: {FormatearMonedaTexto(totOt)}" : "");

            for (int k = 1; k <= Math.Min(3, cols.Count); k++)
            {
                var kc = ws.Cell(row, k);
                kc.Style.Alignment.WrapText = true;
                kc.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                kc.Style.Font.Bold = true;
                kc.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
                kc.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            }
            row += 2;
        }

        for (int i = 0; i < cols.Count; i++)
        {
            var cell = ws.Cell(row, i + 1);
            cell.Value = cols[i].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = cols[i].Align;
        }
        ws.Row(row).Height = 24;

        int dataStartRow = row + 1;
        decimal total = 0;
        int colMontoIdx = cols.FindIndex(x => x.Header == "Monto") + 1;

        foreach (var p in pagos)
        {
            row++;
            ws.Row(row).Height = 20;
            total += p.Monto;
            int c = 1;

            ws.Cell(row, c).Value = p.FechaPago.ToString("dd/MM/yyyy");
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c++;

            ws.Cell(row, c).Value = p.IdSocioNavigation?.NombreCompleto ?? "—";
            ws.Cell(row, c).Style.Font.Bold = true;
            c++;

            if (opts.IncluirPlan)
            {
                ws.Cell(row, c).Value = p.IdMembresiaNavigation?.Nombre ?? (p.Notas != null && p.Notas.Contains("[TIENDA_CREDITO]") ? "Abono Tienda" : "Abono / Membresía");
                c++;
            }

            if (opts.IncluirMetodo)
            {
                ws.Cell(row, c).Value = p.MetodoPago ?? "Efectivo";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirCajero)
            {
                ws.Cell(row, c).Value = p.IdUsuarioCreoNavigation?.Nombre ?? "Recepción";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            var cellMonto = ws.Cell(row, c);
            cellMonto.Value = (double)p.Monto;
            cellMonto.Style.NumberFormat.Format = FormatoMonedaExcel();
            cellMonto.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            c++;

            if (opts.IncluirNotas)
            {
                ws.Cell(row, c).Value = string.IsNullOrWhiteSpace(p.Notas) ? "—" : p.Notas;
                c++;
            }

            if ((row - dataStartRow) % 2 == 1)
            {
                ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
            }
        }

        row++;
        ws.Row(row).Height = 24;
        if (colMontoIdx > 1)
        {
            var rangeTotalLabel = ws.Range(row, 1, row, colMontoIdx - 1);
            rangeTotalLabel.Merge();
            rangeTotalLabel.Value = $"TOTAL RECAUDADO ({pagos.Count} cobros):";
            rangeTotalLabel.Style.Font.Bold = true;
            rangeTotalLabel.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }
        ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");

        var cellTotalMonto = ws.Cell(row, colMontoIdx);
        cellTotalMonto.Value = (double)total;
        cellTotalMonto.Style.NumberFormat.Format = FormatoMonedaExcel();
        cellTotalMonto.Style.Font.Bold = true;
        cellTotalMonto.Style.Font.FontColor = XLColor.FromHtml("#16A34A");
        cellTotalMonto.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

        var dataRange = ws.Range(dataStartRow - 1, 1, row, cols.Count);
        dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        dataRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        dataRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#1E293B");

        for (int i = 0; i < cols.Count; i++)
        {
            ws.Column(i + 1).Width = cols[i].Width;
        }

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }

    // ── 3. CORTE DE CAJA CONFIGURABLE (DÍA / MES / RANGO) ─────────────────────
    public static byte[] GenerarCorteXlsx(
        List<Registro> visitas,
        List<Detallesalidum> ventas,
        List<Pago> pagos,
        string gymNombre,
        string tipoCorte,
        string periodoLabel,
        byte[]? logoBytes,
        CorteExportOptions? opts = null)
    {
        opts ??= new CorteExportOptions();

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Corte");
        int maxCols = opts.IncluirGananciaProductos ? 6 : 5;
        ConfigurarPaginaCarta(ws, opts.IncluirGananciaProductos ? XLPageOrientation.Landscape : XLPageOrientation.Portrait);

        decimal totVisitas = opts.IncluirVisitas ? visitas.Sum(v => v.PrecioVisita) : 0m;
        decimal totVentasContado = opts.IncluirVentas ? ventas.Where(d => d.IdSalidaNavigation?.EsCredito != true).Sum(d => (d.PrecioUnitario ?? 0) * d.Cantidad) : 0m;
        decimal totVentasCredito = opts.IncluirVentas ? ventas.Where(d => d.IdSalidaNavigation?.EsCredito == true).Sum(d => (d.PrecioUnitario ?? 0) * d.Cantidad) : 0m;
        decimal totGananciaContado = opts.IncluirVentas ? ventas.Where(d => d.IdSalidaNavigation?.EsCredito != true).Sum(d => ((d.PrecioUnitario ?? 0) - (d.IdProductoNavigation?.Costo ?? 0)) * d.Cantidad) : 0m;
        decimal totPagos = opts.IncluirPagosMembresias ? pagos.Sum(p => p.Monto) : 0m;
        decimal totGeneral = totVisitas + totVentasContado + totPagos;

        int row = AgregarEncabezado(ws, gymNombre, $"CORTE DE CAJA ({tipoCorte.ToUpper()})", periodoLabel, logoBytes, maxCols);

        // KPIs Resumen Ejecutivo
        row++;
        ws.Row(row).Height = 35;

        ws.Cell(row, 1).Value = "VISITAS DE DÍA\n" + FormatearMonedaTexto(totVisitas);
        ws.Cell(row, 1).Style.Alignment.WrapText = true;
        ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Fill.BackgroundColor = XLColor.FromHtml("#EFF6FF");
        ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#1E40AF");
        ws.Cell(row, 1).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        ws.Cell(row, 2).Value = "VENTAS EN CAJA\n" + FormatearMonedaTexto(totVentasContado) + (totVentasCredito > 0 ? $"\n(A Crédito: {FormatearMonedaTexto(totVentasCredito)})" : "");
        ws.Cell(row, 2).Style.Alignment.WrapText = true;
        ws.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell(row, 2).Style.Font.Bold = true;
        ws.Cell(row, 2).Style.Fill.BackgroundColor = XLColor.FromHtml("#F0FDF4");
        ws.Cell(row, 2).Style.Font.FontColor = XLColor.FromHtml("#166534");
        ws.Cell(row, 2).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        ws.Cell(row, 3).Value = "MEMBRESÍAS Y ABONOS\n" + FormatearMonedaTexto(totPagos);
        ws.Cell(row, 3).Style.Alignment.WrapText = true;
        ws.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        ws.Cell(row, 3).Style.Font.Bold = true;
        ws.Cell(row, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#FAF5FF");
        ws.Cell(row, 3).Style.Font.FontColor = XLColor.FromHtml("#6B21A8");
        ws.Cell(row, 3).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        var rangeTotalKpi = ws.Range(row, 4, row, maxCols);
        rangeTotalKpi.Merge();
        rangeTotalKpi.Value = "TOTAL INGRESADO A CAJA\n" + FormatearMonedaTexto(totGeneral);
        rangeTotalKpi.Style.Alignment.WrapText = true;
        rangeTotalKpi.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        rangeTotalKpi.Style.Font.Bold = true;
        rangeTotalKpi.Style.Fill.BackgroundColor = XLColor.FromHtml("#0F172A");
        rangeTotalKpi.Style.Font.FontColor = XLColor.FromHtml("#38BDF8");
        rangeTotalKpi.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        // Arqueo desglosado por Método de Pago
        if (opts.IncluirArqueoMetodos)
        {
            var ventasContadoList = opts.IncluirVentas ? ventas.Where(v => v.IdSalidaNavigation?.EsCredito != true).ToList() : new List<Detallesalidum>();
            var pagosList = opts.IncluirPagosMembresias ? pagos : new List<Pago>();

            decimal efVisitas = opts.IncluirVisitas ? totVisitas : 0m;
            decimal efVentas = ventasContadoList.Where(v => string.IsNullOrEmpty(v.IdSalidaNavigation?.MetodoPago) || v.IdSalidaNavigation.MetodoPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase)).Sum(v => (v.PrecioUnitario ?? 0) * v.Cantidad);
            decimal efPagos = pagosList.Where(p => string.IsNullOrEmpty(p.MetodoPago) || p.MetodoPago.Equals("Efectivo", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto);
            decimal totEf = efVisitas + efVentas + efPagos;

            decimal trVentas = ventasContadoList.Where(v => v.IdSalidaNavigation?.MetodoPago != null && v.IdSalidaNavigation.MetodoPago.Equals("Transferencia", StringComparison.OrdinalIgnoreCase)).Sum(v => (v.PrecioUnitario ?? 0) * v.Cantidad);
            decimal trPagos = pagosList.Where(p => p.MetodoPago != null && p.MetodoPago.Equals("Transferencia", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto);
            decimal totTr = trVentas + trPagos;

            decimal taVentas = ventasContadoList.Where(v => v.IdSalidaNavigation?.MetodoPago != null && v.IdSalidaNavigation.MetodoPago.Equals("Tarjeta", StringComparison.OrdinalIgnoreCase)).Sum(v => (v.PrecioUnitario ?? 0) * v.Cantidad);
            decimal taPagos = pagosList.Where(p => p.MetodoPago != null && p.MetodoPago.Equals("Tarjeta", StringComparison.OrdinalIgnoreCase)).Sum(p => p.Monto);
            decimal totTa = taVentas + taPagos;

            row += 2;
            ws.Cell(row, 1).Value = "Arqueo y Conciliación por Método de Pago";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#0F172A");
            row++;

            string[] hArq = { "Medio de Cobro", "Visitas", "Tienda (Contado)", "Membresías / Abonos", "Total por Medio" };
            for (int i = 0; i < hArq.Length; i++)
            {
                var c = ws.Cell(row, i + 1);
                c.Value = hArq[i];
                c.Style.Font.Bold = true;
                c.Style.Font.FontColor = XLColor.White;
                c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0369A1");
                if (i >= 1) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            var filasArq = new (string Nombre, decimal Vis, decimal Ven, decimal Pag, decimal Tot)[]
            {
                ("Efectivo en Caja", efVisitas, efVentas, efPagos, totEf),
                ("Transferencia Bancaria", 0m, trVentas, trPagos, totTr),
                ("Tarjeta Débito / Crédito", 0m, taVentas, taPagos, totTa)
            };

            int arqStart = row;
            foreach (var f in filasArq)
            {
                row++;
                ws.Cell(row, 1).Value = f.Nombre;
                ws.Cell(row, 1).Style.Font.Bold = true;
                ws.Cell(row, 2).Value = (double)f.Vis; ws.Cell(row, 2).Style.NumberFormat.Format = FormatoMonedaExcel();
                ws.Cell(row, 3).Value = (double)f.Ven; ws.Cell(row, 3).Style.NumberFormat.Format = FormatoMonedaExcel();
                ws.Cell(row, 4).Value = (double)f.Pag; ws.Cell(row, 4).Style.NumberFormat.Format = FormatoMonedaExcel();
                ws.Cell(row, 5).Value = (double)f.Tot; ws.Cell(row, 5).Style.NumberFormat.Format = FormatoMonedaExcel();
                ws.Cell(row, 5).Style.Font.Bold = true;
            }
            var arqRange = ws.Range(arqStart, 1, row, 5);
            arqRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
            arqRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#CBD5E1");
            arqRange.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
            arqRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#0369A1");
        }

        int numSec = 1;

        // Sección Visitas de Día
        if (opts.IncluirVisitas)
        {
            row += 2;
            ws.Cell(row, 1).Value = $"{numSec++}. Visitas de Día ({visitas.Count})";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#1E293B");
            row++;

            string[] headersVisitas = { "Fecha", "Hora", "Visitante", "Monto" };
            for (int i = 0; i < headersVisitas.Length; i++)
            {
                var c = ws.Cell(row, i + 1);
                c.Value = headersVisitas[i];
                c.Style.Font.Bold = true;
                c.Style.Font.FontColor = XLColor.White;
                c.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                if (i <= 1) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                if (i == 3) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            int startSec1 = row + 1;
            if (visitas.Count == 0)
            {
                row++;
                ws.Cell(row, 1).Value = "Sin visitas registradas en este período.";
                ws.Range(row, 1, row, headersVisitas.Length).Merge();
                ws.Cell(row, 1).Style.Font.Italic = true;
                ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#94A3B8");
            }
            else
            {
                foreach (var v in visitas)
                {
                    row++;
                    ws.Cell(row, 1).Value = v.FechaCreacion?.ToString("dd/MM/yyyy") ?? "—";
                    ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(row, 2).Value = v.FechaCreacion?.ToString("HH:mm") ?? "—";
                    ws.Cell(row, 2).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(row, 3).Value = string.IsNullOrWhiteSpace(v.NombreVisita) ? "Visita individual" : v.NombreVisita;
                    var cMonto = ws.Cell(row, 4);
                    cMonto.Value = (double)v.PrecioVisita;
                    cMonto.Style.NumberFormat.Format = FormatoMonedaExcel();
                    cMonto.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    if ((row - startSec1) % 2 == 1)
                        ws.Range(row, 1, row, headersVisitas.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
                }
            }
            row++;
            ws.Range(row, 1, row, 3).Merge().Value = "Subtotal Visitas:";
            ws.Range(row, 1, row, 3).Style.Font.Bold = true;
            ws.Range(row, 1, row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            ws.Range(row, 1, row, 3).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
            var cSubVis = ws.Cell(row, 4);
            cSubVis.Value = (double)totVisitas;
            cSubVis.Style.NumberFormat.Format = FormatoMonedaExcel();
            cSubVis.Style.Font.Bold = true;
            cSubVis.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        }

        // Sección Venta de Productos
        if (opts.IncluirVentas)
        {
            row += 2;
            ws.Cell(row, 1).Value = $"{numSec++}. Venta de Productos ({ventas.Count} partidas)";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#1E293B");
            row++;

            string[] headersVentas = opts.IncluirGananciaProductos
                ? new[] { "Fecha", "Producto", "Cant.", "P. Unitario", "Importe", "Ganancia Neta" }
                : new[] { "Fecha", "Producto", "Cant.", "P. Unitario", "Importe" };

            for (int i = 0; i < headersVentas.Length; i++)
            {
                var c = ws.Cell(row, i + 1);
                c.Value = headersVentas[i];
                c.Style.Font.Bold = true;
                c.Style.Font.FontColor = XLColor.White;
                c.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                if (i == 0 || i == 2) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                if (i >= 3) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            int startSec2 = row + 1;
            if (ventas.Count == 0)
            {
                row++;
                ws.Cell(row, 1).Value = "Sin ventas de productos registradas en este período.";
                ws.Range(row, 1, row, headersVentas.Length).Merge();
                ws.Cell(row, 1).Style.Font.Italic = true;
                ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#94A3B8");
            }
            else
            {
                foreach (var d in ventas)
                {
                    row++;
                    decimal pu = d.PrecioUnitario ?? 0;
                    decimal sub = pu * d.Cantidad;
                    decimal costo = d.IdProductoNavigation?.Costo ?? 0m;
                    decimal gan = (pu - costo) * d.Cantidad;
                    bool esCredito = d.IdSalidaNavigation?.EsCredito == true;

                    ws.Cell(row, 1).Value = d.IdSalidaNavigation?.FechaCreacion?.ToString("dd/MM/yyyy HH:mm") ?? "—";
                    ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    string nombreProd = d.IdProductoNavigation?.Nombre ?? $"Producto #{d.IdProducto}";
                    if (esCredito) nombreProd += "  [A CRÉDITO]";
                    else if (!string.IsNullOrEmpty(d.IdSalidaNavigation?.MetodoPago) && !string.Equals(d.IdSalidaNavigation.MetodoPago, "Efectivo", StringComparison.OrdinalIgnoreCase))
                        nombreProd += $"  [{d.IdSalidaNavigation.MetodoPago.ToUpper()}]";
                    ws.Cell(row, 2).Value = nombreProd;
                    if (esCredito) ws.Cell(row, 2).Style.Font.FontColor = XLColor.FromHtml("#B45309");

                    ws.Cell(row, 3).Value = d.Cantidad;
                    ws.Cell(row, 3).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

                    var cPu = ws.Cell(row, 4);
                    cPu.Value = (double)pu;
                    cPu.Style.NumberFormat.Format = FormatoMonedaExcel();
                    cPu.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    var cSub = ws.Cell(row, 5);
                    cSub.Value = (double)sub;
                    cSub.Style.NumberFormat.Format = FormatoMonedaExcel();
                    cSub.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    if (opts.IncluirGananciaProductos)
                    {
                        var cGan = ws.Cell(row, 6);
                        cGan.Value = (double)gan;
                        cGan.Style.NumberFormat.Format = FormatoMonedaExcel();
                        cGan.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                        cGan.Style.Font.FontColor = XLColor.FromHtml("#15803D");
                    }

                    if ((row - startSec2) % 2 == 1)
                        ws.Range(row, 1, row, headersVentas.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
                }
            }
            row++;
            ws.Range(row, 1, row, 4).Merge().Value = "Subtotal Ventas Contado (en caja):";
            ws.Range(row, 1, row, 4).Style.Font.Bold = true;
            ws.Range(row, 1, row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            ws.Range(row, 1, row, headersVentas.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");

            var cSubProd = ws.Cell(row, 5);
            cSubProd.Value = (double)totVentasContado;
            cSubProd.Style.NumberFormat.Format = FormatoMonedaExcel();
            cSubProd.Style.Font.Bold = true;

            if (opts.IncluirGananciaProductos)
            {
                var cSubGan = ws.Cell(row, 6);
                cSubGan.Value = (double)totGananciaContado;
                cSubGan.Style.NumberFormat.Format = FormatoMonedaExcel();
                cSubGan.Style.Font.Bold = true;
                cSubGan.Style.Font.FontColor = XLColor.FromHtml("#15803D");
            }

            if (totVentasCredito > 0)
            {
                row++;
                ws.Range(row, 1, row, 4).Merge().Value = "Ventas Fiadas a Crédito (no ingresan a caja hoy):";
                ws.Range(row, 1, row, 4).Style.Font.Bold = true;
                ws.Range(row, 1, row, 4).Style.Font.FontColor = XLColor.FromHtml("#B45309");
                ws.Range(row, 1, row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                ws.Range(row, 1, row, headersVentas.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFFBEB");

                var cSubCred = ws.Cell(row, 5);
                cSubCred.Value = (double)totVentasCredito;
                cSubCred.Style.NumberFormat.Format = FormatoMonedaExcel();
                cSubCred.Style.Font.Bold = true;
                cSubCred.Style.Font.FontColor = XLColor.FromHtml("#B45309");
            }
        }

        // Sección Pagos y Cobranza Recibida
        if (opts.IncluirPagosMembresias)
        {
            row += 2;
            ws.Cell(row, 1).Value = $"{numSec++}. Pagos y Cobranza Recibida ({pagos.Count})";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 11;
            ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#1E293B");
            row++;

            string[] headersPagos = { "Fecha", "Socio", "Concepto / Plan", "Método", "Monto" };
            for (int i = 0; i < headersPagos.Length; i++)
            {
                var c = ws.Cell(row, i + 1);
                c.Value = headersPagos[i];
                c.Style.Font.Bold = true;
                c.Style.Font.FontColor = XLColor.White;
                c.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
                if (i == 0 || i == 3) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                if (i == 4) c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            }

            int startSec3 = row + 1;
            if (pagos.Count == 0)
            {
                row++;
                ws.Cell(row, 1).Value = "Sin pagos de membresías registrados en este período.";
                ws.Range(row, 1, row, headersPagos.Length).Merge();
                ws.Cell(row, 1).Style.Font.Italic = true;
                ws.Cell(row, 1).Style.Font.FontColor = XLColor.FromHtml("#94A3B8");
            }
            else
            {
                foreach (var p in pagos)
                {
                    row++;
                    ws.Cell(row, 1).Value = p.FechaPago.ToString("dd/MM/yyyy");
                    ws.Cell(row, 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    ws.Cell(row, 2).Value = p.IdSocioNavigation?.NombreCompleto ?? "—";
                    ws.Cell(row, 3).Value = p.IdMembresiaNavigation?.Nombre ?? (!string.IsNullOrWhiteSpace(p.Notas) ? p.Notas : "Abono / Cobranza");
                    ws.Cell(row, 4).Value = p.MetodoPago ?? "Efectivo";
                    ws.Cell(row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                    var cM = ws.Cell(row, 5);
                    cM.Value = (double)p.Monto;
                    cM.Style.NumberFormat.Format = FormatoMonedaExcel();
                    cM.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;

                    if ((row - startSec3) % 2 == 1)
                        ws.Range(row, 1, row, headersPagos.Length).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
                }
            }
            row++;
            ws.Range(row, 1, row, 4).Merge().Value = "Subtotal Cobranza (Membresías + Abonos):";
            ws.Range(row, 1, row, 4).Style.Font.Bold = true;
            ws.Range(row, 1, row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            ws.Range(row, 1, row, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
            var cSubMem = ws.Cell(row, 5);
            cSubMem.Value = (double)totPagos;
            cSubMem.Style.NumberFormat.Format = FormatoMonedaExcel();
            cSubMem.Style.Font.Bold = true;
            cSubMem.Style.Fill.BackgroundColor = XLColor.FromHtml("#F1F5F9");
        }

        // Fila Total General
        row += 2;
        ws.Row(row).Height = 26;
        ws.Range(row, 1, row, 4).Merge().Value = "TOTAL GENERAL DEL CORTE EN CAJA:";
        ws.Range(row, 1, row, 4).Style.Font.Bold = true;
        ws.Range(row, 1, row, 4).Style.Font.FontSize = 11;
        ws.Range(row, 1, row, 4).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        ws.Range(row, 1, row, 4).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        ws.Range(row, 1, row, 4).Style.Border.TopBorder = XLBorderStyleValues.Medium;
        ws.Range(row, 1, row, 4).Style.Border.BottomBorder = XLBorderStyleValues.Double;

        var cTotGen = ws.Cell(row, 5);
        cTotGen.Value = (double)totGeneral;
        cTotGen.Style.NumberFormat.Format = FormatoMonedaExcel();
        cTotGen.Style.Font.Bold = true;
        cTotGen.Style.Font.FontSize = 12;
        cTotGen.Style.Font.FontColor = XLColor.FromHtml("#16A34A");
        cTotGen.Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        cTotGen.Style.Border.TopBorder = XLBorderStyleValues.Medium;
        cTotGen.Style.Border.BottomBorder = XLBorderStyleValues.Double;

        ws.Column(1).Width = 18;
        ws.Column(2).Width = 28;
        ws.Column(3).Width = 22;
        ws.Column(4).Width = 18;
        ws.Column(5).Width = 17;
        if (opts.IncluirGananciaProductos) ws.Column(6).Width = 16;

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }

    // ── 4. REPORTE DE DEUDORES CONFIGURABLE ───────────────────────────────────
    public static byte[] GenerarSociosDeudoresXlsx(
        List<SocioDeudorItemDto> deudores,
        string gymNombre,
        byte[]? logoBytes,
        DeudoresExportOptions? opts = null)
    {
        opts ??= new DeudoresExportOptions();
        string tipo = (opts.TipoDeuda ?? "todas").ToLowerInvariant();
        bool mostrarProd = tipo == "todas" || tipo == "productos";
        bool mostrarMemb = tipo == "todas" || tipo == "membresias";

        var cols = new List<(string Header, double Width, XLAlignmentHorizontalValues Align)>();
        cols.Add(("Clave", 9, XLAlignmentHorizontalValues.Center));
        cols.Add(("Nombre del Socio", 28, XLAlignmentHorizontalValues.Left));
        if (opts.IncluirDocumento) cols.Add(("Documento", 15, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirTelefono) cols.Add(("Teléfono", 15, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirPlanVigencia) cols.Add(("Plan / Vigencia", 26, XLAlignmentHorizontalValues.Left));
        if (mostrarProd) cols.Add(("Deuda Productos", 16, XLAlignmentHorizontalValues.Right));
        if (mostrarMemb) cols.Add(("Deuda Membresía", 16, XLAlignmentHorizontalValues.Right));
        if (mostrarProd && mostrarMemb) cols.Add(("Total Deudor", 17, XLAlignmentHorizontalValues.Right));

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Cuentas_Por_Cobrar");
        ConfigurarPaginaCarta(ws, cols.Count > 6 ? XLPageOrientation.Landscape : XLPageOrientation.Portrait);

        decimal totalProductos = mostrarProd ? deudores.Sum(d => d.DeudaProductos) : 0m;
        decimal totalMembresias = mostrarMemb ? deudores.Sum(d => d.DeudaMembresias) : 0m;
        decimal granTotalDeuda = totalProductos + totalMembresias;

        string subtitulo = tipo switch
        {
            "membresias" => $"Solo Membresías: {FormatearMonedaTexto(totalMembresias)} ({deudores.Count} socios)",
            "productos"  => $"Solo Tienda / Fiado: {FormatearMonedaTexto(totalProductos)} ({deudores.Count} socios)",
            _            => $"Total por cobrar: {FormatearMonedaTexto(granTotalDeuda)} ({deudores.Count} socios)"
        };

        int row = AgregarEncabezado(ws, gymNombre, "CUENTAS POR COBRAR — SOCIOS CON SALDO DEUDOR", subtitulo, logoBytes, cols.Count);

        for (int i = 0; i < cols.Count; i++)
        {
            var cell = ws.Cell(row, i + 1);
            cell.Value = cols[i].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#B45309");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = cols[i].Align;
        }
        ws.Row(row).Height = 25;

        int dataStartRow = row + 1;
        foreach (var d in deudores)
        {
            row++;
            ws.Row(row).Height = 20;
            int c = 1;

            ws.Cell(row, c).Value = d.IdSocio.ToString("D4");
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            ws.Cell(row, c).Style.Font.Bold = true;
            c++;

            ws.Cell(row, c).Value = d.NombreCompleto;
            ws.Cell(row, c).Style.Font.Bold = true;
            c++;

            if (opts.IncluirDocumento)
            {
                ws.Cell(row, c).Value = string.IsNullOrWhiteSpace(d.Dni) ? "—" : d.Dni;
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirTelefono)
            {
                ws.Cell(row, c).Value = string.IsNullOrWhiteSpace(d.Telefono) ? "—" : d.Telefono;
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirPlanVigencia)
            {
                string pv = string.IsNullOrWhiteSpace(d.PlanActual) ? "—" : d.PlanActual;
                if (!string.IsNullOrWhiteSpace(d.VigenciaActual)) pv += $" ({d.VigenciaActual})";
                ws.Cell(row, c).Value = pv;
                c++;
            }

            if (mostrarProd)
            {
                var cProd = ws.Cell(row, c);
                cProd.Value = (double)d.DeudaProductos;
                cProd.Style.NumberFormat.Format = FormatoMonedaExcel();
                cProd.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                if (d.DeudaProductos > 0) cProd.Style.Font.FontColor = XLColor.FromHtml("#B45309");
                c++;
            }

            if (mostrarMemb)
            {
                var cMem = ws.Cell(row, c);
                cMem.Value = (double)d.DeudaMembresias;
                cMem.Style.NumberFormat.Format = FormatoMonedaExcel();
                cMem.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                if (d.DeudaMembresias > 0) cMem.Style.Font.FontColor = XLColor.FromHtml("#2563EB");
                c++;
            }

            if (mostrarProd && mostrarMemb)
            {
                var cTot = ws.Cell(row, c);
                cTot.Value = (double)d.DeudaTotal;
                cTot.Style.NumberFormat.Format = FormatoMonedaExcel();
                cTot.Style.Font.Bold = true;
                cTot.Style.Font.FontColor = XLColor.FromHtml("#DC2626");
                cTot.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                c++;
            }

            if ((row - dataStartRow) % 2 == 1)
            {
                ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#FFFBEB");
            }
        }

        // Fila Totales
        int firstMoneyCol = cols.FindIndex(x => x.Header.StartsWith("Deuda") || x.Header.StartsWith("Total")) + 1;
        row++;
        ws.Row(row).Height = 24;
        if (firstMoneyCol > 1)
        {
            ws.Range(row, 1, row, firstMoneyCol - 1).Merge().Value = "TOTAL POR COBRAR:";
            ws.Range(row, 1, row, firstMoneyCol - 1).Style.Font.Bold = true;
            ws.Range(row, 1, row, firstMoneyCol - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }
        ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#FDE68A");

        int mc = firstMoneyCol;
        if (mostrarProd)
        {
            ws.Cell(row, mc).Value = (double)totalProductos;
            ws.Cell(row, mc).Style.NumberFormat.Format = FormatoMonedaExcel();
            ws.Cell(row, mc).Style.Font.Bold = true;
            mc++;
        }
        if (mostrarMemb)
        {
            ws.Cell(row, mc).Value = (double)totalMembresias;
            ws.Cell(row, mc).Style.NumberFormat.Format = FormatoMonedaExcel();
            ws.Cell(row, mc).Style.Font.Bold = true;
            mc++;
        }
        if (mostrarProd && mostrarMemb)
        {
            ws.Cell(row, mc).Value = (double)granTotalDeuda;
            ws.Cell(row, mc).Style.NumberFormat.Format = FormatoMonedaExcel();
            ws.Cell(row, mc).Style.Font.Bold = true;
            ws.Cell(row, mc).Style.Font.FontColor = XLColor.FromHtml("#DC2626");
        }

        var dataRange = ws.Range(dataStartRow - 1, 1, Math.Max(row, dataStartRow), cols.Count);
        dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        dataRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        dataRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#B45309");

        for (int i = 0; i < cols.Count; i++)
        {
            ws.Column(i + 1).Width = cols[i].Width;
        }

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }

    // ── 5. ASISTENCIAS POR SOCIO CONFIGURABLE ─────────────────────────────────
    public static byte[] GenerarAsistenciasSocioXlsx(
        Socio socio,
        List<Registro> asistencias,
        string periodoTexto,
        string gymNombre,
        byte[]? logoBytes,
        AsistenciaSocioExportOptions? opts = null)
    {
        opts ??= new AsistenciaSocioExportOptions();
        if (opts.OrdenCronologico)
            asistencias = asistencias.OrderBy(r => r.FechaCreacion).ToList();
        else
            asistencias = asistencias.OrderByDescending(r => r.FechaCreacion).ToList();

        var cols = new List<(string Header, double Width)>();
        cols.Add(("#", 8));
        cols.Add(("Fecha", 16));
        if (opts.IncluirDiaSemana) cols.Add(("Día de la Semana", 20));
        if (opts.IncluirHora) cols.Add(("Hora de Ingreso", 18));

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Asistencias");
        ConfigurarPaginaCarta(ws, XLPageOrientation.Portrait);

        string nombreSocio = socio.NombreCompleto;
        int row = AgregarEncabezado(ws, gymNombre, $"HISTORIAL DE ASISTENCIAS — {nombreSocio.ToUpper()}", $"{periodoTexto}  |  Clave Socio: #{socio.ClaveFormateada}", logoBytes, Math.Max(cols.Count, 4));
        var esCultura = new System.Globalization.CultureInfo("es-MX");

        if (opts.IncluirResumenDiasSemana && asistencias.Count > 0)
        {
            var diasNombres = new[] { "Lun", "Mar", "Mié", "Jue", "Vie", "Sáb", "Dom" };
            var ordenDow = new[] { DayOfWeek.Monday, DayOfWeek.Tuesday, DayOfWeek.Wednesday, DayOfWeek.Thursday, DayOfWeek.Friday, DayOfWeek.Saturday, DayOfWeek.Sunday };

            row++;
            ws.Cell(row, 1).Value = "Frecuencia por Día de la Semana:";
            ws.Cell(row, 1).Style.Font.Bold = true;
            ws.Cell(row, 1).Style.Font.FontSize = 10;
            row++;

            for (int d = 0; d < 7; d++)
            {
                int cantDia = asistencias.Count(a => a.FechaCreacion.HasValue && a.FechaCreacion.Value.DayOfWeek == ordenDow[d]);
                var c = ws.Cell(row, d + 1);
                c.Value = $"{diasNombres[d]}: {cantDia}";
                c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c.Style.Font.Bold = cantDia > 0;
                c.Style.Fill.BackgroundColor = cantDia > 0 ? XLColor.FromHtml("#E0F2FE") : XLColor.FromHtml("#F8FAFC");
                c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
                c.Style.Border.OutsideBorderColor = XLColor.FromHtml("#BAE6FD");
                if (d + 1 > cols.Count) ws.Column(d + 1).Width = 11;
            }
            row += 2;
        }

        for (int i = 0; i < cols.Count; i++)
        {
            var cell = ws.Cell(row, i + 1);
            cell.Value = cols[i].Header;
            cell.Style.Font.Bold = true;
            cell.Style.Font.FontColor = XLColor.White;
            cell.Style.Fill.BackgroundColor = XLColor.FromHtml("#0284C7");
            cell.Style.Alignment.Vertical = XLAlignmentVerticalValues.Center;
            cell.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
        }
        ws.Row(row).Height = 25;

        int dataStartRow = row + 1;
        int count = 0;

        foreach (var r in asistencias)
        {
            count++;
            row++;
            ws.Row(row).Height = 20;
            int c = 1;

            ws.Cell(row, c).Value = count;
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c++;

            ws.Cell(row, c).Value = r.FechaCreacion?.ToString("dd/MM/yyyy") ?? "—";
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c++;

            if (opts.IncluirDiaSemana)
            {
                ws.Cell(row, c).Value = r.FechaCreacion.HasValue ? esCultura.DateTimeFormat.GetDayName(r.FechaCreacion.Value.DayOfWeek).ToUpper() : "—";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            if (opts.IncluirHora)
            {
                ws.Cell(row, c).Value = r.FechaCreacion?.ToString("hh:mm tt") ?? "—";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                ws.Cell(row, c).Style.Font.Bold = true;
                c++;
            }

            if (count % 2 == 0)
            {
                ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#F0F9FF");
            }
        }

        row++;
        ws.Row(row).Height = 24;
        if (cols.Count > 1)
        {
            ws.Range(row, 1, row, cols.Count - 1).Merge().Value = "TOTAL DE ENTRADAS REGISTRADAS:";
            ws.Range(row, 1, row, cols.Count - 1).Style.Font.Bold = true;
            ws.Range(row, 1, row, cols.Count - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }
        ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#E0F2FE");

        var cTot = ws.Cell(row, cols.Count);
        cTot.Value = count;
        cTot.Style.Font.Bold = true;
        cTot.Style.Font.FontSize = 11;
        cTot.Style.Font.FontColor = XLColor.FromHtml("#0284C7");
        cTot.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;

        var dataRange = ws.Range(dataStartRow - 1, 1, Math.Max(row, dataStartRow), cols.Count);
        dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        dataRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        dataRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#0284C7");

        for (int i = 0; i < cols.Count; i++)
        {
            ws.Column(i + 1).Width = cols[i].Width;
        }

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }

    // ── 6. REPORTE GENERAL DE VISITAS Y ACCESOS (SOCIOS + VISITAS DE DÍA) ─────
    public static byte[] GenerarVisitasGeneralXlsx(
        List<Registro> registros,
        string periodoLabel,
        string gymNombre,
        byte[]? logoBytes,
        VisitasExportOptions? opts = null)
    {
        opts ??= new VisitasExportOptions();
        var cols = new List<(string Header, double Width, XLAlignmentHorizontalValues Align)>();
        cols.Add(("Fecha", 14, XLAlignmentHorizontalValues.Center));
        if (opts.IncluirHora) cols.Add(("Hora", 12, XLAlignmentHorizontalValues.Center));
        cols.Add(("Tipo de Acceso", 16, XLAlignmentHorizontalValues.Center));
        cols.Add(("Clave", 10, XLAlignmentHorizontalValues.Center));
        cols.Add(("Socio / Visitante", 30, XLAlignmentHorizontalValues.Left));
        if (opts.IncluirMonto) cols.Add(("Cobro Visita", 15, XLAlignmentHorizontalValues.Right));

        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Accesos_Visitas");
        ConfigurarPaginaCarta(ws, XLPageOrientation.Portrait);

        int cantSocios = registros.Count(r => r.IdSocio != null);
        int cantVisDia = registros.Count(r => r.IdSocio == null);
        decimal totIngresos = registros.Sum(r => r.PrecioVisita);

        int row = AgregarEncabezado(ws, gymNombre, "REPORTE GENERAL DE VISITAS Y ACCESOS", $"{periodoLabel}  |  Socios: {cantSocios} · Visitas Día: {cantVisDia}", logoBytes, cols.Count);

        for (int i = 0; i < cols.Count; i++)
        {
            var c = ws.Cell(row, i + 1);
            c.Value = cols[i].Header;
            c.Style.Font.Bold = true;
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
            c.Style.Alignment.Horizontal = cols[i].Align;
        }
        ws.Row(row).Height = 24;

        int dataStartRow = row + 1;
        foreach (var r in registros)
        {
            row++;
            ws.Row(row).Height = 20;
            bool esSocio = r.IdSocio != null;
            int c = 1;

            ws.Cell(row, c).Value = r.FechaCreacion?.ToString("dd/MM/yyyy") ?? "—";
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c++;

            if (opts.IncluirHora)
            {
                ws.Cell(row, c).Value = r.FechaCreacion?.ToString("HH:mm") ?? "—";
                ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
                c++;
            }

            var cellTipo = ws.Cell(row, c);
            cellTipo.Value = esSocio ? "SOCIO" : "VISITA DÍA";
            cellTipo.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            cellTipo.Style.Font.Bold = true;
            cellTipo.Style.Font.FontColor = esSocio ? XLColor.FromHtml("#0284C7") : XLColor.FromHtml("#B45309");
            c++;

            ws.Cell(row, c).Value = esSocio ? r.IdSocio!.Value.ToString("D4") : "1000";
            ws.Cell(row, c).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c++;

            ws.Cell(row, c).Value = esSocio
                ? (r.IdSocioNavigation?.NombreCompleto ?? $"Socio #{r.IdSocio}")
                : (string.IsNullOrWhiteSpace(r.NombreVisita) ? "Visitante" : r.NombreVisita);
            ws.Cell(row, c).Style.Font.Bold = true;
            c++;

            if (opts.IncluirMonto)
            {
                var cM = ws.Cell(row, c);
                cM.Value = (double)r.PrecioVisita;
                cM.Style.NumberFormat.Format = FormatoMonedaExcel();
                cM.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
                c++;
            }

            if ((row - dataStartRow) % 2 == 1)
                ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#F8FAFC");
        }

        row++;
        ws.Row(row).Height = 24;
        ws.Range(row, 1, row, cols.Count).Style.Fill.BackgroundColor = XLColor.FromHtml("#E2E8F0");
        if (opts.IncluirMonto)
        {
            ws.Range(row, 1, row, cols.Count - 1).Merge().Value = $"TOTAL ACCESOS ({registros.Count}) — INGRESOS VISITAS DÍA:";
            ws.Range(row, 1, row, cols.Count - 1).Style.Font.Bold = true;
            ws.Range(row, 1, row, cols.Count - 1).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
            var cTot = ws.Cell(row, cols.Count);
            cTot.Value = (double)totIngresos;
            cTot.Style.NumberFormat.Format = FormatoMonedaExcel();
            cTot.Style.Font.Bold = true;
            cTot.Style.Font.FontColor = XLColor.FromHtml("#16A34A");
        }
        else
        {
            ws.Range(row, 1, row, cols.Count).Merge().Value = $"TOTAL ACCESOS REGISTRADOS: {registros.Count} (Socios: {cantSocios} · Visitas de día: {cantVisDia})";
            ws.Range(row, 1, row, cols.Count).Style.Font.Bold = true;
            ws.Range(row, 1, row, cols.Count).Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Right;
        }

        var dataRange = ws.Range(dataStartRow - 1, 1, Math.Max(row, dataStartRow), cols.Count);
        dataRange.Style.Border.InsideBorder = XLBorderStyleValues.Thin;
        dataRange.Style.Border.InsideBorderColor = XLColor.FromHtml("#E2E8F0");
        dataRange.Style.Border.OutsideBorder = XLBorderStyleValues.Medium;
        dataRange.Style.Border.OutsideBorderColor = XLColor.FromHtml("#1E293B");

        for (int i = 0; i < cols.Count; i++)
        {
            ws.Column(i + 1).Width = cols[i].Width;
        }

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }

    // ── 7. BALANCE MENSUAL: INGRESOS, GASTOS Y UTILIDAD NETA ───────────────
    public static byte[] GenerarBalanceMensualXlsx(
        string periodoLabel,
        string gymNombre,
        byte[]? logoBytes,
        decimal totalPagos,
        decimal totalVentas,
        decimal totalVisitas,
        decimal totalIngresos,
        decimal totalGastos,
        decimal totalNeto,
        List<Gasto> gastos,
        List<Pago> pagos,
        List<Detallesalidum> ventas,
        List<Registro> visitas)
    {
        using var wb = new XLWorkbook();
        var ws = wb.Worksheets.Add("Balance mensual");
        ConfigurarPaginaCarta(ws, XLPageOrientation.Landscape);

        int row = AgregarEncabezado(ws, gymNombre, "BALANCE MENSUAL", periodoLabel, logoBytes, 6);

        row++;
        ws.Row(row).Height = 34;
        var kpis = new[]
        {
            ("Pagos de membresías", totalPagos, "#EFF6FF", "#1E40AF"),
            ("Ventas de productos", totalVentas, "#F0FDF4", "#166534"),
            ("Visitas de día", totalVisitas, "#FAF5FF", "#6B21A8"),
            ("Ingreso total", totalIngresos, "#ECFDF5", "#047857"),
            ("Gastos totales", totalGastos, "#FEF2F2", "#991B1B"),
            ("Ganancia neta", totalNeto, "#FFFBEB", "#92400E")
        };
        for (int i = 0; i < kpis.Length; i++)
        {
            var c = ws.Cell(row, i + 1);
            c.Value = kpis[i].Item1 + "\n" + FormatearMonedaTexto(kpis[i].Item2);
            c.Style.Alignment.WrapText = true;
            c.Style.Alignment.Horizontal = XLAlignmentHorizontalValues.Center;
            c.Style.Font.Bold = true;
            c.Style.Font.FontColor = XLColor.FromHtml(kpis[i].Item4);
            c.Style.Fill.BackgroundColor = XLColor.FromHtml(kpis[i].Item3);
            c.Style.Border.OutsideBorder = XLBorderStyleValues.Thin;
        }

        row += 2;
        ws.Cell(row, 1).Value = "Resumen de gastos por categoría";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 11;
        row++;

        string[] headersCategoria = { "Categoría", "Monto" };
        for (int i = 0; i < headersCategoria.Length; i++)
        {
            var c = ws.Cell(row, i + 1);
            c.Value = headersCategoria[i];
            c.Style.Font.Bold = true;
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#1E293B");
        }

        foreach (var grupo in gastos.GroupBy(g => g.Categoria).OrderByDescending(g => g.Sum(x => x.Monto)))
        {
            row++;
            ws.Cell(row, 1).Value = grupo.Key;
            ws.Cell(row, 2).Value = (double)grupo.Sum(g => g.Monto);
            ws.Cell(row, 2).Style.NumberFormat.Format = FormatoMonedaExcel();
        }

        row++;
        ws.Cell(row, 1).Value = "TOTAL GASTOS";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 2).Value = (double)totalGastos;
        ws.Cell(row, 2).Style.NumberFormat.Format = FormatoMonedaExcel();
        ws.Cell(row, 2).Style.Font.Bold = true;

        row += 2;
        ws.Cell(row, 1).Value = "Detalle de gastos";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 11;
        row++;

        string[] headersGastos = { "Fecha", "Concepto", "Categoría", "Método", "Monto", "Notas" };
        for (int i = 0; i < headersGastos.Length; i++)
        {
            var c = ws.Cell(row, i + 1);
            c.Value = headersGastos[i];
            c.Style.Font.Bold = true;
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#334155");
        }

        foreach (var gasto in gastos.OrderBy(g => g.Fecha).ThenBy(g => g.IdGasto))
        {
            row++;
            ws.Cell(row, 1).Value = gasto.Fecha.ToString("dd/MM/yyyy");
            ws.Cell(row, 2).Value = gasto.Concepto;
            ws.Cell(row, 3).Value = gasto.Categoria;
            ws.Cell(row, 4).Value = gasto.MetodoPago;
            ws.Cell(row, 5).Value = (double)gasto.Monto;
            ws.Cell(row, 5).Style.NumberFormat.Format = FormatoMonedaExcel();
            ws.Cell(row, 6).Value = gasto.Notas ?? "";
        }

        row += 2;
        ws.Cell(row, 1).Value = "Detalle de ingresos";
        ws.Cell(row, 1).Style.Font.Bold = true;
        ws.Cell(row, 1).Style.Font.FontSize = 11;
        row++;

        string[] headersIngresos = { "Tipo", "Fecha", "Concepto / Socio", "Método", "Monto" };
        for (int i = 0; i < headersIngresos.Length; i++)
        {
            var c = ws.Cell(row, i + 1);
            c.Value = headersIngresos[i];
            c.Style.Font.Bold = true;
            c.Style.Font.FontColor = XLColor.White;
            c.Style.Fill.BackgroundColor = XLColor.FromHtml("#0369A1");
        }

        foreach (var pago in pagos.OrderBy(p => p.FechaCreacion))
        {
            row++;
            ws.Cell(row, 1).Value = "Pago membresía";
            ws.Cell(row, 2).Value = pago.FechaCreacion?.ToString("dd/MM/yyyy") ?? pago.FechaPago.ToString("dd/MM/yyyy");
            ws.Cell(row, 3).Value = pago.IdSocioNavigation?.NombreCompleto ?? $"Socio #{pago.IdSocio}";
            ws.Cell(row, 4).Value = pago.MetodoPago;
            ws.Cell(row, 5).Value = (double)pago.Monto;
            ws.Cell(row, 5).Style.NumberFormat.Format = FormatoMonedaExcel();
        }

        foreach (var venta in ventas
                     .Where(v => v.IdSalidaNavigation?.EsCredito != true)
                     .OrderBy(v => v.IdSalidaNavigation?.FechaCreacion))
        {
            row++;
            ws.Cell(row, 1).Value = "Venta producto";
            ws.Cell(row, 2).Value = venta.IdSalidaNavigation?.FechaCreacion?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(row, 3).Value = venta.IdProductoNavigation?.Nombre ?? $"Producto #{venta.IdProducto}";
            ws.Cell(row, 4).Value = venta.IdSalidaNavigation?.MetodoPago ?? "Efectivo";
            decimal montoVenta = (venta.PrecioUnitario ?? 0m) * venta.Cantidad;
            ws.Cell(row, 5).Value = (double)montoVenta;
            ws.Cell(row, 5).Style.NumberFormat.Format = FormatoMonedaExcel();
        }

        foreach (var visita in visitas.OrderBy(v => v.FechaCreacion))
        {
            row++;
            ws.Cell(row, 1).Value = "Visita de día";
            ws.Cell(row, 2).Value = visita.FechaCreacion?.ToString("dd/MM/yyyy") ?? "";
            ws.Cell(row, 3).Value = string.IsNullOrWhiteSpace(visita.NombreVisita) ? "Visitante" : visita.NombreVisita;
            ws.Cell(row, 4).Value = "Efectivo";
            ws.Cell(row, 5).Value = (double)visita.PrecioVisita;
            ws.Cell(row, 5).Style.NumberFormat.Format = FormatoMonedaExcel();
        }

        for (int i = 1; i <= 6; i++)
        {
            ws.Column(i).Width = i switch
            {
                1 => 18,
                2 => 16,
                3 => 30,
                4 => 16,
                5 => 16,
                _ => 30
            };
        }

        ws.Range(1, 1, Math.Max(row, 3), 6).Style.Border.OutsideBorder = XLBorderStyleValues.Thin;

        using var msOut = new MemoryStream();
        wb.SaveAs(msOut);
        return msOut.ToArray();
    }
}

public class SocioDeudorItemDto
{
    public int IdSocio { get; set; }
    public string NombreCompleto { get; set; } = "";
    public string Dni { get; set; } = "";
    public string Telefono { get; set; } = "";
    public string PlanActual { get; set; } = "";
    public string VigenciaActual { get; set; } = "";
    public decimal DeudaProductos { get; set; }
    public decimal DeudaMembresias { get; set; }
    public decimal DeudaTotal => DeudaProductos + DeudaMembresias;
}
