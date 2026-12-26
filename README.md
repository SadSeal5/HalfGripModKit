# HalfGripModKit

**Half Grip Demo** (Unity 6.3 Mono) için özel **ModLoader** ve tam özellikli **Sandbox** modu geliştirme kiti.

## Kurulum

### Release Paketinden (Önerilen)
GitHub Releases'tan `HalfGripModKit-v1.0.0.zip` dosyasını indirip bir klasöre çıkarın ve çalıştırın:

```powershell
.\install.ps1
```

### Kaynak Koddan
Oyunun `HalfGrip_Data\Managed\` klasöründeki Unity ve oyun referans DLL'lerini `.refs\` klasörüne kopyalayın, ardından:

```powershell
cd "D:\CODE ZIGA\HalfGripModKit"
.\modkit.ps1 install
```

Kurulum sırasında `HalfGrip_Data\ScriptingAssemblies.json` ve `RuntimeInitializeOnLoads.json` dosyaları otomatik olarak `.bak` uzantısıyla yedeklenir; `Assembly-CSharp.dll` **değiştirilmez**.

## Kaldırma

```powershell
.\modkit.ps1 uninstall
# Modlar klasörünü de silmek için:
.\modkit.ps1 uninstall -RemoveMods
```

## Oyun İçi Kısayollar

- **`F6`**: **Half Grip Sandbox** panelini aç / kapat
- **`F8`**: **ModLoader Yönetici & Log** panelini aç / kapat
- Her iki panelin sağ üstünde **`TR | EN`** anlık dil değiştirme düğmesi bulunur.

## Sandbox Sekmeleri (`F6`)

- **Araç & Silah (`Car & Gun`)**: God Mode, Sınırsız Mermi, Tanrı Silahı (`God Gun`), AimTest, HP kaydırıcısı/iyileştirme/hasar/patlatma, Nitro/SlowMo/Mermi/Can doldurma, canlı `Stats` çarpanları (Azami Hız, Motor Gücü, Fren, Tutuş, Downforce, Kütle, Silah Hasarı, Ekstra Saçma, HP Yenilenme, Can Çalma), Boost/Unflip/Piste Döndür, Rastgele Boya, Kokpit/Dış kamera ve Serbest Uçuş (`FreeFlight`).
- **Eşyalar (`Items`)**: Tüm `ItemCatalog` üzerinde arama + kategori filtresi, Envantere ekle / Doğrudan slota tak (`S1`/`S2`) / Mağaza sırasına koy (`Queue`) / Kilidi aç-kapat / Sil, Tümünü Ver / Hepsini Sil / Hepsini Aç / Ücretsiz Yenile.
- **Yarış & AI (`Race & AI`)**: Zaman Ölçeği (`0.05x` – `3.0x`, Duraklat, `KeepStep`), 1/2/4/8 veya isimli rakip çağırma, Düşman AI Dondurma, Ölümsüz Düşmanlar, `maxLaps` ayarı, canlı sıralama, tek tek veya toplu patlatma, Yarışı Yeniden Başlatma, Clip Record/Rewind.
- **Tur & Dünya (`Run & World`)**: Para ekle/ayarla + Sınırsız Para kilidi, Can ekleme, Seçili düğümü kazanma, Pist değiştirme/yenileme, Hardcore/Training Wheels, Aşamaya atlama (`1..N`), **`SCENE_PLAYGROUND` Test Alanı** ve tüm sahnelere tek tıkla geçiş.
- **Sistem (`System`)**: **Başarım Koruması** (varsayılan açık), yerleşik Cheats (`PIRGFLAH`), hızlı `DevConsole` komut çalıştırıcısı, kayıt yedekleme ve geri yükleme (`save.json` backup), FPS sayacı, FOV, Pikselleştirme, VSync.

## Kendi Modunu Yazma

```powershell
# Yeni mod projesi oluştur
.\modkit.ps1 init com.ornek.modum -Name "Örnek Mod" -Author "Ahmet"

# Derle ve oyunun Mods klasörüne kur
.\modkit.ps1 deploy .\mods\com.ornek.modum

# Kurulu modları listele
.\modkit.ps1 list
```

> **Not:** Bu kit yalnızca yerel/tek oyunculu **Half Grip Demo** içindir. Çevrimiçi çok oyunculu modlarda hile amaçlı kullanılmamalıdır.
