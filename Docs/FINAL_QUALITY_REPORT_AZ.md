# EduManager 2.0 · yekun keyfiyyət hesabatı

14 dekabr 2026 · Windows x64 · C# 12 · .NET 8 Windows Forms · EF Core 8.0.34 · SQL Server

## Buraxılışın nəticəsi

**30 avtomatlaşdırılmış sınaqdan 30-u keçib.** Buraxılmış və uğursuz sınaqların sayı sıfırdır. Beş layihənin təmiz Release yığımında 0 xəta və 0 kompilyator xəbərdarlığı qeydə alınıb. Paketlər bərpa edilib. EF Core modelində son miqrasiyadan sonra gözləyən dəyişiklik aşkarlanmayıb. Öz .NET mühitini daşıyan Windows x64 paketi hazırlanıb. SQL Server ayrıca tələb olunur.

Təqdimat üçün əsas iş axınları hazırdır. Qiymətləndirmə aşağıdakı 31 mərhələ üzrə sübuta əsaslanır. İcra edilmiş servislə bütün düymələrin ayrıca əl ilə sınağı fərqli yoxlamalardır. Yekun hazırlığı yüksək qiymətləndirirəm. 150% miqyas və ikinci fiziki kompüterdə quraşdırma hələ açıqdır.

## Haradan başlamaq olar

| Fayl | Təyinat |
| --- | --- |
| `artifacts/EduManager-Windows-x64.zip` | Bütün faylları bir qovluğa çıxarmaq üçün hazır proqram |
| `artifacts/EduManager-Source.zip` | Visual Studio həlli, bütün mənbələr, miqrasiyalar, SQL, testlər, sənədlər, resurslar və skriptlər |
| `artifacts/EduManager-2.0-win-x64/EduManager.UI.exe` | Layihə qovluğundakı birbaşa icra faylı |
| `Demo.cmd` | Ayrı nümayiş profili |
| `Start-EduManager.cmd` | Adi istifadə profili |
| [Təqdimat təlimatı](DEMO_GUIDE_AZ.md) | Auditoriya üçün 18 addım |
| [Ekran görüntüləri](Screenshots/) | WinForms pəncərələrindən seçilmiş nümunələr |
| [Test hesabatı](TEST_REPORT.md) | İcra qaydası, sınaqların siyahısı və nəticələr |

1. Windows 10/11 x64 kompüterində SQL Server Express LocalDB olmalıdır. PDF üçün Microsoft Print to PDF və çap xidməti lazımdır.
2. Hazır ZIP arxivini tam çıxarın. **Demo.cmd** açın. İlk dəfə **Nümayiş bazasını aç → Bəli** seçin. `(localdb)\MSSQLLocalDB` üzərində ayrıca `SchoolDB_Demo2` bazası yaradılır və ya həmin bazaya yenidən qoşulur.
3. Yaşıl bağlantı sətrini yoxlayın. Aşağıdakı hesablardan birinə daxil olun. Təqdimat üçün internet tələb olunmur.
4. Adi məktəb üçün **Start-EduManager.cmd → Verilənlər bazası** ilə serveri və `SchoolDB` adını seçin. Yeni bazada şəxsi administrator şifrəsi təyin edin. SQL Server 2019 və ya daha yeni Express instansiyası da işlədilə bilər. Ətraflı addımlar [quraşdırma sənədindədir](../INSTALLATION.md).

| Rol | İstifadəçi adı | Yalnız nümayiş şifrəsi |
| --- | --- | --- |
| Administrator | `admin` | `EduAdmin!2026` |
| Müəllim | `muellim` | `EduTeacher!2026` |
| Şagird | `sagird` | `EduStudent!2026` |

## Arxitektura və məlumatın qorunması

Mövcud həllin beş layihəsi saxlanılıb. `Entities` obyektləri, `DataAccess` EF Core modelini, repozitoriyaları və SQL Server əlaqəsini, `Business` qaydaları və hesabatları, `UI` WinForms pəncərələrini, `Tests` xUnit sınaqlarını ehtiva edir. Girişdə PBKDF2-HMAC-SHA256 istifadə olunur. Xidmət hər sorğuda istifadəçinin aktivliyini, rolunu və sessiya versiyasını yoxlayır. Yazma əməliyyatları auditlə birlikdə tranzaksiya daxilində aparılır.

1.0 arxivləri dəyişiklikdən əvvəl ayrıca bərpa nöqtəsində saxlanılıb. `20261213181416_SchoolPlanning` miqrasiyası `Coursework`, `Completions`, `SchoolEvents`, `ReadReceipts` və `SchoolProfiles` cədvəllərini yaradır. Şagird, müəllim, qiymət, davamiyyət, kitab və elana əlavə sahələr daxil edilib. 1.0 şagirdlərinə `V1-` prefiksli unikal qeydiyyat nömrəsi verilir. Adi və tədris işinə bağlı qiymətlər ayrıca unikal indekslərlə qorunur. Bağlı qiymətin xam və çevrilmiş balı bir sətirdə saxlanılır.

İnteqrasiya sınaqları təsadüfi adlarla ayrıca bazalar yaradıb. Sınaqda köhnə sxemə şagird və sinif yazılıb, yenilənmiş sxemdə hər iki qeyd təkrar oxunub. Həmin dolu bazaya demo məlumatı əlavə etmək rədd edilib. SQL skripti ayrıca bazada iki dəfə icra olunub. Ehtiyat nüsxə başqa ada bərpa edilib. Əsas istifadəçi bazasında dağıdıcı sınaq aparılmayıb.

İlkin demo 120 şagird, 16 müəllim, 10 sinif, 12 fənn, 120 təyinat, 250 həftəlik dərs, 1 080 qiymət, 60 günlük dövr üzrə davamiyyət, 60 kitab, 26 veriliş, 10 imtahan, 20 ev tapşırığı, 4 tədbir və 4 elandan ibarətdir. Təkrar açılış mövcud nümunələri çoxaltmır. Təqvim tarixləri ilk yaradılma gününə əsaslanır.

## Funksiyalar üzrə yoxlama matrisi

**Yoxlanıb** statusu sətirdə göstərilən konkret nəticəni təsdiqləyir. **Yazılıb, yoxlanmayıb** statusu ayrıca icra edilməmiş ssenarini göstərir. **Qismən** statusunda yoxlanmış və açıq qalan tərəflər birlikdə göstərilir. **Hazırlanmayıb** statusu buraxılışa daxil edilməyən seçimlərə aiddir.

| Mərhələ | Vəziyyət | Nəticə və yoxlama sərhədi |
| --- | --- | --- |
| 01. Audit | Yoxlanıb | 59 ilkin fayl əvvəlki arxivlə tutuşdurulub, bərpa nüsxələri saxlanıb. |
| 02. Dizayn | Yoxlanıb | Yeni ikon, Segoe UI, rəng palitrası, düymələr, naviqasiya, avatarlar, kartlar və cədvəllər real pəncərələrdə göstərilib. |
| 03. Mövzular | Qismən | İşıqlı və qaranlıq görünüş, keçid və fərdi seçimin yadda qalması yoxlanıb. Windows-un bəzi sürüşdürmə zolaqları və yerli dialoqları sistem rəngində qalır. |
| 04. Giriş | Yoxlanıb | Gizli şifrə, göstərmə, yanlış giriş, düzgün giriş, adı yadda saxlama, sessiyadan çıxış və təkrar açılış sınaqdan keçib. |
| 04. İkinci nüsxə | Yoxlanıb | Eyni boş profillə yayımlanmış EXE iki dəfə açılıb. İlk prosesdə giriş forması, ikinci prosesdə xəbərdarlıq göstərilib. Hər ikisi 0 kodu ilə bağlanıb. |
| 05. Əsas pəncərə | Yoxlanıb | Rol menyuları, cari səhifə, dil, mövzu, axtarış, bildiriş sayı və parametrlər yoxlanıb. |
| 06. İcmal | Yoxlanıb | Administratorun 9 göstəricisi, həftəlik və aylıq iştirak, bal bölgüsü, sinif və fənn üzrə orta, qəbul dinamikası verilənlərdən hesablanır. Reytinq, 85%-dən aşağı iştirak, dərslər, elanlar və yaxın işlər üçün siyahılar var. |
| 07. Şagirdlər | Yoxlanıb | Yaratma, sinfi dəyişmə, unikal nömrə, tutum, tarixçə, axtarış, boş siyahı, profil və səhv şəkil yoxlanıb. |
| 07. Foto | Yoxlanıb | Düzgün PNG şəkli tətbiqin şəkil oxuyucusunda açılıb. Foto SQL Server-ə yazılıb, yeni prosesdə yenidən oxunub. |
| 08. Müəllimlər | Yoxlanıb | Əlavə etmə, ixtisas, iş tarixi, təyinat, profil, həftəlik yük, hesabın aktivliyi və rol məhdudiyyəti yoxlanıb. |
| 09. Sinif və fənn | Yoxlanıb | Cədvəl və sinif profili, müəllim və fənn əlaqəsi, tutum, orta bal, davamiyyət, eyni ad və təkrar təyinat yoxlanıb. |
| 10. Jurnal | Yoxlanıb | Fərdi və toplu yazma, redaktə, silmə qaydaları, tarix, başlıq, qeydlər, 0 və boş qiymət fərqi, hədlər və hesabat qrafiki yoxlanıb. |
| 11. Davamiyyət | Yoxlanıb | Dörd status, şagird qeydi, toplu tranzaksiya, eyni sessiyanın yenilənməsi və gələcək tarix qadağası yoxlanıb. |
| 12. Cədvəl | Yoxlanıb | Siyahı, beşgünlük görünüş, sinif filtri, vaxt toqquşmaları və ardıcıl dərslər yoxlanıb. Vaxt dialoqdan dəyişdirilir. |
| 13. İmtahanlar | Yoxlanıb | Yaratma, vaxt toqquşması, 40 baldan 37 nəticəsinin jurnalda 93 olması, təkrar yazmada eyni sətrin qalması və tarixçəli işin ləğvinin bloklanması yoxlanıb. |
| 14. Tapşırıqlar | Yoxlanıb | İcazəli müəllimin yaratması, başqa təyinatın rəddi, TXT əlavəsi, qadağan olunmuş uzantı, qiymətsiz tamamlanma və şəxsi nəticə yoxlanıb. |
| 15. Kitabxana | Yoxlanıb | Kataloq göstəriciləri, borc, qaytarma, son tarixi uzatma, son nüsxəyə iki paralel cəhd və təkrar qaytarmanın rəddi sınaqdan keçib. |
| 16. Təqvim | Yoxlanıb | Aylıq görünüş və rol filtri, tədbirin yaradılması, silinməsi, bir neçə günə yayılan tədbirin tapılması və təkrar açılış yoxlanıb. |
| 17. Elanlar və bildirişlər | Yoxlanıb | Lent, auditoriya, vaxtı bitmiş elanın gizlənməsi, oxuma, hamısını oxuma və yeni sessiyada statusun saxlanması yoxlanıb. |
| 18. Axtarış | Yoxlanıb | Xidmət üzrə icazələr və kataloq süzgəci yoxlanıb. Administrator girişində Ctrl+K və Enter ilə şagird, müəllim, sinif, fənn, kitab, tədbir, elan, imtahan və tapşırıq üzrə doğru sətir və ya mətn açılıb. |
| 19. Hesabatlar | Yoxlanıb | Hesabat səhifəsi, diaqram, üç ixrac formatı, Azərbaycan hərfləri, 108 sətrin müqayisəsi və yazıla bilməyən çıxış axını yoxlanıb. |
| 20. Rollar | Yoxlanıb | Üç giriş, müəllim və şagird panelləri, müstəqil xidmət çağırışlarında icazəsiz yazma və başqasının məlumatına çıxışın rəddi yoxlanıb. |
| 21. Məktəb profili | Yoxlanıb | Ad, dil, mövzu, yarımil və bal hədləri bazadan təkrar oxunub. PNG loqo saxlanıb, baytları müqayisə edilib və yenidən açılışda yoxlanıb. |
| 07 və 21. Fayl seçimi | Yazılıb, yoxlanmayıb | Foto və loqonun Windows fayl seçimi dialoqundan əl ilə seçilməsi ayrıca sınanmayıb. |
| 22. Formalar | Yoxlanıb | Redaktorlar açılıb, təsdiq pəncərəsi və eyni saxlama əmrinə iki cəhddə tək tədbir yazılması yoxlanıb. |
| 23. AZ və EN | Qismən | 393 resurs açarı, iki dildə əsas modullar və formatlar yoxlanıb. Bütün mümkün xəta mətnləri və sistem dialoqları ayrıca yoxlanmayıb. |
| 24. Sabitlik | Qismən | Ardıcıl keçidlər, serverin əlçatmazlığı, boş baza, təkrar əmrlər və sessiya dəyişməsi yoxlanıb. Böyük məktəbdə yük və uzunmüddətli yaddaş sınağı aparılmayıb. |
| 25. Demo | Yoxlanıb | Təkrar ilkin quruluş, real hesablamalar və dolu bazanın qorunması təsdiqlənib. |
| 26. Məlumat bütövlüyü | Yoxlanıb | Heş, aktivlik, sessiya versiyası, xarici açarlar, tranzaksiya, audit, nüsxələmə və başqa bazaya bərpa sınaqları keçib. |
| 27. Funksional yoxlama | Qismən | 30 avtomatlaşdırılmış sınaq və WinForms üzərindən əlavə əməliyyatlar icra edilib. Hər bir redaktorun hər sahəsi əl ilə təkrar doldurulmayıb. |
| 28. Vizual yoxlama | Qismən | 1366×768 və 1920×1080 pəncərə ölçüləri, 125% miqyas və əlavə 96 DPI sınağı. 150% sistem miqyası yoxlanmayıb. |
| 29. Təqdimat | Yoxlanıb | 18 addım və üç hesab sənədləşdirilib. Hesablar, ilkin sinif və fənn demo məlumatına uyğunlaşdırılıb. |
| 30. Nəşr | Yoxlanıb | Release, win-x64, giriş pəncərəsinin açılması və normal çıxış, başlatma faylları və iki ZIP. |
| 31. Hesabat | Yoxlanıb | Matris, sübut, quraşdırma, məhdudiyyətlər və sınaq siyahısı sənədləşdirilib. |
| İxtiyari imkanlar | Hazırlanmayıb | Sürükləyib dərs vaxtını dəyişmə, demo bazasını sıfırlama və ayrıca MSI/EXE quraşdırıcısı yoxdur. |

## Vizual və interaktiv sınaqlar

WinForms formaları ayrıca LocalDB profilində işə salınıb. Pəncərələrdən `DrawToBitmap` ilə görüntülər alınıb. Azərbaycan və ingilis dillərində işıqlı və qaranlıq görünüşlər üzrə ümumi şəkillər və ayrıca seçilmiş pəncərələr nəzərdən keçirilib. Giriş, panel, elanlar, təqvim, şagird, müəllim, sinif, fənn, dərs bölgüsü, jurnal, davamiyyət, cədvəl, imtahan, tapşırıq, tədbir, kitab, veriliş, hesabat, hesab, fəaliyyət jurnalı, tənzimləmə və bildiriş səhifələri açılıb.

125% miqyasda tarix sətri və menyunun yığılma düyməsi, 96 DPI rejimində səhifənin başlığı, qiymətləndirmə sütunu, qrafik etiketləri, profil keçidləri və tünd mövzudakı tarix sahələri düzəldilib. Əlavə 96 DPI yoxlaması proses səviyyəsində aparılıb. Windows-un ümumi miqyası dəyişdirilməyib.

İlk buraxılışın görüntüləri yenilənib. [Son vizual audit](VISUAL_AUDIT_AZ.md) səhifələr üzrə balları, yeni görünüşləri, ölçüləri və yoxlanmamış halları göstərir. [Seçilmiş ekran görüntüləri](Screenshots/) buraxılışa daxildir.

Əllə aparılan hissə alınan görüntülərin və ixrac səhifələrinin vizual baxışıdır. Düymə və giriş sınaqları ayrıca WinForms yoxlama proqramından icra edilib. Yanlış parol, düzgün giriş, şifrə görünüşü, adın saxlanması, mövzu və dil, tədbir yaratma, iki ardıcıl saxlama cəhdi, boş nəticə, səhv şəkil və çıxış sınaqdan keçib. Bir yoxlama dövrü 120 saniyəlik sınaq həddinə çatıb. Təkrar icrada vaxt həddi genişləndirilib və bütün görünüşlər tamamlanıb.

Ayrıca WinForms sınağında 9B üzrə 12 şagirdlik siyahı açılıb. Jurnalda bir şagirdə 89 bal və “Təqdimat” qeydi yazılıb. Davamiyyətdə bütün sinif iştirak etmiş kimi işarələnib, bir şagirdin statusu “Gecikib” olaraq dəyişdirilib. Məlumatlar hər iki formanın saxlama düyməsi ilə bazaya yazılıb. Proses bağlanıb yenidən açıldıqda bal, qeyd, gecikmə, foto və məktəb loqosu yenidən oxunub.

## Faylların yoxlanması və sərhədlər

5A üzrə 108 qiymət sətrindən real XLSX, UTF-8 CSV və altı səhifəli PDF yaradılıb. Excel və CSV yenidən açılıb, şagird adları və ballar eyni ardıcıllıqla müqayisə edilib. PDF-dən mətn çıxarılıb, ilk və son səhifələr şəkil kimi oxunub. Məktəb adı, Azərbaycan hərfləri, filtr, başlıqlar və səhifə nömrələri görünüb. CSV cədvəl mübadiləsi üçün yalnız sütunları və məlumatı saxlayır. İxrac nümunələri və sınaq profilləri buraxılış arxivlərinə salınmayıb.

İlkin 2.0 yoxlamasında hər iki arxiv ayrıca qovluğa çıxarılıb. Windows paketində hər iki başlatma faylı giriş pəncərəsini açıb. Mənbənin ilk bərpa cəhdi uğursuz bitib. Lokal NuGet keşi ilə bir MSBuild prosesində bərpa uğurlu olub. Yığım və sınaq skriptləri bu qaydada yenilənib. Çıxarılmış mənbə ilə təkrar yığımda səhv və xəbərdarlıq olmayıb. Bütün 30 test 25 saniyəlik icrada keçib. Vizual yenilənmədən sonrakı yoxlamalar [ayrıca hesabatda](VISUAL_AUDIT_AZ.md) göstərilib. Arxivlərin CRC dəyərləri və məzmunu yoxlanıb. SHA-256 nəticələri layihədə `artifacts/SHA256SUMS.txt` faylındadır.

Paralel LocalDB sınaqları zamanı ilkin əlaqə və rol keçidində gecikmə müşahidə edilib. Tam test icrası vizual yoxlama ilə eyni vaxtda 2 dəqiqə 7 saniyə, əvvəlki ayrıca icrada 27 saniyə çəkib. Böyük şəbəkədə işləmə sürəti ayrıca ölçülməyib.

Ev tapşırığı üçün müəllim yerli təhvili təsdiq edir. Qoşmalar avtomatik işə salınmır. Sistem ayrıca antivirus yoxlaması aparmır. Windows və SQL Server icazələri ayrıca idarə olunmalıdır. Xüsusən birbaşa SQL girişinə malik istifadəçilər üçün tətbiqdaxili rol yoxlaması kifayət etməz. Nümayiş parollarını real məktəb məlumatları ilə istifadə etməyin.
