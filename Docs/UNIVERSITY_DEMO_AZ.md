# EduManager · 6 dəqiqəlik canlı nümayiş

## Təqdimat planı

1. **Məktəbin ehtiyacı** — Şagirdin qiyməti necə daxil edilir və həmin nəticəni kim görə bilir?
2. **Dörd Windows forması** — Giriş, əsas pəncərə, profil və redaktə pəncərəsini ardıcıl açın.
3. **Gündəlik iş** — Müəllim qiymət yazır, şagird nəticəsini görür, administrator sinif üzrə hesabat alır.
4. **Sübut** — Eyni balın müxtəlif hesablarda göründüyünü göstərin. Yığım və sınaq nəticələrini deyin.

## Dərsdən əvvəl

Windows x64 kompüterdə SQL Server Express LocalDB-ni işə salın. Windows arxivini tam çıxarın. `Demo.cmd` açın, ilk dəfə **Nümayiş bazasını aç → Bəli** seçin. Nümunə məktəbin bazası `SchoolDB_Demo2` olmalıdır. Yalnız bu nümayiş bazasında işləyin. Mənbə arxivindəki `EduManager.sln` həllini Visual Studio-da açın. `EduManager.UI` layihəsində `LoginForm.cs`, `MainForm.cs`, `ProfileForm.cs` və `EditDialog.cs` fayllarını sinif elanları görünən yerdə hazırlayın.

| Rol | İstifadəçi adı | Nümayiş şifrəsi |
|---|---|---|
| Administrator | `admin` | `EduAdmin!2026` |
| Müəllim | `muellim` | `EduTeacher!2026` |
| Şagird | `sagird` | `EduStudent!2026` |

## Canlı çıxış

### 0:00–0:40 · Problemi və həlli təqdim edin

**Göstərin** — `LoginForm` pəncərəsində `admin` hesabı ilə daxil olun. `MainForm` açıldıqda şagird sayını, həftəlik davamiyyət qrafikini və bal bölgüsünü göstərin.

**Deyin** — “EduManager məktəbin qeydiyyatını, qiymət jurnalını və davamiyyətini SQL Server-də birləşdirir. Bu gün bir qiymətin müəllimdən şagirdə və rəhbərliyə necə çatdığını göstərəcəyəm.”

### 0:40–1:40 · Dörd formanı sübut edin

**Göstərin** — **Şagirdlər** səhifəsinin **Axtar** sahəsinə `EM-00001` yazın. Aylin Məmmədovun sətrini seçib **Profil** düyməsini basın. `ProfileForm` daxilində **İcmal** və **Davamiyyət tarixçəsi** bölmələrini göstərin. **Redaktə et** ilə `EditDialog` açın. Qeydiyyat nömrəsini göstərib **Ləğv et** seçin. Visual Studio-da dörd fayldakı `: Form` elanlarını göstərin.

**Deyin** — “İlk iki pəncərə giriş və idarəetmə üçündür. Üçüncü pəncərə şagirdin profilini göstərir. Dördüncü pəncərə seçilmiş qeydi redaktə edir. Bunların hər biri ayrıca Windows Forms sinfidir.”

### 1:40–2:20 · Dərs planını göstərin

**Göstərin** — **Dərs bölgüsü** bölməsində 5A sinfi üzrə Azərbaycan dili təyinatını göstərin. **Dərs cədvəli → Həftəlik görünüş** açın. Sonra **Sistemdən çıx → Bəli** seçin.

**Deyin** — “Məktəb sinfi, fənni və müəllimi əlaqələndirir. Proqram müəllim, sinif və kabinet üzrə üst-üstə düşən dərsləri yoxlayır.”

### 2:20–3:35 · Müəllim kimi qiymət yazın

**Göstərin** — `muellim` hesabına daxil olun. **Qiymət jurnalı → Əlavə et** seçin. **Tədris təyinatı** sahəsində **5A · Azərbaycan dili**, **Şagird** sahəsində **Aylin Məmmədov** seçin. Bugünkü tarixi saxlayın. **Qiymətləndirmə** üçün **Layihə**, **Qiymətləndirmənin adı** üçün `Təqdimat`, **Bal** üçün `92` daxil edin. **Yadda saxla** basın, jurnal sətrini göstərin və hesabdan çıxın.

**Deyin** — “Müəllim yalnız öz tədris təyinatları üzrə qiymət yaza bilir. İndi daxil etdiyim 92 balı şagirdin hesabından yoxlayacağam.”

**Təkrar nümayiş** — Həmin şagirdə eyni dərs və tarix üzrə **Layihə** qiyməti artıq yazılıbsa, əvvəlki nümunəni göstərin və ya istifadə olunmamış qiymətləndirmə növünü seçin. Başlığı dəyişmək kifayət etmir.

### 3:35–4:25 · Şagirdin gördüyü nəticəni yoxlayın

**Göstərin** — `sagird` hesabı ilə **Qiymət jurnalı** bölməsini açın. Tarixi, Azərbaycan dili fənnini və **92** balı göstərin. Bu hesabda qiymət əlavə etmək və silmək düymələrinin olmadığını vurğulayın. **Davamiyyət** və **Ev tapşırıqları** bölmələrini açıb hesabdan çıxın.

**Deyin** — “Şagird öz nəticələrini görür. Qiyməti dəyişmək səlahiyyəti yoxdur.”

### 4:25–5:30 · Nəticəni profil və hesabatda göstərin

**Göstərin** — `admin` hesabına qayıdın. **Şagirdlər → EM-00001 → Profil → İcmal** bölməsində son qiyməti göstərin. **Qiymət tarixçəsi** cədvəlində **Bal** sütunu üçün lazım gəlsə sağa sürüşdürün. **Bağla** basın. **Hesabatlar** bölməsində **Hesabat növü → Qiymət jurnalı** və **Sinif → 5A** seçin. **Diaqram** pəncərəsini açıb bağlayın, **Çapa baxış** seçin.

**Deyin** — “Müəllimin yazdığı bal şagirdin profilində də görünür. Rəhbərlik eyni məlumatlardan sinif üzrə hesabat hazırlaya bilir.”

### 5:30–6:00 · Yekunlaşdırın

**Göstərin** — Çapa baxışı bağlayın. Mövzu düyməsini və **EN** seçimini göstərin. **AZ** ilə dili, sonra mövzunu geri qaytarın.

**Deyin** — “Layihə C# və Windows Forms ilə hazırlanıb. Tətbiqdə dörd ayrıca forma var. Release yığımı xətasız tamamlanıb və 31 avtomatlaşdırılmış testin hamısı keçib. Bir qiymətin üç rolda necə istifadə olunduğunu canlı göstərdim.”
