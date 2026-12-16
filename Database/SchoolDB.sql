-- EduManager: SQL Server 2019+; run the full script in SSMS or with sqlcmd -b.
-- The application adds its initial account or optional demo records on first setup.
USE [master];
GO
IF DB_ID(N'SchoolDB') IS NULL
    CREATE DATABASE [SchoolDB];
GO
USE [SchoolDB];
GO
-- sqlcmd and SSMS can start with different defaults. Filtered indexes require these settings.
SET QUOTED_IDENTIFIER ON;
SET ANSI_NULLS ON;
SET ANSI_PADDING ON;
SET ANSI_WARNINGS ON;
SET ARITHABORT ON;
SET CONCAT_NULL_YIELDS_NULL ON;
SET NUMERIC_ROUNDABORT OFF;
GO
IF DB_NAME() <> N'SchoolDB' THROW 51001, 'Unexpected database context.', 1;
SET XACT_ABORT ON;
SET NOCOUNT ON;
BEGIN TRANSACTION;
DECLARE @LockResult int;
EXEC @LockResult = sp_getapplock @Resource = N'EduManager.Schema', @LockMode = 'Exclusive',
    @LockOwner = 'Transaction', @LockTimeout = 15000;
IF @LockResult < 0
    THROW 51000, 'Could not obtain the EduManager schema lock.', 1;
IF EXISTS (SELECT 1 FROM sys.tables WHERE is_ms_shipped = 0 AND name <> N'__EFMigrationsHistory')
BEGIN
    IF OBJECT_ID(N'dbo.__EFMigrationsHistory', N'U') IS NULL
        THROW 51001, 'SchoolDB already contains another application schema.', 1;
    IF NOT EXISTS (SELECT 1 FROM dbo.__EFMigrationsHistory WHERE MigrationId = N'20261204113039_InitialSchool')
        THROW 51001, 'SchoolDB already contains another application schema.', 1;
END;
IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;



IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Announcements] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(130) NOT NULL,
        [Body] nvarchar(2500) NOT NULL,
        [PublishedOn] date NOT NULL,
        [Audience] int NOT NULL,
        [Priority] int NOT NULL,
        [Active] bit NOT NULL,
        CONSTRAINT [PK_Announcements] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Announcements_Audience] CHECK ([Audience] BETWEEN 0 AND 3),
        CONSTRAINT [CK_Announcements_Priority] CHECK ([Priority] BETWEEN 0 AND 2)
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [ApplicationSettings] (
        [Id] int NOT NULL IDENTITY,
        [Key] nvarchar(80) NOT NULL,
        [Value] nvarchar(500) NOT NULL,
        CONSTRAINT [PK_ApplicationSettings] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Books] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(160) NOT NULL,
        [Author] nvarchar(120) NOT NULL,
        [Isbn] nvarchar(13) NOT NULL,
        [Category] nvarchar(60) NOT NULL,
        [TotalCopies] int NOT NULL,
        [AvailableCopies] int NOT NULL,
        CONSTRAINT [PK_Books] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Books_Copies] CHECK ([TotalCopies] BETWEEN 1 AND 10000 AND [AvailableCopies] BETWEEN 0 AND [TotalCopies])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Subjects] (
        [Id] int NOT NULL IDENTITY,
        [Code] nvarchar(16) NOT NULL,
        [Name] nvarchar(100) NOT NULL,
        CONSTRAINT [PK_Subjects] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Teachers] (
        [Id] int NOT NULL IDENTITY,
        [Email] nvarchar(150) NOT NULL,
        [FirstName] nvarchar(60) NOT NULL,
        [LastName] nvarchar(60) NOT NULL,
        [Phone] nvarchar(25) NOT NULL,
        [Active] bit NOT NULL,
        CONSTRAINT [PK_Teachers] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Classes] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(40) NOT NULL,
        [AcademicYear] int NOT NULL,
        [Capacity] int NOT NULL,
        [SupervisorId] int NULL,
        CONSTRAINT [PK_Classes] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Classes_Capacity] CHECK ([Capacity] BETWEEN 1 AND 100),
        CONSTRAINT [CK_Classes_Year] CHECK ([AcademicYear] BETWEEN 2000 AND 2100),
        CONSTRAINT [FK_Classes_Teachers_SupervisorId] FOREIGN KEY ([SupervisorId]) REFERENCES [Teachers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Students] (
        [Id] int NOT NULL IDENTITY,
        [BirthDate] date NOT NULL,
        [Gender] int NOT NULL,
        [Guardian] nvarchar(120) NOT NULL,
        [GuardianPhone] nvarchar(25) NOT NULL,
        [Address] nvarchar(250) NOT NULL,
        [ClassId] int NOT NULL,
        [EnrolledOn] date NOT NULL,
        [Photo] varbinary(max) NULL,
        [FirstName] nvarchar(60) NOT NULL,
        [LastName] nvarchar(60) NOT NULL,
        [Phone] nvarchar(25) NOT NULL,
        [Active] bit NOT NULL,
        CONSTRAINT [PK_Students] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Students_Dates] CHECK ([BirthDate] < [EnrolledOn]),
        CONSTRAINT [CK_Students_Gender] CHECK ([Gender] BETWEEN 0 AND 2),
        CONSTRAINT [FK_Students_Classes_ClassId] FOREIGN KEY ([ClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [TeachingAssignments] (
        [Id] int NOT NULL IDENTITY,
        [TeacherId] int NOT NULL,
        [ClassId] int NOT NULL,
        [SubjectId] int NOT NULL,
        CONSTRAINT [PK_TeachingAssignments] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_TeachingAssignments_Classes_ClassId] FOREIGN KEY ([ClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeachingAssignments_Subjects_SubjectId] FOREIGN KEY ([SubjectId]) REFERENCES [Subjects] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_TeachingAssignments_Teachers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [Teachers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [BookLoans] (
        [Id] int NOT NULL IDENTITY,
        [BookId] int NOT NULL,
        [StudentId] int NOT NULL,
        [BorrowedOn] date NOT NULL,
        [DueOn] date NOT NULL,
        [ReturnedOn] date NULL,
        CONSTRAINT [PK_BookLoans] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_BookLoans_Dates] CHECK ([DueOn] > [BorrowedOn] AND ([ReturnedOn] IS NULL OR [ReturnedOn] >= [BorrowedOn])),
        CONSTRAINT [FK_BookLoans_Books_BookId] FOREIGN KEY ([BookId]) REFERENCES [Books] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_BookLoans_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Users] (
        [Id] int NOT NULL IDENTITY,
        [Username] nvarchar(64) NOT NULL,
        [PasswordHash] nvarchar(200) NOT NULL,
        [Role] int NOT NULL,
        [Active] bit NOT NULL,
        [TeacherId] int NULL,
        [StudentId] int NULL,
        [SecurityVersion] int NOT NULL,
        CONSTRAINT [PK_Users] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Users_RoleLink] CHECK (([Role] = 0 AND [TeacherId] IS NULL AND [StudentId] IS NULL) OR ([Role] = 1 AND [TeacherId] IS NOT NULL AND [StudentId] IS NULL) OR ([Role] = 2 AND [StudentId] IS NOT NULL AND [TeacherId] IS NULL)),
        CONSTRAINT [FK_Users_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Users_Teachers_TeacherId] FOREIGN KEY ([TeacherId]) REFERENCES [Teachers] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Attendance] (
        [Id] int NOT NULL IDENTITY,
        [AssignmentId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Date] date NOT NULL,
        [Status] int NOT NULL,
        CONSTRAINT [PK_Attendance] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Attendance_Status] CHECK ([Status] BETWEEN 0 AND 3),
        CONSTRAINT [FK_Attendance_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Attendance_TeachingAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [TeachingAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Grades] (
        [Id] int NOT NULL IDENTITY,
        [AssignmentId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Date] date NOT NULL,
        [Type] int NOT NULL,
        [Score] int NOT NULL,
        CONSTRAINT [PK_Grades] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Grades_Score] CHECK ([Score] BETWEEN 0 AND 100),
        CONSTRAINT [CK_Grades_Type] CHECK ([Type] BETWEEN 0 AND 3),
        CONSTRAINT [FK_Grades_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Grades_TeachingAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [TeachingAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [Timetable] (
        [Id] int NOT NULL IDENTITY,
        [AssignmentId] int NOT NULL,
        [Day] int NOT NULL,
        [StartMinute] int NOT NULL,
        [Duration] int NOT NULL,
        [Classroom] nvarchar(40) NOT NULL,
        CONSTRAINT [PK_Timetable] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Timetable_Day] CHECK ([Day] BETWEEN 1 AND 5),
        CONSTRAINT [CK_Timetable_Time] CHECK ([StartMinute] >= 0 AND [Duration] BETWEEN 5 AND 240 AND [StartMinute] + [Duration] <= 1440),
        CONSTRAINT [FK_Timetable_TeachingAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [TeachingAssignments] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE TABLE [AuditLogs] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [UtcTime] datetime2 NOT NULL,
        [Action] nvarchar(40) NOT NULL,
        [Entity] nvarchar(40) NOT NULL,
        [TargetId] int NULL,
        CONSTRAINT [PK_AuditLogs] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_AuditLogs_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Announcements_Active_PublishedOn_Audience] ON [Announcements] ([Active], [PublishedOn], [Audience]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_ApplicationSettings_Key] ON [ApplicationSettings] ([Key]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Attendance_AssignmentId_Date] ON [Attendance] ([AssignmentId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Attendance_Date] ON [Attendance] ([Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Attendance_StudentId_AssignmentId_Date] ON [Attendance] ([StudentId], [AssignmentId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UserId] ON [AuditLogs] ([UserId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_AuditLogs_UtcTime] ON [AuditLogs] ([UtcTime]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_BookLoans_BookId] ON [BookLoans] ([BookId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_BookLoans_ReturnedOn_DueOn] ON [BookLoans] ([ReturnedOn], [DueOn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_BookLoans_StudentId_BookId] ON [BookLoans] ([StudentId], [BookId]) WHERE [ReturnedOn] IS NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Books_Isbn] ON [Books] ([Isbn]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Classes_Name_AcademicYear] ON [Classes] ([Name], [AcademicYear]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Classes_SupervisorId] ON [Classes] ([SupervisorId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Grades_AssignmentId_Date] ON [Grades] ([AssignmentId], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Grades_StudentId_AssignmentId_Date_Type] ON [Grades] ([StudentId], [AssignmentId], [Date], [Type]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Students_ClassId_Active] ON [Students] ([ClassId], [Active]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Students_LastName_FirstName] ON [Students] ([LastName], [FirstName]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Subjects_Code] ON [Subjects] ([Code]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Subjects_Name] ON [Subjects] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Teachers_Email] ON [Teachers] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_TeachingAssignments_ClassId_SubjectId] ON [TeachingAssignments] ([ClassId], [SubjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_TeachingAssignments_SubjectId] ON [TeachingAssignments] ([SubjectId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_TeachingAssignments_TeacherId] ON [TeachingAssignments] ([TeacherId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Timetable_AssignmentId] ON [Timetable] ([AssignmentId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE INDEX [IX_Timetable_Day_StartMinute] ON [Timetable] ([Day], [StartMinute]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Users_StudentId] ON [Users] ([StudentId]) WHERE [StudentId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    EXEC(N'CREATE UNIQUE INDEX [IX_Users_TeacherId] ON [Users] ([TeacherId]) WHERE [TeacherId] IS NOT NULL');
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Users_Username] ON [Users] ([Username]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20261204113039_InitialSchool'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20261204113039_InitialSchool', N'8.0.34');
END;

-- Compile upgrade batches after their dependencies, within the same guarded transaction.
EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    DROP INDEX [IX_Grades_StudentId_AssignmentId_Date_Type] ON [Grades];
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Teachers] ADD [EmployedOn] date NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Teachers] ADD [Specialization] nvarchar(120) NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Students] ADD [Notes] nvarchar(2000) NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Students] ADD [RegistrationNumber] nvarchar(30) NULL;
    EXEC(N''UPDATE [Students] SET [RegistrationNumber] = CONCAT(N''''V1-'''', [Id]) WHERE [RegistrationNumber] IS NULL'');
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Grades] ADD [CourseworkId] int NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Grades] ADD [Notes] nvarchar(500) NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Grades] ADD [RawScore] int NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Grades] ADD [Title] nvarchar(130) NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Books] ADD [Archived] bit NOT NULL DEFAULT CAST(0 AS bit);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Books] ADD [PublicationYear] int NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Attendance] ADD [Notes] nvarchar(500) NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Announcements] ADD [AuthorId] int NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Announcements] ADD [ClassId] int NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Announcements] ADD [ExpiresOn] date NULL;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE TABLE [Coursework] (
        [Id] int NOT NULL IDENTITY,
        [Kind] int NOT NULL,
        [AssignmentId] int NOT NULL,
        [Title] nvarchar(130) NOT NULL,
        [Description] nvarchar(2500) NOT NULL,
        [Date] date NOT NULL,
        [StartMinute] int NOT NULL,
        [Duration] int NOT NULL,
        [Classroom] nvarchar(40) NOT NULL,
        [Maximum] int NOT NULL,
        [Cancelled] bit NOT NULL,
        [FileName] nvarchar(150) NULL,
        [Document] varbinary(max) NULL,
        CONSTRAINT [PK_Coursework] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Work_Range] CHECK ([Maximum] BETWEEN 1 AND 1000 AND ([Kind] = 1 OR ([Kind] = 0 AND [StartMinute] >= 0 AND [Duration] BETWEEN 5 AND 240 AND [StartMinute] + [Duration] <= 1440))),
        CONSTRAINT [FK_Coursework_TeachingAssignments_AssignmentId] FOREIGN KEY ([AssignmentId]) REFERENCES [TeachingAssignments] ([Id]) ON DELETE NO ACTION
    );
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE TABLE [ReadReceipts] (
        [Id] int NOT NULL IDENTITY,
        [UserId] int NOT NULL,
        [Key] nvarchar(120) NOT NULL,
        [ReadUtc] datetime2 NOT NULL,
        CONSTRAINT [PK_ReadReceipts] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_ReadReceipts_Users_UserId] FOREIGN KEY ([UserId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION
    );
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE TABLE [SchoolEvents] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(130) NOT NULL,
        [Description] nvarchar(2500) NOT NULL,
        [Category] int NOT NULL,
        [Audience] int NOT NULL,
        [Start] date NOT NULL,
        [End] date NOT NULL,
        CONSTRAINT [PK_SchoolEvents] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_Event_Dates] CHECK ([Start] <= [End])
    );
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE TABLE [SchoolProfiles] (
        [Id] int NOT NULL IDENTITY,
        [Address] nvarchar(250) NOT NULL,
        [Contact] nvarchar(150) NOT NULL,
        [ReportHeader] nvarchar(200) NOT NULL,
        [Year] int NOT NULL,
        [Term] int NOT NULL,
        [Language] nvarchar(2) NOT NULL,
        [Dark] bit NOT NULL,
        [Logo] varbinary(max) NULL,
        [Satisfactory] int NOT NULL,
        [Good] int NOT NULL,
        [Excellent] int NOT NULL,
        CONSTRAINT [PK_SchoolProfiles] PRIMARY KEY ([Id]),
        CONSTRAINT [CK_School_Grades] CHECK ([Satisfactory] > 0 AND [Satisfactory] < [Good] AND [Good] < [Excellent] AND [Excellent] <= 100)
    );
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE TABLE [Completions] (
        [Id] int NOT NULL IDENTITY,
        [CourseworkId] int NOT NULL,
        [StudentId] int NOT NULL,
        [Date] date NOT NULL,
        CONSTRAINT [PK_Completions] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Completions_Coursework_CourseworkId] FOREIGN KEY ([CourseworkId]) REFERENCES [Coursework] ([Id]) ON DELETE NO ACTION,
        CONSTRAINT [FK_Completions_Students_StudentId] FOREIGN KEY ([StudentId]) REFERENCES [Students] ([Id]) ON DELETE NO ACTION
    );
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    EXEC(N''CREATE UNIQUE INDEX [IX_Students_RegistrationNumber] ON [Students] ([RegistrationNumber]) WHERE [RegistrationNumber] IS NOT NULL'');
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE INDEX [IX_Grades_CourseworkId] ON [Grades] ([CourseworkId]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    EXEC(N''CREATE UNIQUE INDEX [IX_Grades_StudentId_AssignmentId_Date_Type] ON [Grades] ([StudentId], [AssignmentId], [Date], [Type]) WHERE [CourseworkId] IS NULL'');
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    EXEC(N''CREATE UNIQUE INDEX [IX_Grades_StudentId_CourseworkId] ON [Grades] ([StudentId], [CourseworkId]) WHERE [CourseworkId] IS NOT NULL'');
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE INDEX [IX_Announcements_AuthorId] ON [Announcements] ([AuthorId]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE INDEX [IX_Announcements_ClassId] ON [Announcements] ([ClassId]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    EXEC(N''ALTER TABLE [Announcements] ADD CONSTRAINT [CK_Notice_Expiry] CHECK ([ExpiresOn] IS NULL OR [ExpiresOn] >= [PublishedOn])'');
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE INDEX [IX_Completions_CourseworkId] ON [Completions] ([CourseworkId]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE UNIQUE INDEX [IX_Completions_StudentId_CourseworkId] ON [Completions] ([StudentId], [CourseworkId]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE UNIQUE INDEX [IX_Coursework_AssignmentId_Kind_Date_Title] ON [Coursework] ([AssignmentId], [Kind], [Date], [Title]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE INDEX [IX_Coursework_Date_Cancelled] ON [Coursework] ([Date], [Cancelled]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE UNIQUE INDEX [IX_ReadReceipts_UserId_Key] ON [ReadReceipts] ([UserId], [Key]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    CREATE INDEX [IX_SchoolEvents_Start_End] ON [SchoolEvents] ([Start], [End]);
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Announcements] ADD CONSTRAINT [FK_Announcements_Classes_ClassId] FOREIGN KEY ([ClassId]) REFERENCES [Classes] ([Id]) ON DELETE NO ACTION;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Announcements] ADD CONSTRAINT [FK_Announcements_Users_AuthorId] FOREIGN KEY ([AuthorId]) REFERENCES [Users] ([Id]) ON DELETE NO ACTION;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    ALTER TABLE [Grades] ADD CONSTRAINT [FK_Grades_Coursework_CourseworkId] FOREIGN KEY ([CourseworkId]) REFERENCES [Coursework] ([Id]) ON DELETE NO ACTION;
END;';

EXEC sys.sp_executesql N'IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N''20261213181416_SchoolPlanning''
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N''20261213181416_SchoolPlanning'', N''8.0.34'');
END;';
COMMIT;
GO
