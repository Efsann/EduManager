# EduManager · Müəllimin dörd tələbi üzrə audit

**15 dekabr 2026** · C# · Windows Forms · .NET 8 · SQL Server Express LocalDB

| Tələb | Nəticə | Yoxlanmış sübut |
|---|---|---|
| Ən azı dörd Windows forması | **Ödənilir** | Tətbiqin öz DLL-ində birbaşa `System.Windows.Forms.Form` sinfindən törəyən 4 ayrı sinif var. Dördü də normal iş axınında açıldı. |
| Keyfiyyətli interfeys | **Auditə görə ödənilir** | Əsas pəncərə 1366×768 ölçüsündə, 120 DPI miqyasında yoxlanıldı. Hər iki mövzu, Azərbaycan və ingilis dili, axtarış, filtrlər, qrafiklər və profil bölmələri sınaqdan keçirildi. |
| Məktəbin iş tələbləri | **Yoxlanmış əhatədə ödənilir** | Qeydiyyat, tədrisin təşkili, qiymətləndirmə, davamiyyət, kitabxana, elanlar və rəhbərlik üçün hesabatlar SQL Server üzərində işləyir. |
| Təqdimat və canlı nümayiş | **Hazırdır, auditoriya qarşısında icra qalır** | Altı dəqiqəlik plan və çıxış mətni hazırlanıb. Müəllimin qiymət yazması və iki başqa rolda nəticənin yoxlanması sınaq bazasında icra edilib. Müəllim qarşısında çıxış bu auditin tərkibində olmayıb. |

## 1. Dörd formanı necə yoxlamaq olar?

Fayl yolları `EduManager.sln` yerləşən qovluqdan başlayır. Visual Studio-da hər faylı **View Code** ilə açıb `: Form` elanını göstərin. Hər formanın ayrıca `.Designer.cs` faylı da var.

| Tam sinif adı | Mənbə faylı | İşlək funksiyası |
|---|---|---|
| `EduManager.UI.LoginForm` | `EduManager.UI/LoginForm.cs` | Bağlantı və istifadəçinin sistemə girişi |
| `EduManager.UI.MainForm` | `EduManager.UI/MainForm.cs` | Rol üzrə menyu, göstəricilər və modullar arasında keçid |
| `EduManager.UI.ProfileForm` | `EduManager.UI/ProfileForm.cs` | Seçilmiş şagirdin, müəllimin və ya sinfin məlumatları, tarixçəsi, qrafiki və redaktəyə keçid |
| `EduManager.UI.EditDialog` | `EduManager.UI/EditDialog.cs` | Məlumat daxil etmə, yoxlama, saxlama və imtina |

İlkin buraxılışın metadatasında 3, yenilənmiş buraxılışda 4 forma sinfi aşkarlandı. Əvvəllər `Profiles.cs` daxilində `new Form()` ilə qurulan profil ayrıca `ProfileForm` sinfinə keçirildi. `Profiles.cs` seçilmiş qeydi bu formaya ötürür. `TablePage` bir `UserControl`-dur. O, `partial` faylları, standart dialoqlar və eyni sinfin təkrar açılmış pəncərələri sayılmayıb.

**Canlı sübut** — Giriş → Ana səhifə → Şagirdlər → `EM-00001` → Profil → Redaktə et. Bu ardıcıllıqda dörd ayrı forma açılır.

## 2. Görünüş və istifadə rahatlığı

- Administratorun 21, müəllimin 12 və şagirdin 12 bölmə keçidi yoxlanıldı. Bildirişlər bu saya daxildir. Administratorun 21 görünüşü həm işıqlı, həm də qaranlıq mövzuda nəzərdən keçirildi.
- Dəyişməyən yan menyu və başlıq bölməni tanımağa kömək edir. Ana səhifədə göstəricilər və qrafiklər, cədvəllərdə isə axtarış və əməliyyat düymələri bir yerdədir. Qiymət səviyyəsi və davamiyyət statusu rənglə yanaşı mətnlə də göstərilir.
- Şagird profilində 9, müəllim və sinif profillərində hərəsində 6 bölmə hər iki mövzuda açıldı. Hər dəfə **Redaktə et** seçilən qeydi yüklədi.
- Enli tarixçə cədvəllərində son sütunlara üfüqi sürüşdürmə ilə çatılır. Kiçik ekranda qiyməti tez göstərmək üçün **İcmal → Son qiymətlər** bölməsindən istifadə edin. Sınaq 1366×768 pəncərədə aparılıb. Bütün monitor və miqyas kombinasiyaları qiymətləndirilməyib.

## 3. Məktəbin gündəlik işinə uyğunluq

| Məktəbin ehtiyacı | Proqramda görülən iş və sınaq nəticəsi |
|---|---|
| Qeydiyyat və uçot | Şagird, müəllim, sinif və fənn əlavə edildi, redaktə olundu və dərs bölgüsü quruldu. Əlaqəsiz sınaq şagirdi və müəllimi silindi. |
| Dərs planı | Dərs yaradıldı və müddəti dəyişdirildi. Həftəlik görünüş yoxlanıldı. Avtomatik test müəllim, sinif və kabinet üzrə vaxt toqquşmasını yoxlayır. |
| Qiymət jurnalı və davamiyyət | Fərdi və toplu qiymət yazıldı. Davamiyyət sessiyası saxlandı, gecikmə düzəlişi SQL sorğusu ilə təsdiqləndi. |
| İmtahan və ev tapşırığı | 45/50 və 42/50 nəticələri jurnalda 90 və 84 bala çevrildi. Ev tapşırığının tamamlanma qeydi yoxlanıldı. |
| Kitabxana | Kitab verildi, müddəti uzadıldı və qaytarıldı. Mövcud nüsxə sayı 2 → 1 → 2 oldu. |
| Məlumatlandırma | Tədbir və elan yaradıldı, redaktə edildi. Təqvim, bildirişi açmaq və oxunmuş kimi qeyd etmək sınaqdan keçirildi. |
| Rəhbərlik və nəzarət | 11 hesabat növü açıldı. 5A üzrə filtr, diaqram və çapa baxış yoxlanıldı. Hesablar, fəaliyyət jurnalı və tənzimləmələr administrator menyusunda açıldı. |

**Bir qiymətin üç rolda yoxlanması** — `muellim` hesabı 5A sinfində Azərbaycan dili üzrə `EM-00001` nömrəli şagirdə 92 bal yazdı. SQL sorğusunda həmin qeyd tapıldı. `sagird` hesabı eyni nəticəni gördü və jurnalda yazma əmrləri yox idi. Administrator **Profil → Qiymət tarixçəsi** bölməsində 92 balı yenidən gördü.

Qiymətləndirmə məktəbin sadalanan əməliyyatlarına aiddir. Konkret məktəbin əlavə daxili qaydaları və rəsmi qəbul qərarı barədə məlumat verilməyib.

## 4. Təqdimat və texniki yoxlama

**Çıxış planı** — Məktəbin ehtiyacı → dörd forma → dərs bölgüsü → müəllimin qiymət yazması → şagirdin nəticəsi → sinif hesabatı. Canlı çıxış mətni və vaxt bölgüsü nümayiş təlimatındadır.

**Yığım** — Release rejimində yenidən yığıldı. 0 xəta, 0 xəbərdarlıq. 31 testdən 31-i keçdi, 0 test buraxıldı. Altı test SQL Server inteqrasiyasını əhatə edir.

**Üsul** — Mənbə faylları, əvvəlki və yeni DLL metadatası yoxlanıldı. Nəşrin DLL-ləri ilə işləyən real WinForms pəncərələrində düymələr və keçidlər avtomatlaşdırıldı, görüntülər nəzərdən keçirildi. Sınaq üçün ayrıca LocalDB bazası yaradıldı. Proses yenidən başladıldıqdan sonra 11 bölmədə əvvəlki qeydlər tapıldı. UI sınaqları 31 avtomatlaşdırılmış layihə testindən ayrıca aparılıb.
