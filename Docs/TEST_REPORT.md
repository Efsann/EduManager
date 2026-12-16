# EduManager 2.0 · test protokolu

14 dekabr 2026. Windows x64 və SQL Server Express LocalDB. Son təmiz Release yığımı 0 xəta və 0 xəbərdarlıqla bitdi.

| Qrup | İcra | Keçdi | Uğursuz | Buraxıldı |
| --- | ---: | ---: | ---: | ---: |
| Xidmət, yaddaşdakı SQLite, seçimlər və ixrac | 24 | 24 | 0 | 0 |
| SQL Server, miqrasiya, bərpa və paralel giriş | 6 | 6 | 0 | 0 |
| Cəmi | **30** | **30** | **0** | **0** |

Bu say son xUnit icrasına aiddir. Təkrar yığımlar və ayrıca WinForms yoxlamaları saya əlavə edilməyib. İlkin genişləndirilmiş testdə boş baza üçün seçilmiş şifrə 12 simvol tələbindən qısa idi. Test girişi düzəldildi. Sonrakı tam icralarda uğursuzluq qalmadı.

## Təkrar icra

PowerShell-də layihənin əsas qovluğundan bu əmrləri icra edin.

```powershell
.\Scripts\Build.ps1
.\Scripts\Test.ps1 -SqlServer '(localdb)\MSSQLLocalDB'
```

SQL sınaqları yalnız `EDUMANAGER_TEST_SQLSERVER` təyin edildikdə işləyir. Skript parametr verilərsə bu dəyişəni müvəqqəti təyin edir. Hər inteqrasiya testi öz bazasını yaradır. Mühitin verilənlər bazası yaratmaq və test nüsxələrini idarə etmək hüququ olmalıdır.

## İnterfeysin yenilənməsindən sonra

Release yığımı və 30 test təkrar icra olundu. [Vizual auditdə](VISUAL_AUDIT_AZ.md) ekranlar, ölçülər və nəticələr göstərilib. Əlavə WinForms sınağında jurnalda əlavə filtr seçildi, panel yığıldı və mövzu dəyişdirildi. Filtrin sayğacı, sətir sayı və seçilmiş qeydin identifikatoru eyni qaldı. Sıfırlamadan sonra ilkin siyahı qayıtdı. İxrac menyusu, həftəlik dərs seçimi, elan lentində klaviatura ilə seçim, günün siyahısı və nəticəsiz axtarış yoxlanıldı.

## Əlavə yoxlamalar

- 1.0 sxemində saxlanmış şagirdin adı, sinfi və yeni qeydiyyat nömrəsi 2.0 miqrasiyasından sonra oxundu. Dolu bazada demo yaratmaq rədd edildi.
- WinForms sınağı giriş, şifrənin görünməsi, dil və görünüş, iki ardıcıl saxlama cəhdi ilə tək tədbirin yaradılması, axtarış və çıxışı işlətdi. Nümunə şəkil əvəzinə səhv baytlar verildikdə gözlənilən xəta alındı.
- Administratorun Ctrl+K axtarışında bütün 9 nəticə növü açıldı. Şagird, müəllim, sinif, fənn və kitabın sətir identifikatoru, tədbir, elan, imtahan və tapşırığın açılmış mətni gözlənilən nəticə ilə tutuşduruldu.
- WinForms-da 9B-nin 12 şagirdlik jurnalında 89 bal, davamiyyətində bir gecikmə və qeydlər saxlanıldı. Yeni prosesdə bunlar, şagird fotosu və məktəb loqosu yenidən oxundu. PNG şəkillərinin baytları müqayisə edildi.
- Eyni profillə iki buraxılış prosesi başladıldı. İkinci proses xəbərdarlıq göstərdi. Birinci prosesin giriş pəncərəsi açıq qaldı. Hər iki proses normal bağlandı.
- 5A üçün 108 sətirli Excel faylı və CSV yenidən oxundu. Adlar və ballar müqayisə edildi. Altı səhifəli PDF-in ilk və son səhifələri, Azərbaycan hərfləri və səhifələnmə yoxlandı.
- Eyni anda tam test və vizual yoxlama aparılan icra 2 dəqiqə 7 saniyə çəkdi. Əvvəlki ayrıca icra 27 saniyə çəkmişdi. Paralel lokal bazalarla başlanğıc və rol keçidi zamanı gecikmə müşahidə edildi. Bunlar nəzarətli performans ölçmələri deyil.
- Mənbə arxivi ayrıca boş qovluğa çıxarıldı. İlk standart paralel bərpa uğursuz bitdi. Lokal NuGet keşi ilə eyni bərpa bir MSBuild prosesi ilə keçdi. Build.ps1 və Test.ps1 buna uyğun yeniləndi. Çıxarılmış mənbələr üzərində yenilənmiş skriptlərlə yığım xətasız keçdi. 30 test yenidən keçdi, test müddəti 25 saniyə oldu.
- Ayrı qovluğa çıxarılmış Windows paketində Demo.cmd və Start-EduManager.cmd boş profillərdən başladıldı. Hər iki halda EduManager giriş pəncərəsi cavab verdi və bağlandı.
- [Keyfiyyət hesabatında](FINAL_QUALITY_REPORT_AZ.md) hər imkan üzrə yoxlamanın növü və açıq qalan hissələr göstərilib.

## Son xUnit nəticələri

Giriş testi üç rol üçün üç dəfə icra olunub. Aşağıdakı siyahı son TRX nəticəsindən götürülüb. Şifrələr və kompüterə məxsus yollar siyahıya daxil edilməyib.

| Test | Nəticə |
| --- | --- |
| `BusinessTests.AccountActivationAndPasswordChangeInvalidateOtherSessions` | Keçdi |
| `BusinessTests.AttendanceBulkIsAtomicAndUpsertsOneRecordPerSession` | Keçdi |
| `BusinessTests.AuthorizationLimitsGradeAttendanceTimetableAndAnnouncements` | Keçdi |
| `BusinessTests.BrandedReportContainsFiltersAndExportFailsOnReadOnlyDestination` | Keçdi |
| `BusinessTests.CsvAndExcelPreserveUnicodeAndEscapeSpreadsheetFormulas` | Keçdi |
| `BusinessTests.DemoLoginWorksForEachRole · admin` | Keçdi |
| `BusinessTests.DemoLoginWorksForEachRole · muellim` | Keçdi |
| `BusinessTests.DemoLoginWorksForEachRole · sagird` | Keçdi |
| `BusinessTests.EmptyDatabaseHasNoInventedStatisticsOrAlerts` | Keçdi |
| `BusinessTests.EventsAnnouncementsCalendarAndReceiptsEnforceAudience` | Keçdi |
| `BusinessTests.ExamScoresNormalizeWithoutDuplicateJournalEntriesAndRespectConflicts` | Keçdi |
| `BusinessTests.GradesRejectInvalidDuplicatesAndReturnNullableEmptySummary` | Keçdi |
| `BusinessTests.LoansCanOnlyBeExtendedWhileActive` | Keçdi |
| `BusinessTests.LoansMaintainInventoryAndDisallowDuplicateReturn` | Keçdi |
| `BusinessTests.PasswordHashesUseDifferentSaltsAndRejectInvalidValues` | Keçdi |
| `BusinessTests.RegistrationTeacherAndAssignmentAreSearchableAfterEditing` | Keçdi |
| `BusinessTests.SchoolProfileAndGradeBandsPersistAndRejectInvalidOrder` | Keçdi |
| `BusinessTests.SeedIsRepeatableAndDashboardUsesRealCounts` | Keçdi |
| `BusinessTests.StudentCrudEnforcesCapacityAndPreservesHistory` | Keçdi |
| `BusinessTests.SubjectsAndClassesSupportCrudAndRejectDuplicates` | Keçdi |
| `BusinessTests.TeacherBulkJournalAndAttendancePersistNotesAndRejectPartialWrites` | Keçdi |
| `BusinessTests.TeacherCanOnlySetOwnHomeworkAndStudentOnlySeesPersonalResults` | Keçdi |
| `BusinessTests.ThemeLanguageAndConnectionSurviveNewFileStoreInstance` | Keçdi |
| `BusinessTests.TimetableBlocksClassRoomAndTeacherOverlapAndAllowsBackToBack` | Keçdi |
| `SqlConcurrencyTests.RefusesAnotherApplicationDatabaseWithoutCreatingEduManagerTables` | Keçdi |
| `SqlConcurrencyTests.TwoSessionsCannotBorrowTheSameLastCopy` | Keçdi |
| `SqlServerTests.MigratesSeedsReopensAndQueriesAllPagesOnSqlServer` | Keçdi |
| `SqlServerTests.StandaloneSqlIsRepeatableAndBackupRestoresIntoNewDatabase` | Keçdi |
| `SqlServerTests.UnavailableSqlServerDoesNotFallback` | Keçdi |
| `SqlServerTests.UpgradePreservesExistingVersionOneEnrollment` | Keçdi |
