# Windows-da quraşdırma

## İlkin şərtlər

- Windows 10/11 x64 və SQL Server 2019 və ya sonrakı versiya. Pullu xidmət tələb olunmur. SQL Server Express və Express LocalDB uyğundur.
- Mənbədən yığmaq üçün Visual Studio 2022 17.14 və **.NET desktop development** iş yükü, .NET SDK 9.0.3xx və .NET 8 hədəfləmə paketləri. Layihələr `net8.0`, masaüstü layihə isə `net8.0-windows` hədəfləyir.
- Mənbədən ilk NuGet bərpası üçün internet və ya hazır lokal NuGet keşinə ehtiyac var. Öz runtime-ı ilə yayımlanan x64 buraxılışda ayrıca .NET quraşdırmaq lazım gəlmir.
- SQL Server-ə Windows inteqrə olunmuş autentifikasiya ilə daxil olunur. Quraşdırma və miqrasiya üçün baza yaratmaq və sxemi dəyişmək səlahiyyəti, gündəlik istifadə üçün tətbiq cədvəllərinə müvafiq icazələr lazımdır.

## Hazır Windows x64 buraxılışı

`artifacts/EduManager-Windows-x64.zip` arxivinin bütün fayllarını bir qovluğa çıxarın. `EduManager.UI.exe` həmin qovluqdakı kitabxanalarla işləyir. SQL Server ayrıca lazımdır. Printer xidmətinin işləməsi PDF və çap üçün tələb olunur.

- **Demo.cmd** ayrıca `%LOCALAPPDATA%\EduManager\demo-2.json` profilini açır. İlk dəfə **Nümayiş bazasını aç** seçin və ayrıca `SchoolDB_Demo2` bazasına qoşulmanı təsdiqləyin. Avtomatik nümayiş bağlantısı üçün LocalDB tələb olunur.
- **Start-EduManager.cmd** adi profili açır. Mövcud serveri dəyişmədən əvvəl bazanın ehtiyat nüsxəsini götürün. 1.0 bazasında avtomatik miqrasiya mövcud qeydləri saxlayır və yeni sahələri əlavə edir. Əvvəlki şagirdlər V1- prefiksi ilə nömrələnir.
- Mövcud hesabları olan bazaya yenidən nümunələr yazılmır. Başqa serverdə nümayiş üçün ayrıca boş baza seçin. Administrator hesabı və ictimai demo şifrələrini real istifadə üçün ayırın.

## Visual Studio

1. `EduManager.sln` açın. Solution Explorer-də **EduManager.UI → Set as Startup Project** seçin.
2. **Build → Build Solution** əmri ilə layihələri yığın. F5 ilə başladın.
3. Giriş ekranında **Verilənlər bazası** seçin. Server olaraq `(localdb)\MSSQLLocalDB`, `.\SQLEXPRESS`, `.` və ya quraşdırılmış instansiya adını daxil edin. SQL Server tətbiqi işlədən Windows istifadəçisini tanımalıdır.
4. `SchoolDB` adını saxlayın. Tətbiq EF Core miqrasiyalarını tətbiq edir. Məktəb bazasına aid olmayan cədvəllər aşkarlandıqda bağlantı rədd edilir.
5. Yeni bazada nümunə məlumatları seçin və ya `admin` üçün öz şifrənizi yaradın. Şifrə ən azı 12 simvol, bir hərf və bir rəqəmdən ibarət olmalıdır.
6. Dizayneri açmaq üçün `LoginForm.cs`, `MainForm.cs` və ya `EditDialog.cs` üzərində **View Designer** seçin.

## PowerShell

```powershell
.\Scripts\Build.ps1
.\Scripts\Run.ps1
.\Scripts\Test.ps1 -SqlServer '(localdb)\MSSQLLocalDB'
.\Scripts\Publish.ps1
.\Scripts\Run.ps1 -Published
.\Scripts\Archive.ps1
```

`Build.ps1 -Offline` əvvəlcədən bərpa edilmiş NuGet paketlərindən istifadə edir. `Test.ps1 -SqlServer` ayrıca təsadüfi adlarla LocalDB inteqrasiya bazaları yaradır və həmin test bazalarını bitirdikdə təmizləyir.

## SQL və ehtiyat nüsxələr

Sxemi əl ilə quraşdırmaq üçün [SchoolDB.sql](Database/SchoolDB.sql) skriptini SSMS-də və ya `sqlcmd -b` ilə tam icra edin. Skript miqrasiya jurnalını da yaradır. İlk giriş hesabını tətbiqdən qurun. `SampleQueries.sql` oxuma sorğularını ehtiva edir.

**Tənzimləmələr → Ehtiyat nüsxə yarat** səhifəsində SQL Server prosesinin yaza bildiyi yeni `.bak` yolunu seçin. **Nüsxəni bərpa et** əmri yoxlamadan sonra nüsxəni yeni bazaya yazır. Bərpa olunmuş nüsxəni açmaq üçün həmin baza adını **SQL Server bağlantısı** səhifəsində seçin. Uzaq SQL Server-də yollar server kompüterinə aiddir.

## Nasazlıqlar

- LocalDB siyahısı üçün `SqlLocalDB info` istifadə edin. Visual Studio Installer-dən **SQL Server Express LocalDB** komponentini əlavə etmək olar.
- Uzaq SQL Server üçün doğrulana bilən sertifikat istifadə edin. Sertifikata etibar seçimi yalnız nəzarət etdiyiniz yerli inkişaf instansiyası üçündür.
- Seçimlər standart olaraq Windows istifadəçi profilində `%LOCALAPPDATA%\EduManager\preferences.json` faylında saxlanır. Faylda server və baza adı, dil və mövzu olur. Alternativ sınaq yolu üçün `EDUMANAGER_PROFILE` mühit dəyişəninə ayrıca JSON yolu verin.
- Birbaşa PDF yaratmaq üçün **Hesabatlar → PDF** seçin. Windows-da **Microsoft Print to PDF** aktiv olmalıdır. **Çap et / PDF** ayrıca printer seçiminə imkan verir.
