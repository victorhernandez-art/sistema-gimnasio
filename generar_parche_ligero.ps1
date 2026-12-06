# ==============================================================================
#  GymWeb - Generador de Micro-Parche Ligero de Código / Vistas (~2 MB)
# ==============================================================================
$ErrorActionPreference = "Stop"

$root = $PSScriptRoot
$dist = Join-Path $root "dist"
$patchOut = Join-Path $dist "Parche-Ligero"
$patchFiles = Join-Path $patchOut "archivos"
$tempBuild = Join-Path $dist "temp_light_build"
$zipOut = Join-Path $dist "Parche_GymWeb_v2.6.7.zip"

Write-Host "`n============================================================" -ForegroundColor Cyan
Write-Host "   GENERANDO PARCHE LIGERO GYMWEB v2.6.7" -ForegroundColor Cyan
Write-Host "   (Actualizaciones de código C#, vistas Razor y correcciones)" -ForegroundColor Cyan
Write-Host "============================================================`n" -ForegroundColor Cyan

# 1. Limpieza previa
Write-Host " [1/4] Limpiando salidas anteriores..." -ForegroundColor Yellow
if (Test-Path $patchOut) { Remove-Item -Recurse -Force $patchOut }
if (Test-Path $tempBuild) { Remove-Item -Recurse -Force $tempBuild }
New-Item -ItemType Directory -Force -Path $patchFiles | Out-Null

# 2. Compilar GymWeb (Release)
Write-Host " [2/4] Compilando GymWeb (Release)..." -ForegroundColor Yellow
$gymWebProj = Join-Path $root "GymWeb\GymWeb.csproj"
& dotnet publish $gymWebProj -c Release -o $tempBuild --nologo -v quiet

# 3. Copiar GymWeb.dll, vistas y assets modificados
Write-Host " [3/4] Preparando archivos esenciales de actualización..." -ForegroundColor Yellow
Copy-Item -Force (Join-Path $tempBuild "GymWeb.dll") (Join-Path $patchFiles "GymWeb.dll")
Copy-Item -Force (Join-Path $tempBuild "GymWeb.pdb") (Join-Path $patchFiles "GymWeb.pdb")
if (Test-Path (Join-Path $root "Publish\GymWeb.runtimeconfig.json")) {
    Copy-Item -Force (Join-Path $root "Publish\GymWeb.runtimeconfig.json") (Join-Path $patchFiles "GymWeb.runtimeconfig.json")
}

# Usar el visor nativo autocontenido x64 probado de GymApp_bin
$selfContainedApp = Join-Path $root "GymApp_bin"
if (Test-Path (Join-Path $selfContainedApp "Gym.exe")) {
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.exe") (Join-Path $patchFiles "Gym.exe")
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.dll") (Join-Path $patchFiles "Gym.dll")
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.pdb") (Join-Path $patchFiles "Gym.pdb")
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.runtimeconfig.json") (Join-Path $patchFiles "Gym.runtimeconfig.json")
    
    # Sincronizar también en la raíz y en Publish
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.exe") (Join-Path $root "Gym.exe") -ErrorAction SilentlyContinue
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.dll") (Join-Path $root "Gym.dll") -ErrorAction SilentlyContinue
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.runtimeconfig.json") (Join-Path $root "Gym.runtimeconfig.json") -ErrorAction SilentlyContinue
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.exe") (Join-Path $root "Publish\Gym.exe") -ErrorAction SilentlyContinue
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.dll") (Join-Path $root "Publish\Gym.dll") -ErrorAction SilentlyContinue
    Copy-Item -Force (Join-Path $selfContainedApp "Gym.runtimeconfig.json") (Join-Path $root "Publish\Gym.runtimeconfig.json") -ErrorAction SilentlyContinue
}

if (Test-Path (Join-Path $tempBuild "wwwroot")) {
    Copy-Item -Recurse -Force (Join-Path $tempBuild "wwwroot") (Join-Path $patchFiles "wwwroot")
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $patchFiles "wwwroot\img\logo-custom.png")
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $patchFiles "wwwroot\img\fondo-custom.jpg")
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $patchFiles "wwwroot\img\socios")
    Remove-Item -Force -ErrorAction SilentlyContinue (Join-Path $patchFiles "wwwroot\img\productos\prod_*.*")
    Remove-Item -Recurse -Force -ErrorAction SilentlyContinue (Join-Path $patchFiles "wwwroot\backups")
}

# Incluir Puente Biométrico DigitalPersona (compilado)
$dpSource = Join-Path $root "DigitalPersonaBridge\publish"
Write-Host "       Compilando puente DigitalPersonaBridge..." -ForegroundColor Gray
& dotnet publish (Join-Path $root "DigitalPersonaBridge\DigitalPersonaBridge.csproj") -c Release -r win-x64 --self-contained true -o $dpSource --nologo -v quiet
if (Test-Path $dpSource) {
    $dpDest = Join-Path $patchFiles "PuenteBiometrico"
    Copy-Item -Recurse -Force $dpSource $dpDest
    Write-Host "       Puente biometrico DigitalPersona incluido." -ForegroundColor Green
}

# Incluir Modulo WhatsApp Gateway (Envio Masivo 100% Automatico sin navegador)
$waSource = Join-Path $root "WhatsAppGateway"
if (Test-Path $waSource) {
    $waDest = Join-Path $patchFiles "WhatsAppGateway"
    if (-not (Test-Path $waDest)) { New-Item -ItemType Directory -Path $waDest -Force | Out-Null }
    Copy-Item -Force (Join-Path $waSource "server.js") $waDest
    Copy-Item -Force (Join-Path $waSource "package.json") $waDest
    Copy-Item -Force (Join-Path $waSource "INICIAR-WHATSAPP-GATEWAY.bat") $waDest
    if (Test-Path (Join-Path $waSource "node_modules")) {
        $waDestModules = Join-Path $waDest "node_modules"
        if (-not (Test-Path $waDestModules)) { New-Item -ItemType Directory -Path $waDestModules -Force | Out-Null }
        robocopy (Join-Path $waSource "node_modules") $waDestModules /E /R:1 /W:1 /NP | Out-Null
    }
    Copy-Item -Force (Join-Path $waSource "INICIAR-WHATSAPP-GATEWAY.bat") (Join-Path $patchOut "INICIAR-WHATSAPP-GATEWAY.bat") -ErrorAction SilentlyContinue
    Write-Host "       Modulo WhatsApp Gateway incluido." -ForegroundColor Green
}

# Copiar script de actualización automática y utilitarios
Copy-Item -Force (Join-Path $root "Publish\ACTUALIZAR.bat") (Join-Path $patchOut "ACTUALIZAR.bat")
Copy-Item -Force (Join-Path $root "Publish\actualizar.ps1") (Join-Path $patchOut "actualizar.ps1")
Copy-Item -Force (Join-Path $root "Publish\Iniciar GymWeb.bat") (Join-Path $patchFiles "Iniciar GymWeb.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "Publish\AbrirGymWeb.vbs") (Join-Path $patchFiles "AbrirGymWeb.vbs") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "HABILITAR-RED-LAN.bat") (Join-Path $patchFiles "HABILITAR-RED-LAN.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "INICIAR-PUENTE-BIOMETRICO.bat") (Join-Path $patchFiles "INICIAR-PUENTE-BIOMETRICO.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "INICIAR-PUENTE-BIOMETRICO.bat") (Join-Path $patchOut "INICIAR-PUENTE-BIOMETRICO.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "PROBAR-LECTOR-USB.bat") (Join-Path $patchFiles "PROBAR-LECTOR-USB.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "PROBAR-LECTOR-USB.bat") (Join-Path $patchOut "PROBAR-LECTOR-USB.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "PROBAR-LECTOR-USB.ps1") (Join-Path $patchFiles "PROBAR-LECTOR-USB.ps1") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "INSTALAR-DRIVER-LECTOR-HUELLA.bat") (Join-Path $patchFiles "INSTALAR-DRIVER-LECTOR-HUELLA.bat") -ErrorAction SilentlyContinue
Copy-Item -Force (Join-Path $root "INSTALAR-DRIVER-LECTOR-HUELLA.bat") (Join-Path $patchOut "INSTALAR-DRIVER-LECTOR-HUELLA.bat") -ErrorAction SilentlyContinue

# Incluir instalador del driver de huella DigitalPersona (setup_x64.msi)
$driverSrc = Join-Path $root "Controlador-DigitalPersona"
if (Test-Path $driverSrc) {
    Copy-Item -Recurse -Force $driverSrc (Join-Path $patchFiles "Controlador-DigitalPersona")
    Copy-Item -Recurse -Force $driverSrc (Join-Path $patchOut "Controlador-DigitalPersona")
    Write-Host "       Controlador oficial DigitalPersona (setup_x64.msi) incluido." -ForegroundColor Green
}

# Generar archivo de instrucciones amigable para el cliente
$readmePath = Join-Path $patchOut "LEEME_INSTRUCCIONES.txt"
$readmeText = @"
========================================================================
   GYMPRO / GYMWEB - PARCHE DE ACTUALIZACION v2.6.7
   Módulos licenciados + Balance mensual con gastos y utilidad neta
========================================================================

¿COMO INSTALAR EL PARCHE? (SUPER FACIL - 1 PASO)
------------------------------------------------------------------------
1. Extrae (descomprime) este archivo ZIP en cualquier carpeta.
2. Cierra el sistema GymPro si lo tienes abierto.
3. Haz clic derecho en 'ACTUALIZAR.bat' y selecciona:
   -> 'Ejecutar como administrador'.
4. Espera a que termine (toma unos segundos). ¡Y LISTO!

NOTA DE SEGURIDAD PARA TU BASE DE DATOS:
Tus socios, cobros, fotos, licencias, membresias y pagos NO se tocan ni se borran.
Tu base de datos queda 100% intacta y segura.

NOVEDADES Y CORRECCIONES EN ESTE PARCHE v2.6.7:
------------------------------------------------------------------------
1. ENTORNO DE MÓDULOS ADICIONALES:
   - Nueva pestaña 'Módulos' en Configuración.
   - Activación permanente vinculada al Hardware PC ID.
   - Protección del servidor para impedir abrir módulos no autorizados.

2. MÓDULO BALANCE MENSUAL:
   - Nueva tarjeta visible dentro de Reportes.
   - Pagos de membresías, ventas de productos y visitas de día agrupados por mes.
   - Registro y eliminación de gastos por categoría.
   - Cálculo automático de ingreso total, gastos totales y ganancia neta.

3. ACTIVADOR DE LICENCIAS:
   - Generador de módulos con claves GYMMOD1 firmadas mediante RSA.
   - Las claves pueden copiarse para WhatsApp y permanecer vinculadas a un equipo.
========================================================================
"@
[System.IO.File]::WriteAllText($readmePath, $readmeText, [System.Text.Encoding]::UTF8)

(Get-Item (Join-Path $patchOut "ACTUALIZAR.bat")).LastWriteTime = Get-Date
(Get-Item (Join-Path $patchOut "actualizar.ps1")).LastWriteTime = Get-Date

try { Remove-Item -Recurse -Force $tempBuild -ErrorAction SilentlyContinue } catch { }
try { Remove-Item -Recurse -Force $tempAppBuild -ErrorAction SilentlyContinue } catch { }

# 4. Empaquetar ZIP ligero
Write-Host " [4/4] Creando archivo ZIP del parche v2.6.7..." -ForegroundColor Yellow
if (Test-Path $zipOut) { Remove-Item -Force $zipOut }

Add-Type -AssemblyName System.IO.Compression.FileSystem
[System.IO.Compression.ZipFile]::CreateFromDirectory($patchOut, $zipOut, [System.IO.Compression.CompressionLevel]::Optimal, $false)

$zipItem = Get-Item $zipOut
$sizeMb = [math]::Round($zipItem.Length / 1MB, 2)

$legacyZipOut = Join-Path $dist "Parche_Ligero_GymWeb.zip"
Copy-Item -Force $zipOut $legacyZipOut
Write-Host "  Copia de compatibilidad generada:" -ForegroundColor Gray
Write-Host "  Ruta:   $legacyZipOut" -ForegroundColor Cyan

Write-Host "`n============================================================" -ForegroundColor Green
Write-Host " ¡PARCHE v2.6.7 GENERADO CON ÉXITO!" -ForegroundColor Green
Write-Host " Archivo listo para subir a GitHub Release / Enviar a Clientes:" -ForegroundColor Green
Write-Host "  Ruta:   $zipOut" -ForegroundColor Cyan
Write-Host "  Tamaño: $sizeMb MB" -ForegroundColor Cyan
Write-Host "============================================================`n" -ForegroundColor Green


