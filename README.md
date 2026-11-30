# 🍅 pomo — Pomodoro, üç yüzde

Odaklanmak için yazılmış pomodoro zamanlayıcılar. Aynı işi üç ayrı yüzden yapar: **terminal**, **masaüstü** ve **tarayıcı**.

| Sürüm | Nerede çalışır | Dosya |
| --- | --- | --- |
| 🖥 **Terminal** | Terminal / komut satırı (Python) | [`pomo/`](pomo) |
| 🪟 **Masaüstü** | Windows (C# / WinForms) | [`desktop/`](desktop) |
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
