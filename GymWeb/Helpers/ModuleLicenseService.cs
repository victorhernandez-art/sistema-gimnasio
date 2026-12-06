using System.Security.Cryptography;
using System.Text;
using System.Text.Json;
using System.Text.RegularExpressions;
using GymWeb.Models;
using Microsoft.EntityFrameworkCore;

namespace GymWeb.Helpers;

public class ModuleLicenseInfo
{
    public bool Valid { get; set; }
    public string Module { get; set; } = "";
    public string? PcId { get; set; }
    public DateTime? ExpireDate { get; set; }
    public string? Reason { get; set; }
}

public class ModuleLicensePayload
{
    public string pc { get; set; } = "";
    public string module { get; set; } = "";
    public string edition { get; set; } = "v1";
}

public class ModuleLicenseService
{
    private readonly GymContext _db;

    private const string PublicKeyXml = "<RSAKeyValue><Modulus>wAXvTvL+2T+l8V4DcEV3u+ZL8JVB88/vSGW52htJMbd7qTD97du46VHQhnS6l2EMeSc9ZC2DyAHgGVP3IGImPu8PNPdr+EQKI7euhLINBrFLU/xKpGaXDUG4YTIdNSV5+jXvn1ImiVAImPThukn9HZ1azGixTkkaV1ybCbQaArN5Ydi81+ZjBUhFX5Z+/s8ZrYduq7cTf1CVmRJovoGw50ED3m8f2OW5OC1HfaBAMsJQeMIgqYJjDNd6L66WsdUpbDRbta+HCYD7OIrbVF7pU6bRsYP/QMGvGL47noO8F6p0bB/e9HEg2/8RlNkRUhWjWwl+OV2NOtxOZ+lg1WgWCQ==</Modulus><Exponent>AQAB</Exponent></RSAKeyValue>";

    public ModuleLicenseService(GymContext db)
    {
        _db = db;
    }

    public static string NormalizeModule(string module)
        => Regex.Replace(module ?? "", @"[^a-zA-Z0-9_-]", "").ToUpperInvariant();

    public static string NormalizePcId(string pcId)
        => Regex.Replace(pcId ?? "", @"[^a-zA-Z0-9]", "").ToUpperInvariant();

    public async Task<bool> IsEnabledAsync(string module)
    {
        module = NormalizeModule(module);
        if (string.IsNullOrWhiteSpace(module)) return false;

        string pcId = NormalizePcId(LicenseService.GetPcId());
        var license = await _db.LicenciasModulo
            .AsNoTracking()
            .FirstOrDefaultAsync(x => x.Modulo == module && x.PcId == pcId && x.Activo);

        if (license == null) return false;

        return ValidateKey(pcId, module, license.ClaveActivacion).Valid;
    }

    public async Task<IReadOnlyList<LicenciaModulo>> GetLicensesAsync()
    {
        string pcId = NormalizePcId(LicenseService.GetPcId());
        return await _db.LicenciasModulo
            .AsNoTracking()
            .Where(x => x.PcId == pcId)
            .OrderBy(x => x.Modulo)
            .ToListAsync();
    }

    public async Task<(bool Success, string Message, ModuleLicenseInfo Info)> ActivateAsync(string key)
    {
        if (string.IsNullOrWhiteSpace(key))
            return (false, "Ingrese una clave de módulo.", new ModuleLicenseInfo { Reason = "Clave vacía" });

        key = key.Trim();
        string pcId = NormalizePcId(LicenseService.GetPcId());
        var info = ValidateKey(pcId, null, key);
        if (!info.Valid)
            return (false, info.Reason ?? "Clave de módulo no válida.", info);

        var existing = await _db.LicenciasModulo
            .FirstOrDefaultAsync(x => x.Modulo == info.Module && x.PcId == pcId);

        if (existing == null)
        {
            existing = new LicenciaModulo
            {
                Modulo = info.Module,
                PcId = pcId,
                FechaActivacion = DateTime.Now
            };
            _db.LicenciasModulo.Add(existing);
        }

        existing.ClaveActivacion = key;
        existing.FechaActivacion = DateTime.Now;
        existing.FechaExpiracion = null;
        existing.Activo = true;

        await _db.SaveChangesAsync();
        return (true, $"Módulo {info.Module} activado correctamente.", info);
    }

    public async Task<bool> DeactivateAsync(string module)
    {
        module = NormalizeModule(module);
        string pcId = NormalizePcId(LicenseService.GetPcId());
        var license = await _db.LicenciasModulo
            .FirstOrDefaultAsync(x => x.Modulo == module && x.PcId == pcId);
        if (license == null) return false;

        license.Activo = false;
        await _db.SaveChangesAsync();
        return true;
    }

    public ModuleLicenseInfo ValidateKey(string pcId, string? expectedModule, string key)
    {
        try
        {
            var parts = key.Trim().Split('.');
            if (parts.Length != 3 || parts[0] != "GYMMOD1")
                return new ModuleLicenseInfo { Reason = "Formato de clave de módulo no válido" };

            byte[] payloadBytes = DecodeBase64Url(parts[1]);
            byte[] signatureBytes = DecodeBase64Url(parts[2]);
            string payloadJson = Encoding.UTF8.GetString(payloadBytes);
            var payload = JsonSerializer.Deserialize<ModuleLicensePayload>(payloadJson);

            if (payload == null)
                return new ModuleLicenseInfo { Reason = "No se pudo leer la licencia del módulo" };

            string signedPcId = NormalizePcId(payload.pc);
            string signedModule = NormalizeModule(payload.module);
            pcId = NormalizePcId(pcId);

            if (signedPcId != pcId)
                return new ModuleLicenseInfo { Reason = "La licencia del módulo pertenece a otro equipo", Module = signedModule, PcId = signedPcId };

            if (!string.IsNullOrWhiteSpace(expectedModule) &&
                signedModule != NormalizeModule(expectedModule))
                return new ModuleLicenseInfo { Reason = "La licencia no corresponde al módulo solicitado", Module = signedModule, PcId = signedPcId };

            using var rsa = RSA.Create();
            rsa.FromXmlString(PublicKeyXml);
            bool signatureValid = rsa.VerifyData(payloadBytes, signatureBytes, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
            if (!signatureValid)
                return new ModuleLicenseInfo { Reason = "Firma criptográfica inválida", Module = signedModule, PcId = signedPcId };

            return new ModuleLicenseInfo
            {
                Valid = true,
                Module = signedModule,
                PcId = signedPcId,
                ExpireDate = null
            };
        }
        catch (Exception ex)
        {
            return new ModuleLicenseInfo { Reason = $"Clave inválida: {ex.Message}" };
        }
    }

    private static byte[] DecodeBase64Url(string value)
    {
        string padded = value.Replace('-', '+').Replace('_', '/');
        padded += (padded.Length % 4) switch
        {
            2 => "==",
            3 => "=",
            _ => ""
        };
        return Convert.FromBase64String(padded);
    }
}
