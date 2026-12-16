# Layihənin izahı

## Layihənin məqsədi və texnologiyalar

EduManager məktəbdə gündəlik məlumat axınını bir SQL Server bazasında birləşdirir. Administrator kataloqları idarə edir, müəllim öz təyinatında jurnal aparır, şagird şəxsi nəticələrini görür. Layihə C# 12, .NET 8, WinForms, EF Core 8, LINQ, Microsoft DI, ClosedXML və xUnit istifadə edir.

## OOP və DLL

`Student` və `Teacher` obyektləri `Person` sinfindən törəyir. `Person` ad, soyad, telefon və aktivlik sahələrini bir yerdə saxlayır. `SchoolSession` cari hesabı kapsullaşdırır, UI onu birbaşa dəyişə bilmir. `ISchoolStore` və `IRepository<T>` implementasiya təfərrüatlarını interfeysin arxasında saxlayır. Business qatı SQL Server və SQLite test provayderləri ilə eyni kontraktdan istifadə edir. Hər sinif kitabxanası ayrıca DLL-ə yığılır və layihə istinadları vasitəsilə qoşulur.

## Repository Pattern, CRUD və Entity Framework

`SchoolDbContext` Fluent API ilə xarici açarları və indeksləri təyin edir. Repozitoriya `DbSet<T>`-ni əhatə edir və servisə sorğu, tapma, əlavə və silmə əməliyyatlarını təqdim edir. CRUD-un yaratma mərhələsində obyekt izləməyə əlavə edilir, oxuma üçün `AsNoTracking()` işlədilir, redaktədə mövcud obyekt tapılıb sahələr dəyişdirilir və silmədə asılılıqlar yoxlanılır.

```csharp
grades.HasIndex(x => new { x.StudentId, x.AssignmentId, x.Date, x.Type })
    .IsUnique().HasFilter("[CourseworkId] IS NULL");
```

Bu indeks eyni qiymətləndirmənin iki dəfə yazılmasının qarşısını verilənlər bazası səviyyəsində alır. Servis daha aydın xəta mesajı üçün yazmadan əvvəl həmin kombinasiyanı LINQ ilə yoxlayır.

## LINQ və SQL münasibətləri

```csharp
var result = await query.GroupBy(_ => 1).Select(g =>
    new GradeSummary(g.Count(), g.Average(x => (double)x.Score),
        g.Min(x => x.Score), g.Max(x => x.Score)))
    .SingleOrDefaultAsync();
```

EF Core sorğunu SQL aqreqatlarına çevirir. Boş nəticədə orta, minimum və maksimum `null` saxlanılır. `TeachingAssignments` müəllim, sinif və fənn arasındakı əlaqəni modelləşdirir. Qiymət və davamiyyət bu təyinata bağlı olduğundan şagirdin cari sinfi dəyişəndə köhnə tədris qeydi öz sinfini saxlayır.

## Autentifikasiya və doğrulama

Girişdə istifadəçi adı standartlaşdırılır, PBKDF2 heşi duz və iterasiya parametri ilə təkrar hesablanır və sabit vaxtda müqayisə edilir. Sessiyada şifrə yoxdur. Xidmət hər əməliyyatda hesabın aktivliyini və versiyasını təsdiqləyir. Formada düzgün formatı seçmək rahatlığı, Business qatındakı qaydalar və SQL məhdudiyyətləri eyni əməliyyatda bir-birini tamamlayır.

## Tranzaksiya nümunəsi

Kitab verərkən servis şagirdin aktivliyini, mövcud nüsxəni və qaytarma tarixini yoxlayır, verilişi əlavə edir, boş nüsxə sayını azaldır və audit hadisəsini yazır. Hamısı bir tranzaksiyada tamamlanır. Davamiyyət sessiyasının bir sətri səhvdirsə, qalan sətirlər də həmin yazmada saxlanılmır.

## 2.0-da nəticələrin əlaqəsi

Əl ilə yazılan qiymət üçün yuxarıdakı indeks qüvvədədir. İmtahan və ev tapşırığının nəticəsində ayrıca unikal `StudentId + CourseworkId` açarı işləyir. Məsələn, maksimumu 50 olan imtahanda 45 bal jurnalda 90 kimi görünür. Təkrar saxlama həmin sətri yeniləyir. Boş bal orta hesablamaya daxil edilmir.

`InsightsAsync` görünən dərsləri, davamiyyəti, yaxın imtahanları, borcları və nəticələri istifadəçinin roluna uyğun hesablayır. Bildirişlərin oxunması ayrıca istifadəçi üçün yadda qalır. Tətbiq faylları özü icra etmir. Ev tapşırığı sənədini istifadəçi seçdiyi yerə saxlayır.
