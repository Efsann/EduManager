# EduManager 2.0 · auditoriyada nümayiş

## Dərsdən əvvəl

Windows x64 kompüterində SQL Server Express LocalDB və PDF üçün **Microsoft Print to PDF** aktiv olmalıdır. Arxivi tam çıxarın. **Demo.cmd** faylını açın, ilk dəfə **Nümayiş bazasını aç** düyməsini basın və **Bəli** seçin. Proqram ayrıca `SchoolDB_Demo2` bazası yaradır və ya mövcud nümayiş bazasına qoşulur. Yaşıl bağlantı sətrində baza adını yoxlayın. Növbəti açılışda bu profil öz seçimini xatırlayır. Hazır tətbiq yerli SQL Server ilə internetsiz işləyir.

| Rol | İstifadəçi adı | Nümayiş şifrəsi |
| --- | --- | --- |
| Administrator | admin | EduAdmin!2026 |
| Müəllim | muellim | EduTeacher!2026 |
| Şagird | sagird | EduStudent!2026 |

Yalnız uydurma məlumatlarla işləyin. İlk quruluşdakı şagird hesabı 5A sinfində Aylin Məmmədova aiddir. Müəllim hesabı həmin sinifdə Azərbaycan dili fənnini aparır. Təkrar təqdimatda yeni qeydiyyat nömrəsi və yeni başlıq seçin.

## Təxminən 10 dəqiqəlik təqdimat

1. **Giriş.** `admin` hesabı ilə daxil olun. “Şifrə gizlidir. Proqram yalnız istəsəm istifadəçi adını yadda saxlayır.”
2. **Ana səhifə.** Aktiv şagird və müəllim sayını, orta balı, bugünkü davamiyyəti göstərin. Qrafikin sütununa siçanı gətirin. “Göstəricilər məktəbin bazasından hesablanır.” Aktiv şagirdlər kartına basın.
3. **Şagird qeydiyyatı.** **Əlavə et** seçin. Nümunə ad kimi Dəniz Nümunəli, sinif kimi 5A, qeydiyyat nömrəsi kimi UNI-501 yazın. Doğum tarixini 11 il əvvələ, qəbulu bu günə təyin edin. Qəyyum üçün Aysel Nümunəli, telefon üçün 050 000 00 00, ünvan üçün Bakı, Nümunə küçəsi 5 yazın. **Yadda saxla** seçin.
4. **Profil.** Axtarışda UNI-501 yazın, sətri seçib **Profil** açın. “Hələ qiymət yazılmadığı üçün orta bal boşdur.” Sonra EM-00001 axtarışı ilə mövcud şagirdin nəticə qrafikini və davamiyyət tarixçəsini açın.
5. **Qiymət.** **Qiymət jurnalı → Toplu qiymətləndirmə** açın. 5A və Azərbaycan dili təyinatını, bugünkü tarixi, **Layihə** növünü seçin. **Yenilə** basın. Başlığı yazın, Dənizə 92, Aylinə 88 bal verin və saxlayın. Sinfi süzüb nəticəni göstərin. Tək bal üçün **Əlavə et** işləyir.
6. **Davamiyyət.** **Davamiyyət → Davamiyyət sessiyası** açın. 5A, uyğun təyinat və bu günü seçib **Yenilə** basın. Əvvəlki qeyd olmayan dərsi seçin. **Hamı iştirak edib** basın, bir sətri seçib **Seçilənlər qaibdir** düyməsindən istifadə edin. Sayları göstərin və saxlayın.
7. **Dərs cədvəli.** 5A-nı seçib **Həftəlik görünüş** açın. Bir kartı seçin, həftəni dəyişin və cari həftəyə qayıdın. “Dərslər həftəlik təkrarlanır. Müəllim, kabinet və sinif üzrə vaxt toqquşması yoxlanır.”
8. **İmtahanlar.** 5A üçün bu gün saat 16:00-da boş kabinetdə 45 dəqiqəlik, maksimum 50 ballıq imtahan yaradın. Sətri seçin, **Nəticələr** bölməsində Aylinə 45 yazın. “Jurnalda bu nəticə 90 bala çevrilir. Düzəliş eyni qeydi yeniləyir.”
9. **Ev tapşırıqları.** 5A üçün son tarixi sabah olan 20 ballıq iş yaradın. **Nəticələr** bölməsində Aylinin işi üçün **Tamamlanıb** işarəsi qoyun və 18 yazın. “İşin qəbulunu müəllim yerli bazada qeyd edir.”
10. **Kitabxana.** **Kitab kataloqu**nda boş nüsxəsi olan aktiv kitab seçin. **Kitab verilişləri → Kitab ver** açın. Həmin kitabı, Dənizi və gələcək qaytarma tarixini seçin. Yeni sətri tapıb **Qaytar** basın. Nüsxə sayını təkrar yoxlayın.
11. **Təqvim.** Cari ayda imtahanı və tapşırığı göstərin. Qeydi olan günün tarixinə basın. **Həftə** görünüşünə keçin. **Yeni tədbir** vasitəsilə məktəb görüşü yaradın.
12. **Elan.** **Elanlar → Əlavə et** seçin. Başlıq və mətn yazın. Bu gün yayımlanan, auditoriyası hamı olan aktiv elanı 5A sinfinə yönəldin. Yuxarıdakı bildiriş sayına basın və bir qeydi oxunmuş kimi işarələyin.
13. **Hesabat.** **Hesabatlar → Qiymət jurnalı** seçin, 5A filtrini tətbiq edin. **Diaqram** və **Çapa baxış** açın. PDF, Excel və CSV-ni yazma icazəsi olan qovluğa çıxarın. Fayllardan birini açıb məktəb adını və nəticəni göstərin.
14. **Mövzu.** Yuxarıdakı ay və ya günəş düyməsi ilə mövzunu dəyişin. Cədvəli və paneli göstərin.
15. **Dil.** **EN** seçin, **Ctrl+K** ilə şagirdin qeydiyyat nömrəsini axtarın. **AZ** ilə geri qayıdın.
16. **Müəllim.** **Sistemdən çıx** seçin və `muellim` hesabına keçin. **Dərs bölgüsü**, jurnal, davamiyyət, ev tapşırıqları və şəxsi cədvəli göstərin. “Müəllim yalnız tədris etdiyi sinif və fənlərdə yaza bilir.”
17. **Şagird.** `sagird` ilə daxil olun. 5A elanını, şəxsi qiymətləri, davamiyyəti, imtahanı, tapşırığı və kitabları açın. “Burada yalnız öz nəticələrimi görürəm.”
18. **Davamlılıq.** Hesabdan çıxın, giriş pəncərəsini bağlayın. **Demo.cmd** ilə yenidən açın. Mövzu və dili yoxlayın, administrator kimi UNI-501 kodunu axtarın və profilin qiymət tarixçəsini göstərin.

## Təqdimat zamanı

- Jurnalda **Digər filtrlər** ilə tarix və qiymətləndirmə növünü seçin. **Sıfırla** ilə ilkin siyahıya qayıdın. Adi cədvəllərdə çıxış əmrləri **İxrac və çap** menyusundadır.
- Kiçik ekranda sol menyunu yığın. Cədvəldə görünməyən sütunlara aşağıdakı sürüşdürmə zolağı ilə keçin.
- Təqdimat əvvəlki quruluşdan günlər sonra keçirilirsə, ilkin nümunələrin tarixləri dəyişmir. Gələcək fəaliyyət üçün 8–11-ci addımlarda yeni tarix seçin.
- Server işləmirsə **Verilənlər bazası** bölməsində instansiyanı və baza adını yoxlayın. LocalDB qurulmayıbsa, əvvəlcədən hazır Express instansiyasında ayrıca boş nümayiş bazası seçib ilkin quraşdırmada nümunələri aktivləşdirin.
