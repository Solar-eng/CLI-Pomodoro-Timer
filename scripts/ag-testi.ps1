# Ağ Testi — bu bilgisayarda (Windows) çalışır
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ag-testi.ps1
#   powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ag-testi.ps1 -Json
#
# Ne ölçer: indirme (tek + paralel akış), yükleme, gecikme (ping), DNS süreleri
# (önbellekte olmayan sorgu), Wi-Fi bağlantısı ve modem arayüzü.
# Hiçbir ayarı değiştirmez: yalnızca okur ve raporlar.

param(
  [switch]$Json,
  [string]$Modem = "192.168.1.1"
)

$ErrorActionPreference = "Continue"
$ProgressPreference = "SilentlyContinue"
$r = [ordered]@{
  zaman       = (Get-Date).ToString("yyyy-MM-dd HH:mm:ss zzz")
  bilgisayar  = $env:COMPUTERNAME
  indirme_tek = @()   # B/s
  indirme_par = $null # B/s (4 akış toplamı)
  yukleme     = @()   # B/s
  ping_ms     = [ordered]@{}
  dns_ms      = [ordered]@{}
  wifi        = $null
  modem       = $null
}

function Format-Speed([double]$bps) { "{0:N1} MB/s ({1:N0} Mbps)" -f ($bps / 1MB), ($bps * 8 / 1MB) }

# --- indirme: tek akış, 3 ölçüm -------------------------------------------
1..3 | ForEach-Object {
  $out = curl.exe -s -o NUL -w "%{speed_download}" "https://speed.cloudflare.com/__down?bytes=20000000&r=$_"
  if ($out -match '^\d') { $r.indirme_tek += [double]$out }
}

# --- indirme: 4 paralel akış ----------------------------------------------
# Tek bir PowerShell süreci içinde 4 eşzamanlı HTTP akışı (.NET HttpClient).
$r.indirme_par = 0
try {
  Add-Type -AssemblyName System.Net.Http
  $client = [System.Net.Http.HttpClient]::new()
  $client.Timeout = [TimeSpan]::FromSeconds(60)
  $secs = 15
  $sw = [Diagnostics.Stopwatch]::StartNew()
  $tasks = 1..4 | ForEach-Object {
    $url = "https://speed.cloudflare.com/__down?bytes=$($secs * 4000000)&p=$_"
    $client.GetByteArrayAsync($url)
  }
  [Threading.Tasks.Task]::WaitAll($tasks, 120000) | Out-Null
  $sw.Stop()
  $bytes = 0
  foreach ($t in $tasks) { if ($t.Status -eq 'RanToCompletion') { $bytes += $t.Result.Length } }
  if ($bytes -gt 0 -and $sw.Elapsed.TotalSeconds -gt 0) {
    $r.indirme_par = [double]$bytes / $sw.Elapsed.TotalSeconds
  }
  $client.Dispose()
} catch { $r.indirme_par = 0 }

# --- yükleme: 8 MB, 3 ölçüm -----------------------------------------------
$tmp = Join-Path $env:TEMP "ag-testi-up.bin"
$bytes = New-Object byte[] (8MB)
(New-Object Random).NextBytes($bytes)
[IO.File]::WriteAllBytes($tmp, $bytes)
1..3 | ForEach-Object {
  $out = curl.exe -s -o NUL -w "%{speed_upload}" -X POST --data-binary "@$tmp" "https://speed.cloudflare.com/__up?r=$_"
  if ($out -match '^\d') { $r.yukleme += [double]$out }
}
Remove-Item $tmp -ErrorAction SilentlyContinue

# --- gecikme ---------------------------------------------------------------
foreach ($h in "1.1.1.1", "8.8.8.8", "github.com") {
  $p = Test-Connection -ComputerName $h -Count 4 -ErrorAction SilentlyContinue |
       Measure-Object -Property ResponseTime -Average -Minimum -Maximum
  if ($p -and $p.Count) { $r.ping_ms[$h] = [ordered]@{ ort = [math]::Round($p.Average,0); min = $p.Minimum; max = $p.Maximum } }
  else { $r.ping_ms[$h] = "yanıt yok" }
}

# --- DNS: önbellekte olmayan adlar ----------------------------------------
foreach ($ns in "192.168.1.1", "1.1.1.1", "8.8.8.8") {
  $times = @()
  1..3 | ForEach-Object {
    $name = "hiz-{0}-{1}.google.com" -f (Get-Random -Maximum 99999), [DateTimeOffset]::UtcNow.ToUnixTimeSeconds()
    $t0 = Get-Date
    Resolve-DnsName -Name $name -Server $ns -DnsOnly -ErrorAction SilentlyContinue | Out-Null
    $ms = [math]::Round(((Get-Date) - $t0).TotalMilliseconds, 0)
    if ($ms -gt 3000) {
      # zaman aşımı / tekrar deneme: ölçümü kirletmesin, bir kez daha sor
      $t0 = Get-Date
      Resolve-DnsName -Name $name -Server $ns -DnsOnly -ErrorAction SilentlyContinue | Out-Null
      $ms = [math]::Round(((Get-Date) - $t0).TotalMilliseconds, 0)
    }
    $times += $ms
  }
  $r.dns_ms[$ns] = [ordered]@{ ort = [math]::Round(($times | Measure-Object -Average).Average, 0); olcumler = $times }
}

# --- Wi-Fi -----------------------------------------------------------------
$w = netsh wlan show interfaces
$r.wifi = [ordered]@{
  ssid   = (($w | Select-String '^\s+SSID\s+:').Line -split ':',2)[1].Trim()
  sinyal = (($w | Select-String '^\s+Signal\s+:').Line -split ':',2)[1].Trim()
  hiz    = (($w | Select-String '^\s+Receive rate').Line -split ':',2)[1].Trim()
  kanal  = (($w | Select-String '^\s+Channel\s+:').Line -split ':',2)[1].Trim()
}

# --- modem arayüzü (girişsiz) ---------------------------------------------
$code = curl.exe -sk -m 6 -o NUL -w "%{http_code}" "https://$Modem/" 2>$null
$r.modem = [ordered]@{ adres = "https://$Modem/"; durum = $code }

if ($Json) {
  $r | ConvertTo-Json -Depth 6
  return
}

Write-Host "`n=== Ağ Testi · $($r.zaman) · $($r.bilgisayar) ===`n"
Write-Host "İndirme (tek akış):  " + (($r.indirme_tek | ForEach-Object { Format-Speed $_ }) -join " · ")
Write-Host "İndirme (4 paralel): " + (Format-Speed $r.indirme_par)
Write-Host "Yükleme (8 MB):      " + (($r.yukleme | ForEach-Object { Format-Speed $_ }) -join " · ")
Write-Host "`nGecikme:"
foreach ($k in $r.ping_ms.Keys) {
  $v = $r.ping_ms[$k]
  if ($v -is [string]) { Write-Host ("  {0,-12} {1}" -f $k, $v) }
  else { Write-Host ("  {0,-12} ort {1} ms (min {2}, max {3})" -f $k, $v.ort, $v.min, $v.max) }
}
Write-Host "`nDNS (önbellekte olmayan sorgu):"
foreach ($k in $r.dns_ms.Keys) {
  $v = $r.dns_ms[$k]
  Write-Host ("  {0,-12} ort {1} ms   [{2}]" -f $k, $v.ort, ($v.olcumler -join ", "))
}
Write-Host "`nWi-Fi:  $($r.wifi.ssid) · sinyal $($r.wifi.sinyal) · $($r.wifi.hiz) · kanal $($r.wifi.kanal)"
Write-Host "Modem:  $($r.modem.adres) -> HTTP $($r.modem.durum)`n"
Write-Host "Not: ayar değiştirilmedi, yalnızca ölçüm yapıldı. -Json ile makine okunur çıktı alınır.`n"
