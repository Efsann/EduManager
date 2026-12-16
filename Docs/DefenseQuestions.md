# Müdafiə üçün suallar və cavablar

1. **Layihənin əsas məqsədi nədir?**  
   Məktəbin tədris, davamiyyət və kitabxana məlumatlarını bir verilənlər bazasında idarə etmək.

2. **Niyə C# və .NET 8 seçilib?**  
   C# statik tiplər, OOP və asinxron əməliyyatlar verir. .NET 8 hədəfi quraşdırılmış Visual Studio 2022 ilə işləyir.

3. **WinForms bu layihədə nə edir?**  
   Formaları, modal dialoqları, DataGridView cədvəllərini, çapı və naviqasiyanı təqdim edir.

4. **Çoxqatlı arxitektura nə verir?**  
   Göstərmə, biznes qaydaları və saxlama kodunu ayrı saxlayır. Məsələn, forma dəyişəndə SQL sorğusunu yenidən yazmaq lazım gəlmir.

5. **Entities qatı nələri saxlayır?**  
   Varlıqları, ortaq baza siniflərini və status enumerasiyalarını.

6. **DataAccess qatında nə var?**  
   SchoolDbContext, Fluent API, repozitoriya, iş vahidi, miqrasiyalar və SQL ehtiyat nüsxə əməliyyatları.

7. **Business qatı niyə vacibdir?**  
   Rol icazələri, tarixçə, qiymət, davamiyyət, dərs cədvəli və inventar qaydaları orada icra olunur.

8. **DLL nədir?**  
   İcra edilə bilən proqramın istinad etdiyi kompilyasiya olunmuş kitabxanadır. Entities, DataAccess və Business ayrıca DLL-lərdir.

9. **İrsiyyət harada istifadə olunur?**  
   Student və Teacher Person-dan, Person isə Id sahəsi olan Record-dan törəyir.

10. **Kapsullaşdırmaya nümunə göstərin.**  
   SchoolSession cari hesabı oxumağa icazə verir, hesabı aktivləşdirən metod isə Business qatı daxilində qalır.

11. **Polimorfizm harada görünür?**  
   Person qəbul edən metod Student və Teacher obyektlərinə ortaq ad, soyad və telefon qaydalarını tətbiq edir.

12. **Repository Pattern-in faydası nədir?**  
   Varlıq sorğusu və CRUD əməliyyatları vahid kontrakt alır. EF infrastrukturu istifadəçi formalarına ötürülmür.

13. **Unit of Work nə edir?**  
   Bir dəyişiklikdə istifadə olunan repozitoriyaları eyni kontekst və tranzaksiyada birləşdirir.

14. **Dependency Injection harada qurulub?**  
   DesktopHost Microsoft DI konteynerində ISchoolStore, SchoolSession, SchoolService və SchoolSetup qeydiyyatı aparır.

15. **CRUD nə deməkdir?**  
   Create, Read, Update və Delete. Məsələn, fənni yaratmaq, siyahıya baxmaq, redaktə etmək və silmək.

16. **DbContext-in ömrü necə idarə olunur?**  
   Servis əməliyyatı üçün kontekst yaranır və await using ilə işi bitəndə sərbəst buraxılır.

17. **LINQ sorğusu nə vaxt icra olunur?**  
   IQueryable filtrləri qurulur, ToListAsync, CountAsync və ya SingleOrDefaultAsync çağırışında SQL icra olunur.

18. **Select niyə istifadə olunur?**  
   Sorğu yalnız ekrana və ya hesabat hesablama modelinə lazım olan sahələri gətirə bilir.

19. **AsNoTracking nə vaxt faydalıdır?**  
   Oxuma əməliyyatlarında EF dəyişiklik izləməsini saxlamır. Redaktə edilən varlıq izlənən sorğu ilə alınır.

20. **EF miqrasiyası nədir?**  
   Sxem dəyişikliklərinin versiyalanmış təsviridir. Tətbiq miqrasiya jurnalından hansı dəyişikliklərin tətbiq edildiyini öyrənir.

21. **PK və FK arasında fərq nədir?**  
   PK cədvəldə sətri təyin edir. FK başqa cədvəldə mövcud sətrə istinad edir.

22. **TeachingAssignments nə üçün ayrıca cədvəldir?**  
   Hər tədris təyinatı müəllimi, sinfi və fənni birləşdirir. Qiymət, davamiyyət və cədvəl eyni təyinata istinad edir.

23. **Məlumatın təkrarı necə əngəllənir?**  
   Business əvvəlcədən yoxlama aparır, SQL unikal indeksləri yarış halında da eyni kombinasiyanı qəbul etmir.

24. **Kaskad silinmə niyə məhdudlaşdırılıb?**  
   Şagirdin və ya təyinatın silinməsi qiymət, davamiyyət və kitab tarixçəsini itirməməlidir.

25. **Şifrələr necə saxlanılır?**  
   Hər şifrəyə təsadüfi duz seçilir və PBKDF2-HMAC-SHA256 ilə heş hesablanır. Duz, heş və iterasiya sayı saxlanılır.

26. **Heşə duz əlavə etmək nə verir?**  
   Eyni şifrə fərqli hesablarda fərqli heş verir və əvvəlcədən hesablanmış cədvəllərlə müqayisəni çətinləşdirir.

27. **Rol yoxlaması harada aparılır?**  
   Hər səlahiyyətli əməliyyatda SchoolService hesabı bazadan yoxlayır və lazım olan rol və təyinatı tələb edir.

28. **Sessiya nə zaman etibarsız olur?**  
   Çıxışda, deaktiv hesabda və ya şifrəsi və rolu başqa sessiyada dəyişmiş hesabın növbəti əməliyyatında.

29. **Qiymət olmayan şagirdin orta balı nədir?**  
   Orta bal null-dur. Sıfır ayrıca həqiqi qiymət ola bilər.

30. **Davamiyyət faizi necə hesablanır?**  
   İştirak edən və gecikən qeydlərin cəmi bütün qeyd olunmuş statusların sayına bölünüb 100-ə vurulur.

31. **Dərs vaxtı toqquşması necə yoxlanılır?**  
   Yeni başlanğıc mövcud bitişdən əvvəl və mövcud başlanğıc yeni bitişdən əvvəldirsə, ortaq müəllim, sinif və ya kabinet konflikti yaranır.

32. **Eyni son kitab nüsxəsini iki nəfər ala bilərmi?**  
   Yazma kilidi və tranzaksiya inventar yoxlamasını və azalmasını ardıcıl icra edir. İkinci istək boş nüsxə qalmadıqda rədd edilir.

33. **Kitab iki dəfə qaytarılsa nə baş verir?**  
   Qaytarma sahəsi doludursa, servis yeni qaytarmanı rədd edir və nüsxə sayı dəyişmir.

34. **Davamiyyətin toplu yazılmasında bir sətir səhv olsa nə olur?**  
   Tranzaksiya bütövlükdə geri alınır. Düzgün məlumatla əməliyyatı yenidən saxlamaq olar.

35. **SQL injection riski necə azaldılır?**  
   LINQ istifadəçi dəyərlərini parametrləşdirir. ADO.NET əmrlərində dəyərlər parametrdir, dinamik baza adı isə ciddi formatdan keçir.

36. **Müəyyən filtr hesabat ixracına necə ötürülür?**  
   Hesabat ekrandakı Filter dəyəri ilə Business qatından yenidən soruşulur və eyni nəticə ixrac edilir.

37. **CSV-də Azərbaycan hərfləri necə qorunur?**  
   Fayl UTF-8 BOM kodlaşdırması ilə yazılır, dırnaq və vergül düzgün qaçırılır.

38. **Excel ixracı necə işləyir?**  
   ClosedXML başlıq, mətn, rəqəm və tarixləri uyğun Excel xanaları kimi yazır.

39. **PDF necə yaranır?**  
   WinForms PrintDocument səhifələri tərtib edir. PDF düyməsi Microsoft Print to PDF printerini seçir. Çap dialoqundan printer əl ilə də seçilə bilər.

40. **Ehtiyat nüsxə necə təhlükəsiz bərpa olunur?**  
   SQL Server nüsxəni yoxlayır, yeni baza adı və ayrı fiziki fayl yolları seçilir. Mövcud baza adı rədd edilir.

41. **Testlər əsas bazaya toxunurmu?**  
   Yerli biznes testləri SQLite yaddaş bazası istifadə edir. SQL sınaqları təsadüfi adla yaradılan təcrid olunmuş bazalara yazır.

42. **Dil və mövzu harada qalır?**  
   Masaüstü istifadəçisinin LocalAppData qovluğundakı JSON faylında. Yeni proses eyni faylı oxuyur.

43. **İmtahan balı niyə iki dəfə hesablanmır?**  
   Bir iş və şagird üçün bir jurnal sətri var. Xam bal və 100 ballıq ekvivalent həmin sətirdədir.

44. **Ev tapşırığı necə təhvil verilir?**  
   Lokal tətbiqdə müəllim fiziki təhvil faktını təsdiqləyir. Müəllimin əlavə etdiyi fayl bazada saxlanır. Şagird onu öz kompüterinə çıxara bilir.

45. **Oxunmuş bildiriş necə tanınır?**  
   Modul, qeyd və tarixdən alınan açar istifadəçi ilə birgə saxlanır. Sorğu yalnız həmin hesabın görə bildiyi hadisələri seçir.

46. **1.0 bazasını necə yoxladınız?**  
   Test əvvəlki miqrasiyanı ayrıca bazaya tətbiq edir, sinif və şagird yazır, 2.0-a keçir və saxlanmış sahələri yenidən oxuyur.
