<#
 Documentación del flujo Blender -> Unity y de la sincronía: DOCS/FLUJO_BLENDER_UNITY.md
 Exporta os .blend de ASSETS a FBX dentro do proxecto Unity, segundo modelos_blender.json.
   .\exportar_fbx.ps1                               # todos
   .\exportar_fbx.ps1 -Modelo xeringas_escenario    # un (nome, ruta do .blend ou do .fbx)
   .\exportar_fbx.ps1 -SoDesfasados                 # so os que cambiaron dende a ultima exportacion
   -Blender <ruta a blender.exe>  (por defecto, a de modelos_blender.json)
#>
param([string]$Modelo = "", [switch]$SoDesfasados, [string]$Blender = "")
$ErrorActionPreference = "Stop"
$dir = $PSScriptRoot
$conf = Get-Content (Join-Path $dir "modelos_blender.json") -Raw -Encoding UTF8 | ConvertFrom-Json
$raiz = $dir; while ($raiz -and -not (Test-Path (Join-Path $raiz ".git"))) { $raiz = Split-Path $raiz -Parent }
if (-not $raiz) { throw "Non se atopou a raiz do repo (.git) dende $dir" }
if (-not $Blender) { $Blender = $conf.blender }
if (-not (Test-Path $Blender)) { throw "Non existe Blender en '$Blender' (usa -Blender ou edita modelos_blender.json)" }
$unity = Join-Path $raiz $conf.proxectoUnity
$rexistro = Join-Path $dir "rexistro_exportacions.json"
$py = Join-Path $dir "exportar_fbx.py"
$rex = @{}; if (Test-Path $rexistro) { (Get-Content $rexistro -Raw -Encoding UTF8 | ConvertFrom-Json).PSObject.Properties | % { $rex[$_.Name] = $_.Value } }
$fallos = 0; $feitos = 0
foreach ($m in $conf.modelos) {
  $blend = Join-Path $raiz $m.blend; $fbx = Join-Path $unity $m.fbx
  $nome = [IO.Path]::GetFileNameWithoutExtension($m.blend)
  if ($Modelo -and $Modelo -ne $nome -and $Modelo -ne $m.blend -and $Modelo -ne $m.fbx) { continue }
  if (-not (Test-Path $blend)) { Write-Warning "Falta o .blend: $($m.blend)"; $fallos++; continue }
  if ($SoDesfasados -and (Test-Path $fbx) -and $rex.ContainsKey($m.blend) -and
      $rex[$m.blend].blend_sha1 -eq (Get-FileHash $blend -Algorithm SHA1).Hash.ToLower() -and
      $rex[$m.blend].fbx_sha1 -eq (Get-FileHash $fbx -Algorithm SHA1).Hash.ToLower()) { "ao dia: $nome"; continue }
  "exportando $($m.blend) -> $($m.fbx)"
  $ErrorActionPreference = "Continue"
  $out = & $Blender -b $blend --factory-startup --python-exit-code 1 --python $py -- $fbx $rexistro $m.blend 2>&1 | Out-String
  $codigo = $LASTEXITCODE; $ErrorActionPreference = "Stop"
  if ($codigo -ne 0 -or $out -notmatch "EXPORTADO_FBX") { Write-Warning "ERRO exportando $($nome):"; $out; $fallos++ }
  else { ($out -split "\r?\n" | ? { $_ -match "EXPORTADO_FBX" }); $feitos++ }
}
"feitos=$feitos fallos=$fallos"
if ($fallos -gt 0) { exit 1 }
