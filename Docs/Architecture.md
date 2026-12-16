# Arxitektura

```mermaid
flowchart TD
    UI["EduManager.UI · Windows Forms"] --> Business["EduManager.Business · xidmətlər və qaydalar"]
    Business --> Data["EduManager.DataAccess · repozitoriyalar və EF Core"]
    Data --> Entities["EduManager.Entities · verilənlər modeli"]
    Data --> SQL[("SQL Server · SchoolDB")]
    Tests["EduManager.Tests · xUnit"] --> Business
    Tests --> Data
```

## Qatların işi

- **Entities** domen obyektlərini və enumerasiyaları saxlayır. `Record` verilənlər bazası açarını, `Person` şagird və müəllimə aid ortaq sahələri müəyyən edir.
- **DataAccess** Fluent API, qısaömürlü `SchoolDbContext`, asinxron repozitoriya və iş vahidi təqdim edir. `EfSchoolStore` əməliyyat üçün kontekst yaradır. `SqlSchool` instansiya seçimi, miqrasiya, ehtiyat nüsxə və yeni bazaya bərpanı idarə edir.
- **Business** sessiya, icazə, doğrulama, atomik əməliyyat və hesabat sərhədidir. `SchoolService` hər sorğuda hesabın aktivliyini və sessiya versiyasını verilənlər bazasından yoxlayır. Müəllim və şagird sorğuları LINQ predikatları ilə məhdudlaşdırılır.
- **UI** forma və düymələri idarə edir, göstərmə modellərini `DataGridView`-a doldurur, lokalizasiyanı və tema rənglərini tətbiq edir. `DesktopHost` Microsoft DI vasitəsilə sessiyanı, repozitoriya fabrikini və xidmətləri yaradır.
- **Tests** SQLite yaddaş bazası ilə münasibətlər və biznes qaydalarını, ayrıca SQL Server bazaları ilə miqrasiya, skript, provayder sorğuları və ehtiyat nüsxəsini yoxlayır.

## Yazma axını

```mermaid
sequenceDiagram
    participant F as WinForms
    participant S as SchoolService
    participant R as ISchoolWork
    participant D as SQL Server
    F->>S: Kitab ver (kitab, şagird, tarix)
    S->>R: Serializable tranzaksiya
    R->>D: Tətbiq yazma kilidi
    S->>D: Hesabı və nüsxə sayını yoxla
    S->>R: Verilişi əlavə et, boş nüsxəni azalt
    S->>R: Fəaliyyət qeydini əlavə et
    R->>D: Commit
    S-->>F: Uğur və yenilənmiş siyahı
```

`Read()` izlənməyən sorğular, `Query()` izlənən redaktə sorğuları üçündür. Yazan əməliyyatın doğrulaması və fəaliyyəti eyni tranzaksiyaya daxildir. Biznes qaydası və ya SQL məhdudiyyəti pozulduqda tranzaksiya geri alınır. Yazma kilidi ayrı tətbiq instansiyaları arasında da işləyir.

## Təhlükəsizlik sərhədi

Şifrələr PBKDF2-HMAC-SHA256, 600 000 iterasiya və şifrəyə məxsus duzla saxlanır. Giriş cəhdi keşdə qısa müddət məhdudlaşdırılır. Şifrə və rol dəyişdikdə köhnə sessiyalar növbəti əməliyyatda bağlanır. Audit qeydinə hadisə, hesabın identifikatoru, obyekt növü, qeyd nömrəsi və UTC vaxtı yazılır. Şagird adı, telefon, ünvan və şifrə audit mətninə əlavə edilmir.

Windows SQL səlahiyyətləri tətbiqin rollarından müstəqildir. Bir neçə kompüterdə yerləşdirərkən SQL icazələri və ehtiyat nüsxəsinə giriş ayrıca idarə edilməlidir. Tətbiqdə saxlanan seçimlər SQL şifrəsi daşımır.

## 2.0 əlavələri

`PlanningService` və `PlanningQueries` eyni `SchoolService` sinfinin hissələridir. Təqvim, xəbərdarlıqlar və axtarış eyni icazə filtrlərindən istifadə edir. İmtahanın və ya ev tapşırığının xam balı `Grades.RawScore` sahəsində qalır. 100 ballıq nəticə həmin sətirdə saxlanır. Ev tapşırığının qiymətsiz tamamlanması ayrıca `Completions` cədvəlindədir.

Məktəb üzrə il, yarımil, logo, mövzu, dil və qiymət hədləri `SchoolProfiles` cədvəlindədir. Məktəb adı əvvəlki `ApplicationSettings` açarında saxlanır. Fərdi dil və mövzu seçimi standart məktəb seçimlərindən üstündür.

Masaüstü qatında `Design`, `Ui`, `TablePage` və `EditDialog` ortaq üslubu, filtrləri və dialoqları təmin edir. Qrafiklər GDI+ ilə çəkilir. Hesabatlar eyni sorğunu təkrar icra edir, ClosedXML ilə XLSX, UTF-8 ilə CSV, Windows çap sistemi ilə PDF yaradır. Proqram server və brauzer xidməti başlatmır.
