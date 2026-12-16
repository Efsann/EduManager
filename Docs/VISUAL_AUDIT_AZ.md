# EduManager 2.0 · vizual audit

14 dekabr 2026 · Windows x64 · WinForms · Azərbaycan və ingilis dilləri

## Nəticə

Administratorun [ana səhifəsində](Screenshots/az-light-admin-Dashboard.png) həftəlik davamiyyət və bal bölgüsü 1366×768 ölçüdə, 125% miqyasda eyni anda görünür. [Qiymət jurnalında](Screenshots/az-light-Grades.png) tam görünən sətir sayı 5-dən 9-a qalxdı. Giriş pəncərəsinin hündürlüyü 835-dən 739 pikselə endi. [Çapa baxış](Screenshots/az-dark-PrintPreview.png) həmin ölçüdə əsas pəncərənin sərhədləri daxilində, 1260×744 açıldı.

| Müqayisə | İlkin | İşıqlı | Qaranlıq |
|---|---|---|---|
| Ana səhifə | [Əvvəl](Screenshots/before-az-light-admin-Dashboard.png) | [Sonra](Screenshots/az-light-admin-Dashboard.png) | [Sonra](Screenshots/az-dark-admin-Dashboard.png) |
| Qiymət jurnalı | [Əvvəl](Screenshots/before-az-light-Grades.png) | [Sonra](Screenshots/az-light-Grades.png) | [Sonra](Screenshots/az-dark-Grades.png) |

[48 seçilmiş görüntü](Screenshots/) paketlərə daxildir. Tam müqayisə ayrıca **EduManager-Visual-QA.zip** arxivindədir. Arxivi çıxarıb **index.html** faylını açın. Qovluqlarda 132 ilkin və 369 yenilənmiş PNG var. Saylara eyni ekranın müxtəlif rolları, vəziyyətləri, dilləri və ölçüləri daxildir.

## Metod və əhatə

- Proqram ayrıca LocalDB bazasında nümunə məlumatlarla işə salındı. WinForms yoxlama proqramı eyni tətbiqin işləyən formalarını açdı, menyular və dialoqlar arasında keçdi. Görüntülər `DrawToBitmap` ilə pəncərələrdən alındı. Ekranların ümumi görünüşü və seçilmiş tamölçülü şəkillər nəzərdən keçirildi. Əməliyyatların nəticəsi ayrıca yoxlanıldı.
- Əsas pəncərə Azərbaycan dilində **1366×768**, ingilis dilində **1920×1080** ölçüdə, 120 DPI rejimində yoxlanıldı. Ölçülərə çərçivə daxildir. Ekranın fiziki ayırdetmə qabiliyyəti dəyişdirilmədi. Azərbaycan dilində 1366×768 ölçü 96 DPI prosesində də sınaqdan keçdi.
- Hər üç rolun icazəli menyu səhifələri Azərbaycan dilində hər iki mövzuda açıldı. İngilis dilində və 96 DPI rejimində administratorun əsas səhifələri yoxlanıldı. Profilin 9 şagird, 6 müəllim və 6 sinif bölməsi, 11 hesabat növü və əsas dialoqlar hər iki mövzuda açıldı.
- 1080×700 pəncərədə əlavə olaraq ana səhifə, şagirdlər, jurnal, təqvim, bildirişlər və tənzimləmələr yoxlanıldı. [Çərşənbə axşamı və Cümə axşamı](Screenshots/az-light-Narrow-Calendar.png), eləcə də [Bugünkü davamiyyət](Screenshots/az-light-Narrow-Dashboard.png) iki sətirdə tam görünür.
- İlkin və son ballar 10 üzərindən dizayn qiymətləndirməsidir. Meyarlar vizual iyerarxiya, şrift, düzülüş, boşluqlar, rəng uyğunluğu, kontrast, əlçatanlıq, naviqasiya, məlumat sıxlığı, komponentlərin uyğunluğu, ölçüyə uyğunlaşma, istifadə rahatlığı və peşəkar görünüşdür. Ortaq redaktorlar və eyni quruluşlu rol görünüşləri birlikdə qiymətləndirildi. İlkin müqayisəsi ayrıca qeydə alınmayan hissələrdə tire var.

## Ekranlar üzrə qiymətləndirmə

| Ekran | Əvvəl | Sonra | Müşahidə və dəyişiklik |
|---|---:|---:|---|
| Giriş | 6 | 9 | 125% miqyasda 1293×835 pəncərə 1188×739 oldu. Ad və şifrə, giriş əmri və bağlantı vəziyyəti aydın ayrılır. |
| Başlıq və sol menyu | 6 | 9 | Məktəb adı başlıqda görünür. Yığılmış və açıq menyuda aktiv bölmə, oxunmamış bildiriş sayı və çıxış əmri seçilir. |
| Administratorun ana səhifəsi | 6 | 9 | Böyük başlıq bloku yerini bir sıra əmrlərə verdi. Hər iki əsas qrafik eyni anda görünür. |
| Müəllimin ana səhifəsi | 7 | 8,5 | Dərslər, qiymət gözləyən işlər və davamiyyət önə çəkildi. Təfərrüatlar aşağıda sürüşdürülür. |
| Şagirdin ana səhifəsi | 7 | 8,5 | Gündəlik cədvəl, son tarixlər, qiymətlər və kitablar üçün eyni ölçü və başlıq qaydası tətbiq edildi. |
| Göstəricilər və qrafiklər | 6 | 9 | Halqada bal bölgüsü, mərkəzdə qiymət sayı, yanında interval, say və yer olduqda faiz göstərilir. Məlumat olmayan günlər xətlə işarələnir. |
| Elanlar | 6 | 8,5 | Prioritet və tarix ayrıca sətrə keçdi. Seçilən kart vurğulanır. Lent, siyahı və mətn pəncərəsi yoxlanıldı. |
| Təqvim, ay | 5 | 8,5 | Sabit altı həftə əvəzinə ayın tələb etdiyi sətir sayı göstərilir. Tarix və əlavə qeyd sayı günün siyahısını açır. |
| Təqvim, həftə və gün | — | 8,5 | Həftə aralığı, gün adları və bir gündəki çoxsaylı qeydlər yoxlanıldı. Uzun başlığın tam mətni detalda açılır. |
| Şagirdlər | 6 | 9 | Baş hərflər, qeydiyyat nömrəsi, sinif və aktivlik daha rahat seçilir. Profil əmri seçilmiş sətrə bağlıdır. |
| Şagird profili | 6 | 9 | 9 bölmə üzrə yan naviqasiya, iki sütunlu şəxsi məlumat, son beş qiymət, qrafik və tarixçələr yoxlanıldı. |
| Müəllimlər | 6 | 8,5 | Ad və əlaqə sütunları, hesab yaratma və dərs bölgüsü əmrləri vahid düzülüş aldı. |
| Müəllim profili | 6 | 8,5 | 6 bölmədə əlaqə, yük, siniflər, fənlər, nəticələr və cədvəl eyni başlıq altında açılır. |
| Siniflər | 7 | 8,5 | Tədris ili və tutum sütunları, profilə keçid və seçimin rəngi uyğunlaşdırıldı. |
| Sinif profili | 6 | 8,5 | 6 bölmədə siyahı, bölgü, nəticələr, tarixçələr və cədvəl eyni naviqasiya ilə açılır. |
| Fənlər | 7 | 8,5 | Kod və ad düzləndirildi. Seçim tələb edən əmrlər aydın göstərilir. |
| Dərs bölgüsü | 7 | 8,5 | Sinif, fənn və müəllim filtrləri eyni sırada yerləşir. |
| Qiymət jurnalı | 5 | 9 | 1366×768 pəncərədə tam görünən sətirlər 5-dən 9-a çatdı. Səviyyə həm rənglə, həm mətnlə verilir. |
| Davamiyyət | 6 | 8,5 | Status işarələri, sessiya əmri və aşağıdakı yekun göstəricilər bir-birindən ayrıldı. |
| Dərs cədvəli, siyahı | 6 | 8,5 | Kabinet, sinif və fənn üzrə axtarış, əlavə filtrlər və həftəyə keçid yığcamlaşdırıldı. |
| Həftəlik dərs cədvəli | 5 | 8,5 | Vaxt, fənn, müəllim və otaq fərqli sətirlərdədir. Eyni vaxtlı dərslər üçün ayrı-ayrı sürüşdürmə zolaqları azaldıldı. |
| İmtahanlar | 6 | 8,5 | Plan, tarix və nəticə əmrləri qruplaşdırıldı. Status mətni fərqləndirildi. |
| Ev tapşırıqları | 6 | 8,5 | Son tarix, maksimum bal, vəziyyət, nəticələr və sənəd əmrləri yoxlanıldı. |
| Tədbirlər | 6 | 8,5 | Tarix süzgəcləri, redaktə, yeni tədbir və detallı baxış uyğunlaşdırıldı. |
| Kitab kataloqu | 6 | 8,5 | Başlıq, aktivlik, ümumi və hazır nüsxə sayı ayrıldı. Filtrləmə zamanı sayğaclar yenilənir. |
| Kitab verilişləri | 6 | 8,5 | Açıq və gecikmiş borclar, kitab vermə və müddəti uzatma əmrləri aydınlaşdı. |
| Hesabatlar | 6 | 8,5 | 11 hesabat növü açıldı. Diaqram, CSV, Excel, PDF, çapa baxış və çap ayrıca qaldı. |
| Hesabat diaqramı | 6 | 8,5 | Tarix və bal etiketləri oxunaqlı oldu. Qrafik aktiv filtrə əsaslanır. |
| Çapa baxış | 5 | 8 | Avtomatik böyüyən pəncərə əsas pəncərəyə uyğunlaşdırıldı. Miqyas, səhifə sayı, çap və bağlama əmrləri lokallaşdırıldı. |
| Hesablar | 7 | 8,5 | İstifadəçi adı, rol, aktivlik və hesab redaktoru eyni tərtibatdadır. |
| Fəaliyyət jurnalı | 6 | 8 | Tarix, istifadəçi, əməl və qeyd nömrəsi düzləndirildi. Çox geniş məlumatda üfüqi sürüşdürmə saxlanıldı. |
| Bildirişlər | 6 | 8,5 | Növ, tarix, başlıq, açma və oxunmuş kimi işarələmə əmrlərinə ayrıca yer verildi. |
| Tənzimləmələr | 6 | 8,5 | Şəxsi seçimlər, hesab, məktəb və baza əməliyyatları ayrıldı. Dar pəncərədə bir sütun istifadə edilir. |
| Ümumi axtarış | 6 | 8,5 | Klaviatura göstərişləri, nəticə növü, seçim fonu və gözləmə vəziyyəti əlavə edildi. Sorğu dəyişən kimi əvvəlki nəticələr təmizlənir. |
| Əlavə filtrlər və boş siyahı | — | 8,5 | Aktiv əlavə filtr sayı həmişə görünür. Nəticə olmayanda axtarışı təmizləmək və ya filtrləri dəyişmək təklif olunur. |
| Şagird və müəllim redaktorları | 6 | 8,5 | Şəxsi məlumat və qeydiyyat ayrıldı. Qoşa sahələr düzləndirildi, saxlama sətri görünən yerdə qaldı. |
| Sinif, fənn və dərs bölgüsü redaktorları | — | 8 | Eyni başlıq, məcburi sahə işarələri, fokus və alt əmrlər tətbiq olundu. |
| Tək qiymət və toplu qiymətləndirmə | 6 | 8,5 | Qiymətləndirmə növü, bal və qeyd ayrıldı. Boş və doldurulmuş siyahılar yoxlanıldı. |
| Davamiyyət sessiyası və düzəliş | 6 | 8,5 | Sinif, dərs, tarix, toplu seçim, status və yekun saylar qruplaşdırıldı. |
| Dərs, imtahan, tapşırıq və tədbir redaktorları | 6 | 8,5 | Əlaqəli tarix və rəqəm sahələri yanaşı yerləşdirildi. Uzun formalarda sahələr ayrıca sürüşür. |
| Nəticələr və ətraflı baxış | — | 8 | İmtahan və tapşırıq cədvəlləri, tədbir və elan detalları yoxlanıldı. Oxuma pəncərəsi açılarkən mətn seçilmir. |
| Kitab, veriliş və uzatma dialoqları | 6 | 8 | Tarix və nüsxə sahələri eyni üslubda işləyir. Qısa pəncərələrdə minimum ölçü səbəbindən boş yer qalır. |
| Elan redaktoru | 6 | 8,5 | Başlıq və mətn tam eni tutur. Tarix, prioritet, auditoriya ayrıca seçilir. |
| Hesab yaratma və şifrə dəyişmə | — | 8 | Şagird və müəllim əlaqələri, rol seçimi, məxfi sahələr və fokus yoxlanıldı. |
| Məktəb profili | 6 | 8 | Əlaqə, il, yarımil və seçimlər qruplaşdırıldı. Uzun forma üçün şaquli sürüşdürmə istifadə edilir. |
| SQL bağlantısı, ehtiyat nüsxə və bərpa | — | 8 | Server, baza adı, fayl yolu, izah və saxlama əmrləri nəzərdən keçirildi. |
| Gözləmə, xəbərdarlıq və təsdiq | — | 8 | Giriş zamanı yükləmə zolağı, səhv şifrə, fayl xətası və hesabdan çıxma dialoqu yoxlanıldı. |

## İstifadə rahatlığı və əlçatanlıq

- Əsas şrift Segoe UI-dır. Başlıq, bölmə adı, köməkçi yazı və rəqəmlər fərqli ölçü və çəkilərlə verilir. Daxiletmə sahəsinin sərhədi fokus zamanı vurğulanır. Əmrlərdə mətn, qısa izah və klaviatura ilə görünən fokus tətbiq edilib.
- Rənglərin nisbi parlaqlığına görə ağ səthdə əsas və köməkçi mətnin kontrastı müvafiq olaraq 16,15∶1 və 6,15∶1, qaranlıq səthdə 13,67∶1 və 8,43∶1-dir. Əsas düymədə ağ yazının bənövşəyi fonla kontrastı 6,82∶1-dir. Bunlar seçilmiş rəng cütlərinin hesablamalarıdır. Tam əlçatanlıq sertifikasiyası aparılmayıb.
- Azərbaycan dilində “İcmal”, “Qeydiyyat məlumatları”, “Həftəlik görünüş”, “İnkişaf tələb edir”, “Son təhvil tarixləri” və çapa baxış əmrləri dəqiqləşdirildi. İki dil üçün 393 unikal resurs açarı var.
- Sətir seçimi, [əlavə filtrlər](Screenshots/az-light-Filters.png), [boş nəticə](Screenshots/az-light-Empty.png), [giriş xətası](Screenshots/az-light-Invalid.png), [yükləmə](Screenshots/az-dark-Loading.png) və [xəbərdarlıq](Screenshots/az-light-Warning.png) ayrıca nəzərdən keçirildi. Əlavə şərtlər **Digər filtrlər**, cədvəllərdə fayl və çap əmrləri **İxrac və çap** menyusundadır.

## Davranış yoxlaması

Release yığımında 0 xəta və 0 xəbərdarlıq oldu. [30 xUnit testi](TEST_REPORT.md) keçdi. Əlavə WinForms sınaqları bu saya daxil deyil. Yenidən hazırlanmış Windows x64 paketində EduManager.UI.exe ayrıca sınaq profili ilə başladıldı. Giriş pəncərəsi cavab verdi, proqram 0 çıxış kodu ilə bağlandı.

- Şifrənin göstərilməsi və gizlədilməsi, səhv və düzgün giriş, istifadəçi adının yadda saxlanması, dil və mövzu dəyişikliyi, iki ardıcıl saxlama cəhdində bir tədbirin yazılması və hesabdan çıxış yoxlanıldı.
- Jurnalda filtrin, seçilmiş qeydin, həftəlik cədvəldə seçilmiş dərsin və lentdə seçilmiş elanın mövzu dəyişikliyindən sonra saxlanması yoxlanıldı. Sıfırlama, ixrac menyusunun üç əmri, təqvimdə əlavə qeydlərə keçid və boş siyahı sınaqdan keçdi.
- Ctrl+K vasitəsilə 9 nəticə növü üzrə keçid sınaqdan keçdi. [Toplu qiymət](Screenshots/az-light-Workflow-Bulk.png) və [davamiyyət](Screenshots/az-light-Workflow-Session.png) yazıldı. Qiymət, status, qeydlər, nümunə foto və loqo yeni prosesdə yenidən oxundu.
- Yenilənmə təqdimat qatındadır. SQL sxemi, rol qaydaları və qiymət hesablanması dəyişdirilməyib.

## Yoxlanmamış hallar və sərhədlər

Tələb edilən əsas səhifələrin hamısı açıldı. Windows-un fayl açma, fayl saxlama, printer seçimi və printer sürücüsü dialoqları, bütün mümkün sistem və xəta pəncərələri ayrıca yoxlanılmadı. Fiziki printerə sənəd göndərilmədi. 150% miqyas, bir neçə monitor arasında keçid, Windows-un yüksək kontrast rejimi, ekran oxuyucusu və ikinci kompüter sınaqdan keçirilmədi.

Çox geniş cədvəllərdə üfüqi, uzun formalarda şaquli sürüşdürmə saxlanılıb. Təqvimdə uzun istifadəçi mətnləri qısaldılır, tam qeyd ayrıca açılır. Bəzi tarix sahələri redaktə zamanı, seçim xanaları, pəncərə çərçivəsi və sürüşdürmə zolaqları Windows-un rənglərindən istifadə edə bilər. Sistem çərçivəsi və açılan yerli menyular pəncərədən alınmış PNG-də masaüstündən fərqli görünə bilər.
