# EduManager 2.0 — Məktəb idarəetmə sistemi

EduManager müasir proqramlaşdırma fənni üçün hazırlanmış C# və Windows Forms masaüstü tətbiqidir. SQL Server üzərində şagird profillərini, müəllimləri, sinifləri, qiymət jurnalını, davamiyyəti, həftəlik dərs cədvəlini, imtahanları, ev tapşırıqlarını, təqvimi, bildirişləri, kitabxananı və elanları idarə edir. Tətbiq yerli SQL Server ilə internetsiz işləyir.

## Nümayişə sürətli giriş

Universitet təqdimatı üçün `artifacts/EduManager-Final-Windows.zip` arxivini tam çıxarın. SQL Server Express LocalDB quraşdırılmış kompüterdə **Demo.cmd** açın. İlk dəfə **Nümayiş bazasını aç → Bəli** seçin. `SchoolDB_Demo2` bazası və nümayişə aid profil adi iş profilindən ayrıdır. Əsas iş üçün **Start-EduManager.cmd** açın.

- [Müəllimin dörd tələbi üzrə audit](Docs/REQUIREMENTS_AZ.md)
- [6 dəqiqəlik canlı nümayiş](Docs/UNIVERSITY_DEMO_AZ.md)
- [Geniş nümayiş üçün 18 addım](Docs/DEMO_GUIDE_AZ.md)
- [Yoxlama matrisi və buraxılış hesabatı](Docs/FINAL_QUALITY_REPORT_AZ.md)

## Adi məktəb bazası ilə başlatmaq

1. Windows arxivini çıxarın və `Start-EduManager.cmd` faylını açın. Mənbədən işləmək üçün Visual Studio-da `EduManager.sln` açın, başlanğıc layihəsi kimi `EduManager.UI` seçin və **F5** düyməsini basın.
2. **Verilənlər bazası** düyməsinə basın. LocalDB üçün server adı `(localdb)\MSSQLLocalDB`, baza adı `SchoolDB` olur. Alternativ instansiyalar üçün **Serveri tap** düyməsinə basın və ya server adını daxil edin.
3. **Yadda saxla** düyməsinə basın. Boş bazada ilkin quraşdırma açılır. Sınaq üçün **Nümayiş məlumatları və üç nümunə hesab əlavə et** seçin və saxlayın. Yeni məktəb üçün həmin seçimi boş saxlayın və öz administrator şifrənizi müəyyən edin.
4. Hesab məlumatlarını daxil edin. Texniki ilkin şərtlər, alternativ əmrlər və çap addımları [Quraşdırma təlimatındadır](INSTALLATION.md).

## Nümayiş hesabları

| Rol | İstifadəçi adı | Nümayiş şifrəsi |
| --- | --- | --- |
| Administrator | `admin` | `EduAdmin!2026` |
| Müəllim | `muellim` | `EduTeacher!2026` |
| Şagird | `sagird` | `EduStudent!2026` |

Nümayiş bazasında 120 uydurma şagird, 16 müəllim, 10 sinif, 12 fənn, 250 həftəlik dərs, 1 080 qiymət, son 60 günlük dövr üzrə davamiyyət, 60 kitab, 26 veriliş, 10 imtahan, 20 tapşırıq, 4 tədbir və 4 elan var. Açıq nümayiş şifrələri ilə şəxsi məlumat yükləməyin.

## Layihə quruluşu

| Layihə | Təyinat |
| --- | --- |
| EduManager.Entities | Varlıqlar və təsnifatlar |
| EduManager.DataAccess | EF Core, SQL Server, repozitoriyalar, miqrasiyalar və ehtiyat nüsxə |
| EduManager.Business | İcazələr, doğrulama, tədris və kitabxana əməliyyatları, hesabatlar |
| EduManager.UI | WinForms, dizaynerlər, qrafiklər, AZ/EN və mövzular |
| EduManager.Tests | xUnit vahid və inteqrasiya testləri |

- [İstifadəçi təlimatı](Docs/UserGuide.md)
- [Arxitektura](Docs/Architecture.md) və [verilənlər bazasının ER diaqramı](Docs/Database-ERD.md)
- [Layihə izahı](Docs/ProjectExplanation.md) və [müdafiə üçün sual-cavab](Docs/DefenseQuestions.md)
- [Vizual audit, ekranlar üzrə ballar və yoxlama nəticələri](Docs/VISUAL_AUDIT_AZ.md) · [Ekran görüntüləri](Docs/Screenshots/)
- [Test hesabatı](Docs/TEST_REPORT.md)
- [SQL quraşdırma skripti](Database/SchoolDB.sql) və [nümunə sorğular](Database/SampleQueries.sql)
