# 🍅 pomo — Pomodoro, dört yüzde

Odaklanmak için yazılmış pomodoro zamanlayıcılar. Aynı işi dört ayrı yüzden yapar: **terminal**, **masaüstü (Windows)**, **mobil (iPhone / Android)** ve **tarayıcı**.

| Sürüm | Nerede çalışır | Dosya |
| --- | --- | --- |
| 🖥 **Terminal** | Terminal / komut satırı (Python) | [`pomo/`](pomo) |
| 🪟 **Masaüstü** | Windows (C# / WinForms) | [`desktop/`](desktop) |
| 📱 **Mobil** | iPhone / iPad (Safari) ve Android (Chrome) — kurulabilir web uygulaması | [`mobile/`](mobile) |
| 🌐 **Tarayıcı** | Her tarayıcı, tek HTML dosyası | [`desktop/web-timer.html`](desktop/web-timer.html) |

Hepsi aynı akışı izler: **25 dk çalış → 5 dk kısa mola**, her 4 seansın ardından **uzun mola**. Süreler, otomatik geçiş ve sesli uyarı ayarlanabilir; tamamlanan seanslar kaydedilir.

## ⬇️ Hemen indir (Windows)

[![Windows için indir](https://img.shields.io/badge/⬇_Odak.exe_indir-Windows_10%2F11-ff7a59?style=for-the-badge)](https://github.com/Solar-eng/CLI-Pomodoro-Timer/releases/download/v1.0.0/Odak-1.0.0-win-x64.zip)

[**`Odak-1.0.0-win-x64.zip`**](https://github.com/Solar-eng/CLI-Pomodoro-Timer/releases/download/v1.0.0/Odak-1.0.0-win-x64.zip) — 41 MB · kurulum yok, .NET gerekmez
· ya da [sürüm sayfası](https://github.com/Solar-eng/CLI-Pomodoro-Timer/releases/latest)

1. Zip'i indir, bir klasöre çıkar.
2. `Odak.exe`'yi çift tıkla. Windows "Bilinmeyen yayıncı" derse **Ek bilgi → Yine de çalıştır**.
3. İstersen `Odak.exe`'yi masaüstüne kopyala.

> Kaynak koddan kendin derlemek istersen aşağıdaki *Masaüstü sürümü* bölümüne bak.

## 📱 iPhone ve Android'de kullan

Odak mobilde de aynı uygulama: **kurulum yok, mağaza yok** — tarayıcıdan açıp ana ekrana ekliyorsun, sonrasında simgeden açılıp tam ekran çalışıyor (internet gerekmez).

[![Mobilde aç](https://img.shields.io/badge/📱_Mobilde_aç-Odak-4fd1c5?style=for-the-badge)](https://solar-eng.github.io/CLI-Pomodoro-Timer/mobile/)

**Bağlantı:** `https://solar-eng.github.io/CLI-Pomodoro-Timer/mobile/`

| Telefon | Adımlar |
| --- | --- |
| **iPhone / iPad (Safari)** | Bağlantıyı Safari'de aç → **Paylaş** ⬆️ → **Ana Ekrana Ekle** → Ekle |
| **Android (Chrome)** | Bağlantıyı Chrome'da aç → sağ üst **⋮** → **Ana ekrana ekle** / **Uygulamayı yükle** → Ekle |

Mobil sürümde olanlar:
- Telefona uyan tek sütunlu düzen, güvenli alan (çentik) desteği, büyük dokunma hedefleri
- **Ekran açık kalır:** sayaç çalışırken telefon uykuya geçmez (Wake Lock)
- **Anında açılır:** ilk açılıştan sonra dosyalar cihazda tutulur, her açılışta ağ beklenmez; güncellemeler arka planda sessizce alınır (service worker, cache-first)
- **Çevrimdışı çalışır:** bir kez açıldıktan sonra internet gerekmez
- Uygulama simgesi, tam ekran (standalone) görünüm, kısayoldan "Odak başlat" / "Kısa mola"
- Görevler, ayarlar ve seans geçmişi cihazda saklanır

Kendi sunucunda yayınlamak istersen: `mobile/` klasörünü herhangi bir statik hosting'e (GitHub Pages, Netlify, Vercel…) kopyala, hepsi bu. Zip olarak da indirebilirsin: [`Odak-mobile.zip`](https://github.com/Solar-eng/CLI-Pomodoro-Timer/releases/latest/download/Odak-mobile.zip)

---

## 🩺 Ağ testi (otomatik)

İnternetin hızını, gecikmesini ve DNS sürelerini ölçen iki otomasyon var. **Hiçbiri ayar değiştirmez**, yalnızca ölçer ve raporlar.

| Nerede | Ne zaman | Ne ölçer | Dosya |
| --- | --- | --- | --- |
| 💻 Bu bilgisayar (Windows) | elle: `powershell -NoProfile -ExecutionPolicy Bypass -File scripts\ag-testi.ps1` (`-Json` ile makine okunur çıktı) | indirme (tek + 4 paralel akış), yükleme, ping, DNS (modem / 1.1.1.1 / 8.8.8.8), Wi-Fi kanalı–sinyal, modem arayüzü | [`scripts/ag-testi.ps1`](scripts/ag-testi.ps1) |
| ☁️ GitHub Actions | her `main` push'unda, her pazartesi 09:00 (TR) ve elle | DNS çözümleyicileri, indirme/yükleme hızı, ping + Odak mobil duman testi | [`.github/workflows/ag-testi.yml`](.github/workflows/ag-testi.yml) |

> Actions sunucusu **kendi Wi-Fi'ından ve Superbox modeminden geçmez**; oradaki testler bulut tarafını (dış hat, DNS) ölçer. Ev hattı ölçümü bilgisayardaki betikle yapılır. Raporlar depo → **Actions → Ağ Testi** çalıştırmasının günlüklerinde durur.

---

## 🖥 Terminal sürümü — `pomo`

Şık, hızlı ve dikkat dağıtmayan bir pomodoro; terminalden çıkmadan çalışır.

### Özellikler
- **Canlı ilerleme çubuğu:** Çalışma ve mola sürelerini renkli terminal çıktısıyla gerçek zamanlı izle.
- **Masaüstü bildirimleri:** Seans bitince anında haber verir (platformlar arası).
- **Seans kaydı:** Tamamlanan pomodorolar yerel bir SQLite veritabanına yazılır.
- **İstatistik:** Günlük ve toplam odak süresini doğrudan komut satırından gör.
- **Ayarlanabilir:** Çalışma/mola sürelerini ve tur sayısını kendine göre belirle.

### Kurulum
```bash
git clone https://github.com/Solar-eng/CLI-Pomodoro-Timer.git
cd CLI-Pomodoro-Timer
pip install -e .
pomo --help
```

---

## 🪟 Masaüstü sürümü — `desktop/`

Windows'ta çalışan, kendi çizen koyu temalı bir WinForms uygulaması. Kurulum istemez: tek dosya.

### Özellikler
- **Yuvarlak sayaç halkası** ve karta gömülü ışık efekti; Odak / Kısa mola / Uzun mola sekmeleri
- **Görev listesi:** Görev ekle, seç, tamamlandı işaretle; her görevin kaç pomodoro aldığı görünür
- **Ayarlar:** odak, kısa/uzun mola süreleri, uzun mola aralığı, otomatik geçiş, sesli uyarı, "üstte kal"
- **Kayıt:** Bugün / toplam seans, toplam dakika ve günün seans geçmişi
- **Klavye:** `Boşluk` başlat/duraklat, `R` sıfırla, `Esc` kapat
- Kenarlıksız pencere, sürükleyerek taşıma, kenarlardan boyutlandırma

Veriler `%APPDATA%\Odak\state.json` dosyasında tutulur.

### Derleme
```bash
cd desktop
dotnet publish -c Release -r win-x64 --self-contained true \
  -p:PublishSingleFile=true -p:EnableCompressionInSingleFile=true -o out
# çıktı: out/Odak.exe  (tek dosya, .NET kurulumu gerekmez)
```
Gereken: .NET 10 SDK (yalnızca derlemek için).

![Önizleme](desktop/onizleme.png)

---

## 🌐 Tarayıcı sürümü — `desktop/web-timer.html`

Tek HTML dosyası; çift tıklayıp açar, internet gerekmez. Görevler, ayarlar ve seans geçmişi tarayıcının yerel deposunda kalıcıdır. Masaüstü uygulamasıyla aynı tasarımı ve aynı akışı paylaşır.

---

## 📄 Lisans

MIT
