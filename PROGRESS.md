# EduManager 2.0 · 14 dekabr 2026

İş mövcud beş layihə üzərində davam etdirilib. 1.0 arxivlərinin yerli bərpa nöqtəsi `.build/Recovery-1.0` qovluğundadır. Bərpa nüsxələri, müvəqqəti profillər, test bazaları və keşlər təhvil paketinə daxil edilmir.

## Mərhələlər

- [x] 01. Audit zamanı 59 ilkin fayl arxivlə tutuşduruldu. Əvvəlki 19 test nəzərdən keçirildi. Toplu qiymət yazılmaması, aktiv olmayan şəxslərin sayılması, xəbərdarlıqsız çıxış və tünd mövzudakı uyğunsuzluqlar müəyyən edildi.
- [x] 02–05. Vizual üslub, tətbiq ikonu, giriş, yığılan menyu, mövzular və istifadəçi əmrləri yeniləndi. İkinci nüsxənin eyni profildə açılması yoxlanıldı.
- [x] 06 və 20. Hər üç rol üçün panel, verilənlərdən hesablanan qrafiklər, sürətli əməliyyatlar və giriş sərhədləri yoxlanıldı.
- [x] 07–09. Şagird və müəllim profilləri, sinif məlumatları, qeydiyyat, fənn, təyinat, foto və süzgəclər yeniləndi.
- [x] 10–12. Fərdi və toplu jurnal, qeydlər, davamiyyət sessiyası, vaxt toqquşmaları və həftəlik cədvəl yoxlanıldı.
- [x] 13–18. İmtahan, ev tapşırığı, kitabxana, tədbir, təqvim, elan, bildiriş və ümumi axtarış tamamlandı. Ctrl+K ilə 9 nəticə növünə keçid sınaqdan keçdi.
- [x] 19 və 21. Hesabatlar, məktəb profili, loqo, qiymət hədləri, çap, XLSX, CSV və PDF çıxışı yoxlanıldı. 108 sətrə və altı səhifəli PDF-ə baxıldı.
- [x] 22–24. Formalar, cədvəllər, AZ və EN resursları, yükləmə və xəta vəziyyətləri yeniləndi. Təkrar saxlama və boş nəticə yoxlanıldı.
- [x] 25–26. SchoolPlanning miqrasiyası, SQL skripti, ayrıca nümayiş profili, mövcud məlumatların saxlanması, ehtiyat nüsxə, bərpa və icazə sınaqları tamamlandı.
- [x] 27. İlkin 19, genişləndirilmiş 28 və son 30 testlik icralar keçirildi. Boş baza testində şifrə girişi düzəldildi. Son icrada 24 xidmət və 6 SQL Server sınağı keçdi. Yeni prosesdə bal, davamiyyət, qeydlər, foto və loqo yenidən oxundu.
- [x] 28. İki dildə və iki mövzuda 1366×768 və 1920×1080 pəncərələr nəzərdən keçirildi. 125% miqyasda menyu, 96 DPI rejimində başlıq və digər düzəlişlərdən sonra təkrar baxış aparıldı. 18 ekran görüntüsü seçildi.
- [x] 29. Üç hesab, ilkin hazırlıq və 18 addımlıq Azərbaycan dilində nümayiş təlimatı yazıldı.
- [x] 30. Paketlər bərpa edildi. Təmiz Release yığımında 0 xəta, 0 xəbərdarlıq oldu. EF modelində gözləyən dəyişiklik yoxdur. Windows x64 buraxılışı hazırlandı və dəfələrlə işə salındı. Başlatma faylları yaradıldı.
- [x] 30. Mənbə və Windows x64 arxivləri yaradıldı. Çıxarılmış paketdə hər iki başlatma faylı sınaqdan keçdi. Lokal NuGet keşi ilə ardıcıl yığım və 30/30 test təkrar yoxlanıldı. Arxivlərdə CRC və fayl məzmunu tutuşduruldu.
- [x] 31. [Yekun keyfiyyət hesabatı](Docs/FINAL_QUALITY_REPORT_AZ.md), [test protokolu](Docs/TEST_REPORT.md) və təlimatlar yeniləndi.

## Vizual audit · 14 dekabr 2026

- [x] İki mövzu üzrə ilkin 132 görüntü arxivləşdirildi. Hər rolun menyusu, giriş, əsas bölmələr, profillər, redaktorlar və hesabatlar müqayisə olundu.
- [x] Naviqasiya, düymələr, məlumat kartları, qrafiklər, formalar, cədvəllər və vəziyyət göstəriciləri yeniləndi.
- [x] 1366×768 və kiçildilmiş pəncərələrdə Azərbaycan dilində yazılar, seçimin saxlanması və əsas iş axınları yoxlanıldı. [Ekranlar üzrə nəticələr](Docs/VISUAL_AUDIT_AZ.md) sənədləşdirildi.

## Təkrar yoxlama üçün

- [ ] 150% sistem miqyasını və ikinci fiziki kompüterdə ilk açılışı yoxlamaq.
- [ ] Windows fayl seçimi dialoqundan şəkil seçmək və fərqli sistem mövzularında yerli idarəetmə elementlərini sınamaq.
- [ ] Daha böyük məktəb bazasında uzunmüddətli yaddaş istifadəsini və eyni vaxtda çoxsaylı sorğuları ölçmək.

Açıq bəndlər və əlavə seçimlərin əhatəsi keyfiyyət hesabatında ayrıca göstərilib.
