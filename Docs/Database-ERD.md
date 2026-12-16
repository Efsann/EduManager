# SchoolDB — ER diaqramı

```mermaid
erDiagram
    TEACHERS o|--o{ CLASSES : rəhbərlik
    CLASSES ||--o{ STUDENTS : cari_sinif
    TEACHERS ||--o{ TEACHING_ASSIGNMENTS : dərs_deyir
    CLASSES ||--o{ TEACHING_ASSIGNMENTS : qəbul_edir
    SUBJECTS ||--o{ TEACHING_ASSIGNMENTS : fənn
    TEACHERS o|--o| USERS : müəllim_hesabı
    STUDENTS o|--o| USERS : şagird_hesabı
    STUDENTS ||--o{ GRADES : qiymət
    TEACHING_ASSIGNMENTS ||--o{ GRADES : təyinat
    STUDENTS ||--o{ ATTENDANCE : iştirak
    TEACHING_ASSIGNMENTS ||--o{ ATTENDANCE : sessiya
    TEACHING_ASSIGNMENTS ||--o{ TIMETABLE : plan
    BOOKS ||--o{ BOOK_LOANS : nüsxə
    STUDENTS ||--o{ BOOK_LOANS : borc
    USERS ||--o{ AUDIT_LOGS : əməliyyat
    TEACHING_ASSIGNMENTS ||--o{ COURSEWORK : iş
    COURSEWORK o|--o{ GRADES : nəticə
    COURSEWORK ||--o{ COMPLETIONS : təhvil
    STUDENTS ||--o{ COMPLETIONS : tamamlama
    USERS ||--o{ READ_RECEIPTS : oxuma
    USERS o|--o{ ANNOUNCEMENTS : müəllif
    CLASSES o|--o{ ANNOUNCEMENTS : auditoriya
    SCHOOL_PROFILES {
      int Id PK
      int Year
      int Term
      string Language
      bool Dark
      bytes Logo
    }
    SCHOOL_EVENTS {
      int Id PK
      string Title
      date Start
      date End
      int Audience
      int Category
    }
    COURSEWORK {
      int Id PK
      int AssignmentId FK
      int Kind
      int Maximum
      date Date
      bool Cancelled
    }
    COMPLETIONS {
      int Id PK
      int StudentId FK
      int CourseworkId FK
      date Date
    }
    READ_RECEIPTS {
      int Id PK
      int UserId FK
      string Key
    }

    CLASSES {
      int Id PK
      int SupervisorId FK
      string Name
      int AcademicYear
      int Capacity
    }
    STUDENTS {
      string RegistrationNumber UK
      string Notes
      int Id PK
      int ClassId FK
      date BirthDate
      date EnrolledOn
      bool Active
    }
    TEACHERS {
      int Id PK
      string Email UK
      bool Active
    }
    SUBJECTS {
      int Id PK
      string Code UK
      string Name UK
    }
    TEACHING_ASSIGNMENTS {
      int Id PK
      int TeacherId FK
      int ClassId FK
      int SubjectId FK
    }
    USERS {
      int Id PK
      string Username UK
      string PasswordHash
      int Role
      int TeacherId FK
      int StudentId FK
      int SecurityVersion
    }
    GRADES {
      int CourseworkId FK
      int RawScore
      string Title
      string Notes
      int Id PK
      int StudentId FK
      int AssignmentId FK
      date Date
      int Type
      int Score
    }
    ATTENDANCE {
      int Id PK
      int StudentId FK
      int AssignmentId FK
      date Date
      int Status
    }
    TIMETABLE {
      int Id PK
      int AssignmentId FK
      int Day
      int StartMinute
      int Duration
      string Classroom
    }
    BOOKS {
      int Id PK
      string Isbn UK
      int TotalCopies
      int AvailableCopies
    }
    BOOK_LOANS {
      int Id PK
      int BookId FK
      int StudentId FK
      date BorrowedOn
      date DueOn
      date ReturnedOn
    }
    ANNOUNCEMENTS {
      int Id PK
      date PublishedOn
      int Audience
      int Priority
      bool Active
    }
    AUDIT_LOGS {
      int Id PK
      int UserId FK
      datetime UtcTime
      string Action
      string Entity
      int TargetId
    }
    APPLICATION_SETTINGS {
      int Id PK
      string Key UK
      string Value
    }
```

Tarix və yaş qaydaları, bal, tutum, rol əlaqəsi, inventar və dərs vaxtı SQL `CHECK` məhdudiyyətləri ilə qorunur. Tarixçə əlaqələri `ON DELETE NO ACTION` istifadə edir.

| Obyekt | Əlavə unikal açar |
| --- | --- |
| Classes | Name + AcademicYear |
| TeachingAssignments | ClassId + SubjectId |
| Grades | Adi qiymətlərdə StudentId + AssignmentId + Date + Type, əlaqəli nəticədə StudentId + CourseworkId |
| Students | RegistrationNumber, dolu nömrələr üçün |
| Completions | StudentId + CourseworkId |
| ReadReceipts | UserId + Key |
| Attendance | StudentId + AssignmentId + Date |
| BookLoans | StudentId + BookId, aktiv verilişlər üçün |
| Users | TeacherId və StudentId üçün ayrıca filtrlənən indekslər |
 
`Announcements` auditoriya filtri ilə oxunur. `ApplicationSettings` məktəbin ortaq parametrlərini saxlayır. EF Core ayrıca `__EFMigrationsHistory` sistem cədvəlini yaradır.
