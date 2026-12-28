# Changelog / Değişiklikler

## 1.1.1 — 2026-12-28

### English

- Redesigned the editor, profile gallery, preview, settings and dialogs in rose and burgundy. Added a night scene alongside the original optical view. Settings now has Appearance, Shortcuts and Sharing tabs.
- Added gradient actions, labeled icons and grouped preview controls. The eye button and its accessible state follow Ctrl+Alt+C.
- Unified drop-downs, editable fields, checkboxes and list selections. Themed arrows and focus outlines follow the active accent.
- Added numeric slider entry, keyboard color selection, accessibility states, component illustrations, and shortcuts for saving, searching and help. Added version information and invisible-design warnings.
- Added 15/30/60 FPS targets for pulse and motion scenes and a reduced-motion option under Display. Existing settings default to 30 FPS.
- Reused a small transparency buffer, limited pulse redraws to the reticle area and removed per-button, tab, navigation and gallery animation timers.
- Shared the profile context menu and released gallery cards when minimized or in the tray. Fitted large reticles above their captions and localized preset search.
- Added pixel comparison, buffer lifetime, tray restore, performance preference and English interface tests. Existing profiles, packs, bindings, shortcuts and share codes remain compatible.

### Türkçe

- Editör, galeri, önizleme, ayarlar ve diyaloglar pembe ve bordo tonlarında yenilendi. Optik vizörün yanına gece sahnesi eklendi. Ayarlar artık Görünüm, Kısayollar ve Paylaşım sekmelerinden oluşuyor.
- Ana düğmelerde renk geçişi, işlem simgeleri ve gruplandırılmış önizleme seçenekleri eklendi. Göz düğmesi ve erişilebilirlik bilgisi Ctrl+Alt+C ile birlikte güncellenir.
- Açılır menüler, metin alanları, onay kutuları ve seçili satırlar aynı koyu temayı kullanıyor. Oklar ve odak çerçeveleri vurgu rengini izliyor.
- Sayısal değer girişi, klavyeyle renk seçimi, erişilebilir durum bilgisi, parça çizimleri, arama, kaydetme ve yardım kısayolları eklendi. Başlıkta sürüm, önizlemede görünmez tasarım uyarısı gösteriliyor.
- Ekran sayfasına 15/30/60 FPS hedefi ve hareket azaltma seçeneği eklendi. Tercihler saklanır. Eski ayarlar 30 FPS ile açılır.
- Yarı saydam çizimler küçük bir tamponu yeniden kullanır. Nabız güncellemeleri nişangâh alanıyla sınırlıdır. Düğme, sekme, gezinti ve profil kartlarındaki ayrı animasyon zamanlayıcıları kaldırıldı.
- Profil kartları ortak bir sağ tık menüsü kullanır ve pencere küçültülünce veya gizlenince serbest bırakılır. Büyük nişangâhların başlıkları kapatması düzeltildi. Hazır profiller seçili dilde aranabilir.
- Piksel eşitliği, tampon ömrü, tepsiden dönüş, performans tercihleri ve İngilizce arayüz testleri eklendi. Mevcut profiller, paketler, oyun bağları, kısayollar ve paylaşım kodları korunur.

## 1.0.0 — 2026-11-24

### English

First versioned Windows portable release; existing editor, profiles, tags, favorites, game bindings and pixel calibration remain available.

- Fixed stale share-code output after importing, resetting or applying a design; covered undo/redo and hidden Settings-page synchronization.
- Fixed the second-instance warning ignoring the saved accent and glass material; it loads the language and theme before opening.
- Added EXE title, product, description and 1.0.0 version metadata.
- Enforced C# 5 and compiler warnings as errors; added an explicit missing-compiler error to the test runner.
- Added native WinForms regressions for both fixes and recursive cleanup limited to the suite's unique temporary folder.
- Added English/Turkish guides, local portable packaging with SHA-256, and Windows build/test/artifact/release automation. Tag and product versions must match; updating release assets preserves an existing description.
- Added an explicitly limited offscreen test mode; the release pipeline runs the full desktop suite.

### Türkçe

İlk sürüm numaralı taşınabilir Windows yayını. Mevcut editör, profiller, etiketler, favoriler, oyun bağları ve piksel kalibrasyonu korunur.

- İçe aktarma, sıfırlama veya tasarım uygulamadan sonra eski kalan paylaşım kodu düzeltildi; geri alma/yineleme ve Ayarlar gizliyken yenileme test edildi.
- İkinci açılış uyarısının kayıtlı vurgu rengini ve cam malzemesini yok sayması düzeltildi; pencere açılmadan dil ve tema yüklenir.
- EXE başlığı, ürün adı, açıklama ve 1.0.0 sürüm bilgileri eklendi.
- C# 5 ve uyarıları hata sayma zorunlu oldu; test betiğine açık derleyici yok hatası eklendi.
- İki düzeltme için gerçek WinForms regresyonları ve yalnız testin benzersiz geçici klasörünü kapsayan temizleme eklendi.
- Türkçe/İngilizce rehberler, SHA-256 ile yerel paketleme ve Windows derleme/test/artifact/release akışı eklendi. Etiket ile ürün sürümü eşleşir; mevcut release açıklaması dosyalar güncellenirken korunur.
- Sınırı açıkça belirtilen ekran dışı test modu eklendi; release hattı tam masaüstü paketini çalıştırır.

### Verification limits / Doğrulama sınırları

Local C# 5 build and both native UI bug regressions passed on Windows. The offscreen suite passed its remaining checks but skipped compositor capture and foreground activation on the non-active desktop. The release pipeline requires the full Windows suite; its logs and `test-screenshots` artifact record the actual run, including any SKIP messages. Physical monitor reconnect, mixed DPI, live games and anti-cheat compatibility are not certified.

Windows'ta yerel C# 5 derlemesi ve iki yerel arayüz hata regresyonu geçti. Ekran dışı paket kalan kontrolleri geçti; etkin olmayan masaüstünde birleştirici yakalama ve ön plan etkinleştirmesi atlandı. Release hattı tam Windows paketini zorunlu tutar; gerçek çalıştırma ve SKIP satırları loglarda, görüntüler `test-screenshots` artifact'inde bulunur. Fiziksel monitör bağlantısı, farklı DPI, canlı oyun ve anti-cheat uyumluluğu onaylanmış değildir.
