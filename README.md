# CRM Project

Welcome to the CRM Project repository.

## Branch History & Chronological Order

This project has evolved through a highly structured sequence of development, testing, and production milestones. Below is the exact chronological order and a detailed technical breakdown of how the branches were created and evolved up to the current `main` branch:

### 🌱 Phase 1: Foundation & Core Mechanics
1. **`dev1`**: 
   - **Odak Noktası:** Projenin ilk temellerinin atıldığı ve temel kurulumların yapıldığı başlangıç dalı.
   - **Detaylar:** ASP.NET Core MVC mimarisinin kurulması, projenin iskeletinin oluşturulması ve ana veritabanı tablolarının (Customer, Termin, Reminder, CustomerNote) Entity Framework Core modelleri olarak kodlanması bu aşamada gerçekleştirildi.

2. **`dev2`**: 
   - **Odak Noktası:** Ana modüllerin, modellerin ve mimarinin büyük ölçüde oturtulduğu dal.
   - **Detaylar:** Veritabanı tabloları arasındaki bire-çok (One-to-Many) ilişkilerin kurulması, Controller'ların (CRUD işlemleri) kodlanması ve verilerin arayüze aktarılması sağlandı. Uygulamanın temel iş mantığı burada vücut buldu.

3. **`dev3`**: 
   - **Odak Noktası:** Arayüz geliştirmelerinin ve bazı deneysel özelliklerin test edildiği aşama.
   - **Detaylar:** Standart görünümlerden çıkıp modern, koyu temalı (Dark Mode) premium bir UI (Kullanıcı Arayüzü) tasarımına geçiş yapıldı. Bootstrap 5 entegrasyonları ve görsel hiyerarşi iyileştirmeleri test edildi.

4. **`dev4`**: 
   - **Odak Noktası:** Kod iyileştirmelerinin ve ek modüllerin dahil edildiği ilerleme dalı.
   - **Detaylar:** Kullanıcı deneyimini (UX) artırmak adına TomSelect (gelişmiş çoklu seçim dropdown'ları) ve IMask (otomatik telefon numarası formatlama) gibi istemci tarafı (client-side) JavaScript kütüphaneleri projeye entegre edildi.

### 🗄️ Phase 2: Database Architecture & First Launch
5. **`finish-sqlite`**: 
   - **Odak Noktası:** Geliştirmelerin SQLite veritabanı altyapısıyla çalışır ve sorunsuz (stabil) hale getirildiği kilometre taşı.
   - **Detaylar:** Hızlı yerel geliştirme (local development) için SQLite veritabanı yapılandırmaları tamamlandı. İlk göç (migration) işlemleri ve veritabanı şema testleri başarıyla sonuçlandırıldı.

6. **`finish-mysql`**: 
   - **Odak Noktası:** Sistemin canlı ortam (sunucu) veritabanı olan MySQL mimarisine tam entegre edilip test edildiği sürüm.
   - **Detaylar:** Projenin `Pomelo.EntityFrameworkCore.MySql` kütüphanesi ile tamamen MySQL uyumlu hale getirilmesi sağlandı. Karakter setleri (collation) ve canlı ortam bağlantı dizesi (connection string) yapılandırmaları kusursuzlaştırıldı.

7. **`production-1.1`**: 
   - **Odak Noktası:** Tüm bu testlerden geçen kodların canlı sunucuya aktarıldığı **ilk kararlı (stable) üretim sürümü**.
   - **Detaylar:** Sistem ilk kez gerçek verilerle (production environment) buluştu. İlk kullanıcı girişleri ve temel CRM işleyişi canlıya alındı.

### ⚡ Phase 3: Scaling, Optimization & Performance
8. **`dev2.1` - `dev2.9`**: 
   - **Odak Noktası:** İlk canlı yayın sonrası ortaya çıkan devasa ihtiyaçlara (özellikle +130.000 kayıtlık verilere) göre tasarlanan performans ve iyileştirme zinciri.
   - **Detaylar:** 
     - **Gelişmiş Filtreleme:** Müşteri listesinde 10'dan fazla kritere (State, Level, Passed By, Date vb.) göre eşzamanlı kompleks filtreleme mantığı (`IQueryable`) kuruldu.
     - **Arayüz (UI) Bug Çözümleri:** Sayfalama (pagination) geçişlerinde ve Edit (Düzenle) sayfalarından geri dönüşlerde filtrelerin kaybolması sorunu `returnUrl` ve URL state koruma mimarisiyle tamamen çözüldü.
     - **Hız ve Optimizasyon:** Entity Framework'ün `ChangeTracker` yükünü hafifletmek için Listeleme ve Excel çıktısı işlemlerinde `.AsNoTracking()` kullanıldı. Ayrıca basit güncellemeler (örneğin son görülme tarihi) için `ExecuteUpdateAsync()` ile doğrudan veritabanı bazlı atomik güncellemeler yapıldı.
     - **Önbellekleme (Caching):** Sonraki/Önceki müşteri ID'lerini bulmak gibi maliyetli işlemler `IMemoryCache` kullanılarak ram üzerinde önbelleğe alındı ve veritabanı yorgunluğu minimize edildi.
     - **Veritabanı İndeksleri:** Sık aranan sütunlara ve Yabancı Anahtarlara (Foreign Keys) `[Index]` özellikleri eklenerek MySQL tablo tarama (Table Scan) hızları muazzam ölçüde artırıldı.
     - **AJAX Entegrasyonu:** Snooze (uyutma) butonları gibi işlemler sayfa yenilenmeden asenkron hale getirildi.

### 🏆 Phase 4: Finalization
9. **`production-2`**: 
   - **Odak Noktası:** `dev2.9`'a kadar yapılan tüm iyileştirmeleri ve muazzam hız optimizasyonlarını içeren **ikinci büyük canlı yayın sürümü**.
   - **Detaylar:** 130k+ kayıtla bile kasmadan çalışan, RAM tüketimi minimize edilmiş, tam stabilize edilmiş son canlı paket.

10. **`main`**: 
   - **Odak Noktası:** Güncel `production-2` kodlarını baz alan, projenin kalıcı ana merkez (Default) dalı.
   - **Detaylar:** Projenin nihai birleştirme (merge) noktasıdır. Bundan sonraki tüm büyük geliştirmeler `main` baz alınarak başlatılacaktır.
