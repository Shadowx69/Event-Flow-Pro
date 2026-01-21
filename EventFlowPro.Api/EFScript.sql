IF DB_ID(N'EventFlowProDb') IS NULL
BEGIN
    CREATE DATABASE [EventFlowProDb];
END;
GO

USE [EventFlowProDb];
GO

IF OBJECT_ID(N'[__EFMigrationsHistory]') IS NULL
BEGIN
    CREATE TABLE [__EFMigrationsHistory] (
        [MigrationId] nvarchar(150) NOT NULL,
        [ProductVersion] nvarchar(32) NOT NULL,
        CONSTRAINT [PK___EFMigrationsHistory] PRIMARY KEY ([MigrationId])
    );
END;
GO

BEGIN TRANSACTION;
IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [ActivityLogs] (
        [Id] int NOT NULL IDENTITY,
        [Type] nvarchar(max) NOT NULL,
        [Message] nvarchar(max) NOT NULL,
        [CreatedAt] datetime2 NOT NULL,
        [EventId] int NULL,
        [AttendeeId] int NULL,
        CONSTRAINT [PK_ActivityLogs] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [Admins] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [Email] nvarchar(450) NOT NULL,
        [Password] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Admins] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [Attendees] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(max) NOT NULL,
        [Email] nvarchar(450) NOT NULL,
        [Phone] nvarchar(max) NULL,
        [Company] nvarchar(max) NULL,
        CONSTRAINT [PK_Attendees] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [Categories] (
        [Id] int NOT NULL IDENTITY,
        [Name] nvarchar(450) NOT NULL,
        CONSTRAINT [PK_Categories] PRIMARY KEY ([Id])
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [Events] (
        [Id] int NOT NULL IDENTITY,
        [Title] nvarchar(450) NOT NULL,
        [Description] nvarchar(max) NULL,
        [Date] datetime2 NOT NULL,
        [Location] nvarchar(max) NOT NULL,
        [IsActive] bit NOT NULL,
        [CategoryId] int NOT NULL,
        CONSTRAINT [PK_Events] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_Events_Categories_CategoryId] FOREIGN KEY ([CategoryId]) REFERENCES [Categories] ([Id]) ON DELETE NO ACTION
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [Registrations] (
        [EventId] int NOT NULL,
        [AttendeeId] int NOT NULL,
        [RegisteredAt] datetime2 NOT NULL,
        [QrCodeValue] nvarchar(max) NOT NULL,
        CONSTRAINT [PK_Registrations] PRIMARY KEY ([EventId], [AttendeeId]),
        CONSTRAINT [FK_Registrations_Attendees_AttendeeId] FOREIGN KEY ([AttendeeId]) REFERENCES [Attendees] ([Id]) ON DELETE CASCADE,
        CONSTRAINT [FK_Registrations_Events_EventId] FOREIGN KEY ([EventId]) REFERENCES [Events] ([Id]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE TABLE [CheckIns] (
        [Id] int NOT NULL IDENTITY,
        [EventId] int NOT NULL,
        [AttendeeId] int NOT NULL,
        [CheckInTime] datetime2 NOT NULL,
        CONSTRAINT [PK_CheckIns] PRIMARY KEY ([Id]),
        CONSTRAINT [FK_CheckIns_Registrations_EventId_AttendeeId] FOREIGN KEY ([EventId], [AttendeeId]) REFERENCES [Registrations] ([EventId], [AttendeeId]) ON DELETE CASCADE
    );
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Email', N'Name', N'Password') AND [object_id] = OBJECT_ID(N'[Admins]'))
        SET IDENTITY_INSERT [Admins] ON;
    EXEC(N'INSERT INTO [Admins] ([Id], [Email], [Name], [Password])
    VALUES (1, N''admin@eventflow.pro'', N''System Admin'', N''admin123'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Email', N'Name', N'Password') AND [object_id] = OBJECT_ID(N'[Admins]'))
        SET IDENTITY_INSERT [Admins] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Categories]'))
        SET IDENTITY_INSERT [Categories] ON;
    EXEC(N'INSERT INTO [Categories] ([Id], [Name])
    VALUES (1, N''Conference''), 
    (2, N''Workshop''), 
    (3, N''Seminar''), 
    (4, N''Networking''), 
    (5, N''Training''), 
    (6, N''Social Event''), 
    (7, N''Product Launch'')');
    IF EXISTS (SELECT * FROM [sys].[identity_columns] WHERE [name] IN (N'Id', N'Name') AND [object_id] = OBJECT_ID(N'[Categories]'))
        SET IDENTITY_INSERT [Categories] OFF;
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Admins_Email] ON [Admins] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Attendees_Email] ON [Attendees] ([Email]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Categories_Name] ON [Categories] ([Name]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_CheckIns_EventId_AttendeeId] ON [CheckIns] ([EventId], [AttendeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_CategoryId] ON [Events] ([CategoryId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Events_Title_Date] ON [Events] ([Title], [Date]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE INDEX [IX_Registrations_AttendeeId] ON [Registrations] ([AttendeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    CREATE UNIQUE INDEX [IX_Registrations_EventId_AttendeeId] ON [Registrations] ([EventId], [AttendeeId]);
END;

IF NOT EXISTS (
    SELECT * FROM [__EFMigrationsHistory]
    WHERE [MigrationId] = N'20251019064759_InitialCreate'
)
BEGIN
    INSERT INTO [__EFMigrationsHistory] ([MigrationId], [ProductVersion])
    VALUES (N'20251019064759_InitialCreate', N'9.0.10');
END;

COMMIT;
GO

--SAMPLE DATA
INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'Cloud Native Summit', N'Conference on cloud-native tech.', DATEADD(DAY, 3, GETDATE()), N'Grand Hall', 1, c.Id FROM Categories c WHERE c.Name = N'Conference' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'Cloud Native Summit');

INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'ASP.NET Core API Workshop', N'Hands-on REST API building.', DATEADD(DAY, 4, GETDATE()), N'Lab 1', 1, c.Id FROM Categories c WHERE c.Name = N'Workshop' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'ASP.NET Core API Workshop');

INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'SQL Performance Tuning', N'Indexes and execution plans.', DATEADD(DAY, 5, GETDATE()), N'Room 201', 1, c.Id FROM Categories c WHERE c.Name = N'Seminar' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'SQL Performance Tuning');

INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'Penetration Testing (Networking)', N'Offensive security in networks.', DATEADD(DAY, 7, GETDATE()), N'Lab A', 1, c.Id FROM Categories c WHERE c.Name = N'Networking' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'Penetration Testing (Networking)');

INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'Full-Stack .NET Bootcamp', N'End-to-end web development.', DATEADD(DAY, 6, GETDATE()), N'Training Room A', 1, c.Id FROM Categories c WHERE c.Name = N'Training' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'Full-Stack .NET Bootcamp');

INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'Tech Community Meetup', N'Casual networking night.', DATEADD(DAY, 8, GETDATE()), N'Cafe Terrace', 1, c.Id FROM Categories c WHERE c.Name = N'Social Event' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'Tech Community Meetup');

INSERT INTO Events (Title, Description, [Date], [Location], IsActive, CategoryId) SELECT N'EventFlow Pro Launch', N'Introducing EventFlow Pro.', DATEADD(DAY, 9, GETDATE()), N'Main Stage', 1, c.Id FROM Categories c WHERE c.Name = N'Product Launch' AND NOT EXISTS (SELECT 1 FROM Events x WHERE x.CategoryId=c.Id AND x.Title=N'EventFlow Pro Launch');

USE [EventFlowProDb]; SELECT e.*, c.Name AS CategoryName FROM dbo.Events e JOIN dbo.Categories c ON c.Id = e.CategoryId ORDER BY e.[Date];


