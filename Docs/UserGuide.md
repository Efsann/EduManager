# EduManager 2.0 · istifadəçi təlimatı

## Giriş və naviqasiya

Təqdimat üçün [nümayiş təlimatını](DEMO_GUIDE_AZ.md) izləyin. Adi iş profili üçün **Start-EduManager.cmd** açın. Yaşıl sətirdə qoşulmuş bazanın adı görünür. **Verilənlər bazası** vasitəsilə serveri dəyişmək olar. **İstifadəçi adını yadda saxla** yalnız adı saxlayır. Enter giriş üçün işləyir.

Sol menyudakı üç xətt menyunu yığır. **Ctrl+K** ilə axtarın. Yuxarı və aşağı oxlarla nəticə seçin, Enter ilə açın. Profil düyməsindən şifrəni dəyişin. Yuxarıda ay və günəş mövzunu, EN və AZ dili dəyişir. Şəxsi seçimlər cari Windows profilinə yazılır.

Cədvəllərin axtarışı qısa fasilədən sonra yenilənir. **Digər filtrlər** əlavə şərtləri açır. Mötərizədəki rəqəm həmin hissədə aktiv olan filtrlərin sayıdır. Paneli yığanda onlar qüvvədə qalır. Tarix filtrini aktivləşdirmək üçün yanındakı xananı işarələyin. Sütun başlığını klikləyərək çeşidləyin. **Sıfırla** bütün filtrləri təmizləyir. Sətri seçdikdən sonra ona aid əmrlər aktivləşir. Uzun mətni oxumaq üçün sütunu genişləndirin. Geniş cədvəllərdə aşağıdakı zolaqla sağa keçin. **İxrac və çap** menyusu olan bölmələrdə CSV, Excel və çap əmrləri həmin menyudadır.

## Administrator

1. **Siniflər** bölməsində sinfin adını, tutumunu və tədris ilinin başlanğıc ilini daxil edin. **Fənlər** bölməsində ad və unikal kod seçin.
2. **Müəllimlər** bölməsində müəllimi yaradın. Elektron poçt ünvanı unikal olmalıdır. **Müəllim hesabı yarat** seçilmiş şəxsi hesabla əlaqələndirir. Profil həftəlik yükü dərs müddətlərinin cəmi ilə göstərir.
3. **Şagirdlər** bölməsində qəyyumu, əlaqə telefonunu, ünvanı, doğum və qəbul tarixlərini daxil edin. Nömrəni boş saxlasanız sistem yaradır. Foto PNG, JPEG və ya BMP, ən çox 2 MB və hər ölçüdə 2 600 piksel ola bilər. **Profil** bölməsində tarixçə, cədvəl, valideyn, nəticə qrafiki, qeydlər və kitab verilişləri var.
4. **Arxivləşdir** şəxsi deaktiv edir. Deaktiv şəxsə bağlı hesabla daxil olmaq olmur. **Aktivləşdir** əmri ilə geri qaytarın. Hesabı və ya tarixçəsi olan şagird üçün **Sil** əmri məlumatı saxlayır və şəxsi deaktiv edir.
5. **Dərs bölgüsü** müəllimi sinif və fənlə əlaqələndirir. Hər sinif və fənn cütlüyü üçün bir təyinat mümkündür. Tarixçəsi olan təyinatı başqa müəllimə keçirmək məhdudlaşdırılıb.
6. **Dərs cədvəli** bölməsində tarixdən asılı olmayan, həftəiçi təkrarlanan dərslər yaradılır. **Həftəlik görünüş** kartında vaxtı dəyişmək üçün dərsi seçib **Redaktə et** basın. Sinif, kabinet və müəllim üzrə toqquşmalar yoxlanılır.
7. **Tənzimləmələr → Məktəb profili → Redaktə et** vasitəsilə ad, ünvan, əlaqə, loqo, tədris ili, yarımil, hesabat başlığı, standart dil, mövzu və nümunə qiymət hədlərini dəyişin. **Fəaliyyət jurnalı** son 2 000 uyğun hadisəni UTC vaxtı ilə göstərir.

## Müəllim və administrator

- **Qiymət jurnalı → Əlavə et** bir qiymət yazır. Eyni şagird, təyinat, tarix və qiymətləndirmə növü üçün adi qiymət bir dəfə yazılır. **Toplu qiymətləndirmə** zamanı təyinatı, tarixi və növü seçin, **Yenilə** basın. Siyahıda balları və qeydləri redaktə edin. Boş yeni xana hesablanmır. Mövcud qiyməti silmək üçün jurnalda sətri seçib **Sil** basın.
- Nümunə qiymətləndirmə sistemində 0–50 təkmilləşdirmə tələb edir, 51–70 kafi, 71–90 yaxşı, 91–100 əla sayılır. Bunlar məktəbin dəyişə biləcəyi nümayiş hədləridir. I yarımil sentyabr–yanvar, II yarımil fevral–avqust intervalıdır.
- **Davamiyyət sessiyası** düyməsində sinif, təyinat və tarix seçin. **Yenilə** ilə siyahını açın. **Hamı iştirak edib** və **Seçilənlər qaibdir** düymələri toplu işarələyir. Ctrl ilə bir neçə sətir seçmək olur. **Sıfırla** son saxlanmış siyahını yenidən yükləyir. Tarix, təyinat və şagird üzrə bir qeyd saxlanır.
- **İştirak faizi** iştirak və gecikmə sayının cəminin bütün qeyd edilmiş statuslara nisbətinin 100-ə vurulmasıdır. Üzrlü və üzrsüz qaiblər məxrəcə daxildir. Qeyd olunmamış dərs və gələcək sessiya hesablanmır. Heç bir qeyd yoxdursa göstərici boşdur.
- **İmtahanlar** və **Ev tapşırıqları** bölmələrində təyinat, tarix, maksimum bal və təsvir seçin. İmtahan üçün kabinet, başlama vaxtı və müddət lazımdır. İmtahanın günü çatdıqdan sonra **Nəticələr** ilə xam bal yazın. Jurnala keçən bal ən yaxın tam ədədə yuvarlaqlaşdırılır. Bağlı qiyməti mənbə işdə düzəldin.
- Ev tapşırığına 5 MB-dək PDF, TXT, DOCX və ya XLSX əlavə etmək olur. Sənəd SQL bazasında saxlanır. Müəllim işi dərsdə qəbul edib **Tamamlanıb** seçir. Bal yazılması da tamamlanmanı qeydə alır. Tətbiqdə onlayn fayl göndərilməsi yoxdur.

## Şagird

Şəxsi qiymətlər, davamiyyət, sinif cədvəli, imtahanlar, tapşırıqlar, kitab borcları və uyğun elanlar görünür. Tapşırıqda **Bax** ilə təlimatı, son tarixi, tamamlanmanı və balı yoxlayın. Müəllim sənəd əlavə edibsə, öz kompüterinizə saxlayın.

## Kitabxana, elanlar və təqvim

**Kitab kataloqu** bölməsində ISBN, kateqoriya, müəllif və nüsxələri daxil edin. **Kitab verilişləri** bölməsindən kitab verin, müddəti uzadın və qaytarın. Aktiv veriliş olduqda kitabı arxivləşdirmək olmur. **Gecikmiş** filtri açıq borcu son tarixdən sonra göstərir.

**Elanlar** lentində elanı seçin və ya siyahıya keçin. Klaviaturada Tab ilə elan kartına keçin, boşluq düyməsi ilə seçin və Enter ilə açın. Administrator yayım, bitmə tarixi, prioritet, auditoriya və sinif müəyyən edir. **Təqvim** ay və həftə üzrə qeydləri göstərir. Günün nömrəsi və ya **+… qeyd** həmin günün tam siyahısını açır. Administrator **Yeni tədbir** ilə təqvimdən tədbir yarada bilər. Yuxarıdakı bildiriş sayına basın. Oxunmuş status hər hesab üçün ayrıca saxlanılır.

## Hesabatlar

Administrator hesabat növünü və uyğun filtrləri seçir. **Diaqram** süzülmüş məlumatları göstərir. **Çapa baxış** çap tərtibatını açır. **PDF** üçün Microsoft Print to PDF printeri aktiv olmalıdır. Excel çıxışında başlıq, məktəb məlumatı, sətir sayı və filtrlər, CSV-də sütun adları və məlumat sətirləri var. CSV UTF-8 BOM ilə yazılır. Ehtiyat nüsxə qaydaları [quraşdırma təlimatındadır](../INSTALLATION.md).
