USE master;
GO

IF DB_ID(N'PhoneCalls') IS NOT NULL
BEGIN
    ALTER DATABASE PhoneCalls SET SINGLE_USER WITH ROLLBACK IMMEDIATE;
    DROP DATABASE PhoneCalls;
END
GO

CREATE DATABASE PhoneCalls;
GO

USE PhoneCalls;
GO

CREATE TABLE Cities
(
    CityId          INT IDENTITY(1,1) CONSTRAINT PK_Cities PRIMARY KEY,
    CityName        NVARCHAR(50)  NOT NULL CONSTRAINT UQ_Cities_Name UNIQUE,
    PhoneCode       VARCHAR(6)    NOT NULL CONSTRAINT UQ_Cities_Code UNIQUE,
    TariffPerMinute DECIMAL(6,2)  NOT NULL CONSTRAINT CK_Cities_Tariff CHECK (TariffPerMinute > 0)
);

CREATE TABLE Subscribers
(
    SubscriberId INT IDENTITY(1,1) CONSTRAINT PK_Subscribers PRIMARY KEY,
    LastName     NVARCHAR(50)  NOT NULL,
    FirstName    NVARCHAR(50)  NOT NULL,
    MiddleName   NVARCHAR(50)  NULL,
    PhoneNumber  VARCHAR(20)   NOT NULL CONSTRAINT UQ_Subscribers_Phone UNIQUE,
    Street       NVARCHAR(100) NOT NULL,
    House        NVARCHAR(10)  NOT NULL,
    Apartment    NVARCHAR(10)  NULL
);

CREATE TABLE Calls
(
    CallId       INT IDENTITY(1,1) CONSTRAINT PK_Calls PRIMARY KEY,
    SubscriberId INT          NOT NULL CONSTRAINT FK_Calls_Subscribers REFERENCES Subscribers(SubscriberId),
    CityId       INT          NOT NULL CONSTRAINT FK_Calls_Cities      REFERENCES Cities(CityId),
    CallDate     DATETIME2(0) NOT NULL,
    DurationMin  INT          NOT NULL CONSTRAINT CK_Calls_Duration CHECK (DurationMin > 0)
);

CREATE INDEX IX_Calls_Subscriber ON Calls(SubscriberId);
CREATE INDEX IX_Calls_City       ON Calls(CityId);
GO

CREATE VIEW vCallDetails
AS
SELECT  c.CallId,
        c.CallDate,
        s.SubscriberId,
        s.LastName + N' ' + s.FirstName + ISNULL(N' ' + s.MiddleName, N'') AS Subscriber,
        s.PhoneNumber,
        ci.CityId,
        ci.CityName,
        ci.PhoneCode,
        c.DurationMin,
        ci.TariffPerMinute,
        CAST(c.DurationMin * ci.TariffPerMinute AS DECIMAL(10,2)) AS Cost
FROM    Calls c
JOIN    Subscribers s  ON s.SubscriberId = c.SubscriberId
JOIN    Cities      ci ON ci.CityId      = c.CityId;
GO

INSERT INTO Cities (CityName, PhoneCode, TariffPerMinute) VALUES
(N'Київ',   '044', 1.20),
(N'Львів',  '032', 1.50),
(N'Одеса',  '048', 1.40),
(N'Харків', '057', 1.30),
(N'Дніпро', '056', 1.35);

INSERT INTO Subscribers (LastName, FirstName, MiddleName, PhoneNumber, Street, House, Apartment) VALUES
(N'Шевченко',  N'Олександр', N'Петрович',     '41-23-45', N'вул. Київська',          N'12',  N'5'),
(N'Коваленко', N'Марія',     N'Іванівна',     '42-56-78', N'вул. Велика Бердичівська', N'7',   N'14'),
(N'Бондаренко',N'Андрій',    N'Миколайович',  '43-11-22', N'просп. Миру',            N'45',  N'101'),
(N'Ткаченко',  N'Олена',     N'Василівна',    '44-98-76', N'вул. Пушкінська',        N'3',   NULL),
(N'Кравченко', N'Дмитро',    N'Сергійович',   '45-34-12', N'вул. Чуднівська',        N'88',  N'23'),
(N'Олійник',   N'Наталія',   N'Олегівна',     '46-77-01', N'вул. Хлібна',            N'19',  N'2'),
(N'Мельник',   N'Ігор',      N'Володимирович','47-65-43', N'вул. Перемоги',          N'60',  N'47'),
(N'Лисенко',   N'Світлана',  N'Андріївна',    '48-20-30', N'вул. Шевченка',          N'101', NULL),
(N'Савченко',  N'Віктор',    N'Юрійович',     '49-55-66', N'вул. Михайлівська',      N'5',   N'9'),
(N'Руденко',   N'Ірина',     N'Богданівна',   '40-12-89', N'майдан Корольова',       N'2',   N'31');

INSERT INTO Calls (SubscriberId, CityId, CallDate, DurationMin) VALUES
(1, 1, '2026-11-02 09:15', 12),
(1, 2, '2026-11-05 18:40',  7),
(1, 3, '2026-11-20 12:05',  3),
(2, 3, '2026-11-03 10:00', 15),
(2, 4, '2026-11-11 21:30',  4),
(3, 1, '2026-11-04 08:45',  9),
(3, 5, '2026-11-08 16:20', 22),
(3, 2, '2026-11-25 19:10',  6),
(4, 2, '2026-11-06 11:11',  5),
(4, 4, '2026-11-14 14:50', 11),
(5, 5, '2026-11-07 20:05',  8),
(5, 1, '2026-11-18 13:35', 14),
(6, 1, '2026-11-09 17:00', 10),
(7, 3, '2026-11-12 09:30',  2),
(8, 4, '2026-11-15 15:45', 18),
(9, 5, '2026-11-21 10:25',  6);

GO
