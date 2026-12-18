/*
  Health Care and History
  SQL Server schema
  Target: SQL Server 2019+
  Notes:
  - PasswordHash must contain an ASP.NET Core Identity/PBKDF2/Argon2 hash, NEVER a plain password.
  - NationalIdCipher is encrypted by the application (e.g. AES-GCM).
  - NationalIdLookupHash is HMAC-SHA-256 of the normalized national ID, using an application-held secret.
  - Lab files must be encrypted by the application before being written to private file/object storage.
  - Enforce role permissions and patient ownership in ASP.NET Core authorization/services.
*/

IF DB_ID(N'HealthCareHistory') IS NULL
    CREATE DATABASE HealthCareHistory;
GO
USE HealthCareHistory;
GO

/* 1. Roles */
CREATE TABLE dbo.Roles
(
    RoleId       TINYINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Roles PRIMARY KEY,
    RoleCode     VARCHAR(30) NOT NULL CONSTRAINT UQ_Roles_RoleCode UNIQUE,
    NameEn       NVARCHAR(60) NOT NULL,
    NameAr       NVARCHAR(60) NOT NULL
);
GO

INSERT INTO dbo.Roles (RoleCode, NameEn, NameAr)
VALUES
 ('PATIENT', N'Patient', N'مريض'),
 ('DOCTOR', N'Medical Doctor', N'دكتور بشري'),
 ('PHARMACIST', N'Pharmacist', N'صيدلي'),
 ('NURSE', N'Nurse / Paramedic', N'ممرض / مسعف'),
 ('LAB_SPECIALIST', N'Lab & Radiology Specialist', N'دكتور تحاليل وأشعة');
GO

/* 2. All accounts */
CREATE TABLE dbo.Users
(
    UserId                 BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Users PRIMARY KEY,
    RoleId                 TINYINT NOT NULL,
    NationalIdCipher       VARBINARY(512) NOT NULL,
    NationalIdLookupHash   BINARY(32) NOT NULL,
    FullName               NVARCHAR(150) NOT NULL,
    Address                NVARCHAR(500) NULL,
    PhoneCipher            VARBINARY(512) NOT NULL,
    PhoneLookupHash        BINARY(32) NULL,
    PasswordHash           NVARCHAR(500) NOT NULL,
    IsPhoneVerified        BIT NOT NULL CONSTRAINT DF_Users_IsPhoneVerified DEFAULT (0),
    IsActive               BIT NOT NULL CONSTRAINT DF_Users_IsActive DEFAULT (0),
    MustChangePassword     BIT NOT NULL CONSTRAINT DF_Users_MustChangePassword DEFAULT (0),
    PreferredLanguage      VARCHAR(5) NOT NULL CONSTRAINT DF_Users_Language DEFAULT ('ar'),
    CreatedAt              DATETIME2(0) NOT NULL CONSTRAINT DF_Users_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt              DATETIME2(0) NULL,
    RowVersion             ROWVERSION NOT NULL,
    CONSTRAINT FK_Users_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT CK_Users_Language CHECK (PreferredLanguage IN ('ar','en'))
);
GO

CREATE UNIQUE INDEX UX_Users_NationalIdLookupHash
    ON dbo.Users(NationalIdLookupHash);
CREATE INDEX IX_Users_Role_Active ON dbo.Users(RoleId, IsActive);
GO

/* 3. Licensed professionals registry used for automatic registration validation */
CREATE TABLE dbo.LicensedProfessionals
(
    LicensedProfessionalId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LicensedProfessionals PRIMARY KEY,
    NationalIdLookupHash   BINARY(32) NOT NULL,
    LicenseNumber          NVARCHAR(80) NOT NULL,
    RoleId                 TINYINT NOT NULL,
    FullName               NVARCHAR(150) NULL,
    IsValid                BIT NOT NULL CONSTRAINT DF_Licensed_IsValid DEFAULT (1),
    ValidFrom              DATE NULL,
    ValidTo                DATE NULL,
    SourceName             NVARCHAR(150) NULL,
    CreatedAt              DATETIME2(0) NOT NULL CONSTRAINT DF_Licensed_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_Licensed_Roles FOREIGN KEY (RoleId) REFERENCES dbo.Roles(RoleId),
    CONSTRAINT UQ_Licensed_License UNIQUE (LicenseNumber),
    CONSTRAINT CK_Licensed_Role CHECK (RoleId <> 1)
);
GO
CREATE INDEX IX_Licensed_NationalId ON dbo.LicensedProfessionals(NationalIdLookupHash, IsValid);
GO

/* 4. Phone verification codes (registration / phone change) */
CREATE TABLE dbo.PhoneVerification
(
    PhoneVerificationId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PhoneVerification PRIMARY KEY,
    UserId              BIGINT NULL,
    PhoneLookupHash     BINARY(32) NOT NULL,
    CodeHash            BINARY(32) NOT NULL,
    Purpose             VARCHAR(25) NOT NULL,
    ExpiresAt           DATETIME2(0) NOT NULL,
    ConsumedAt          DATETIME2(0) NULL,
    AttemptCount        TINYINT NOT NULL CONSTRAINT DF_PhoneVerification_Attempts DEFAULT (0),
    CreatedAt           DATETIME2(0) NOT NULL CONSTRAINT DF_PhoneVerification_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_PhoneVerification_Users FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_PhoneVerification_Purpose CHECK (Purpose IN ('REGISTRATION','PHONE_CHANGE'))
);
GO
CREATE INDEX IX_PhoneVerification_Lookup ON dbo.PhoneVerification(PhoneLookupHash, Purpose, ExpiresAt);
GO

/* 5. Patient medical summary: only a medical doctor may write these fields */
CREATE TABLE dbo.MedicalInfo
(
    PatientId          BIGINT NOT NULL CONSTRAINT PK_MedicalInfo PRIMARY KEY,
    BloodType          VARCHAR(3) NULL,
    ChronicDiseases    NVARCHAR(MAX) NULL,
    LastUpdatedBy      BIGINT NULL,
    LastUpdatedAt      DATETIME2(0) NULL,
    RowVersion         ROWVERSION NOT NULL,
    CONSTRAINT FK_MedicalInfo_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_MedicalInfo_UpdatedBy FOREIGN KEY (LastUpdatedBy) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_MedicalInfo_BloodType CHECK
      (BloodType IS NULL OR BloodType IN ('A+','A-','B+','B-','AB+','AB-','O+','O-'))
);
GO

/* 6. Illnesses and diagnoses */
CREATE TABLE dbo.IllnessRecords
(
    IllnessRecordId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_IllnessRecords PRIMARY KEY,
    PatientId       BIGINT NOT NULL,
    Diagnosis       NVARCHAR(500) NOT NULL,
    Details         NVARCHAR(MAX) NULL,
    DiagnosedAt     DATETIME2(0) NOT NULL CONSTRAINT DF_Illness_DiagnosedAt DEFAULT (SYSUTCDATETIME()),
    RecordedBy      BIGINT NOT NULL,
    IsActive        BIT NOT NULL CONSTRAINT DF_Illness_IsActive DEFAULT (1),
    CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Illness_CreatedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt       DATETIME2(0) NULL,
    RowVersion      ROWVERSION NOT NULL,
    CONSTRAINT FK_Illness_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Illness_Recorder FOREIGN KEY (RecordedBy) REFERENCES dbo.Users(UserId)
);
GO
CREATE INDEX IX_Illness_Patient_Date ON dbo.IllnessRecords(PatientId, DiagnosedAt DESC);
GO

/* 7. Prescribed medications (doctor's prescription) */
CREATE TABLE dbo.Medications
(
    MedicationId       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Medications PRIMARY KEY,
    PatientId          BIGINT NOT NULL,
    MedicationName     NVARCHAR(200) NOT NULL,
    Dosage             NVARCHAR(100) NULL,
    Frequency          NVARCHAR(150) NULL,
    Instructions       NVARCHAR(1000) NULL,
    StartDate          DATE NULL,
    EndDate            DATE NULL,
    PrescribedBy       BIGINT NOT NULL,
    PrescribedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_Medications_PrescribedAt DEFAULT (SYSUTCDATETIME()),
    IsActive           BIT NOT NULL CONSTRAINT DF_Medications_IsActive DEFAULT (1),
    UpdatedAt          DATETIME2(0) NULL,
    RowVersion         ROWVERSION NOT NULL,
    CONSTRAINT FK_Medications_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Medications_Prescriber FOREIGN KEY (PrescribedBy) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_Medications_Dates CHECK (EndDate IS NULL OR StartDate IS NULL OR EndDate >= StartDate)
);
GO
CREATE INDEX IX_Medications_Patient_Active ON dbo.Medications(PatientId, IsActive);
GO

/* 8. Medication dispensing / administration records.
   ActorRole is recorded for reporting; actual role authorization is enforced by the application. */
CREATE TABLE dbo.MedicationGiven
(
    MedicationGivenId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_MedicationGiven PRIMARY KEY,
    PatientId         BIGINT NOT NULL,
    MedicationId      BIGINT NULL,
    MedicationName    NVARCHAR(200) NOT NULL,
    DoseGiven         NVARCHAR(100) NULL,
    GivenAt           DATETIME2(0) NOT NULL,
    GivenBy           BIGINT NOT NULL,
    Notes             NVARCHAR(1000) NULL,
    CreatedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_MedicationGiven_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_MedicationGiven_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_MedicationGiven_Medication FOREIGN KEY (MedicationId) REFERENCES dbo.Medications(MedicationId),
    CONSTRAINT FK_MedicationGiven_User FOREIGN KEY (GivenBy) REFERENCES dbo.Users(UserId)
);
GO
CREATE INDEX IX_MedicationGiven_Patient_Date ON dbo.MedicationGiven(PatientId, GivenAt DESC);
GO

/* 9. Lab tests, radiology and attached encrypted files.
   Store encrypted file bytes outside the database in private storage; keep only metadata/path here. */
CREATE TABLE dbo.LabResults
(
    LabResultId       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_LabResults PRIMARY KEY,
    PatientId         BIGINT NOT NULL,
    ResultType        VARCHAR(20) NOT NULL,
    TestName          NVARCHAR(200) NOT NULL,
    ResultSummary     NVARCHAR(MAX) NULL,
    FileStorageKey    NVARCHAR(500) NULL,
    OriginalFileName  NVARCHAR(255) NULL,
    ContentType       NVARCHAR(100) NULL,
    FileSha256        BINARY(32) NULL,
    UploadedBy        BIGINT NOT NULL,
    UploadedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_LabResults_UploadedAt DEFAULT (SYSUTCDATETIME()),
    UpdatedAt         DATETIME2(0) NULL,
    IsDeleted         BIT NOT NULL CONSTRAINT DF_LabResults_IsDeleted DEFAULT (0),
    RowVersion        ROWVERSION NOT NULL,
    CONSTRAINT FK_LabResults_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_LabResults_Uploader FOREIGN KEY (UploadedBy) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_LabResults_Type CHECK (ResultType IN ('LAB','RADIOLOGY','OTHER'))
);
GO
CREATE INDEX IX_LabResults_Patient_Date ON dbo.LabResults(PatientId, UploadedAt DESC);
GO

/* 10. Patient QR access token.
   First successful scan starts a 3-minute token validity window.
   A separate access session can remain open until the specialist closes it. */
CREATE TABLE dbo.AccessCodes
(
    AccessCodeId      BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AccessCodes PRIMARY KEY,
    PatientId         BIGINT NOT NULL,
    TokenHash         BINARY(32) NOT NULL,
    IsActive          BIT NOT NULL CONSTRAINT DF_AccessCodes_IsActive DEFAULT (1),
    ActivatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_AccessCodes_ActivatedAt DEFAULT (SYSUTCDATETIME()),
    FirstUsedAt       DATETIME2(0) NULL,
    ExpiresAt         DATETIME2(0) NULL,
    DeactivatedAt     DATETIME2(0) NULL,
    CreatedAt         DATETIME2(0) NOT NULL CONSTRAINT DF_AccessCodes_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_AccessCodes_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_AccessCodes_TokenHash UNIQUE (TokenHash)
);
GO
CREATE UNIQUE INDEX UX_AccessCodes_OneActivePerPatient
    ON dbo.AccessCodes(PatientId) WHERE IsActive = 1;
GO

/* 11. Specialist session opened after a valid QR scan.
   Session ends only when specialist closes it or server-side security policy ends it. */
CREATE TABLE dbo.PatientAccessSessions
(
    AccessSessionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PatientAccessSessions PRIMARY KEY,
    PatientId       BIGINT NOT NULL,
    SpecialistId    BIGINT NOT NULL,
    AccessCodeId    BIGINT NOT NULL,
    OpenedAt        DATETIME2(0) NOT NULL CONSTRAINT DF_AccessSessions_OpenedAt DEFAULT (SYSUTCDATETIME()),
    ClosedAt        DATETIME2(0) NULL,
    CloseReason     VARCHAR(20) NULL,
    CONSTRAINT FK_AccessSessions_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_AccessSessions_Specialist FOREIGN KEY (SpecialistId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_AccessSessions_Code FOREIGN KEY (AccessCodeId) REFERENCES dbo.AccessCodes(AccessCodeId),
    CONSTRAINT CK_AccessSessions_CloseReason CHECK (CloseReason IS NULL OR CloseReason IN ('USER_CLOSED','TIMEOUT','REVOKED'))
);
GO
CREATE INDEX IX_AccessSessions_Patient_Open ON dbo.PatientAccessSessions(PatientId, ClosedAt);
GO

/* 12. Emergency access session: nurse/paramedic only, enforced in application authorization */
CREATE TABLE dbo.EmergencyAccessSessions
(
    EmergencySessionId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_EmergencyAccessSessions PRIMARY KEY,
    PatientId          BIGINT NOT NULL,
    NurseId            BIGINT NOT NULL,
    StartedAt          DATETIME2(0) NOT NULL CONSTRAINT DF_Emergency_StartedAt DEFAULT (SYSUTCDATETIME()),
    EndedAt            DATETIME2(0) NULL,
    Reason             NVARCHAR(500) NULL,
    CONSTRAINT FK_Emergency_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Emergency_Nurse FOREIGN KEY (NurseId) REFERENCES dbo.Users(UserId)
);
GO
CREATE INDEX IX_Emergency_Patient_Date ON dbo.EmergencyAccessSessions(PatientId, StartedAt DESC);
GO

/* 13. Password reset: one-time temporary token, 15-minute expiry */
CREATE TABLE dbo.PasswordResets
(
    PasswordResetId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_PasswordResets PRIMARY KEY,
    UserId          BIGINT NOT NULL,
    TokenHash       BINARY(32) NOT NULL,
    ExpiresAt       DATETIME2(0) NOT NULL,
    UsedAt          DATETIME2(0) NULL,
    CreatedAt       DATETIME2(0) NOT NULL CONSTRAINT DF_PasswordResets_CreatedAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_PasswordResets_User FOREIGN KEY (UserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT UQ_PasswordResets_TokenHash UNIQUE (TokenHash)
);
GO
CREATE INDEX IX_PasswordResets_User_Expiry ON dbo.PasswordResets(UserId, ExpiresAt DESC);
GO

/* 14. Patient notifications */
CREATE TABLE dbo.Notifications
(
    NotificationId BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_Notifications PRIMARY KEY,
    PatientId      BIGINT NOT NULL,
    TitleAr        NVARCHAR(200) NOT NULL,
    TitleEn        NVARCHAR(200) NOT NULL,
    MessageAr      NVARCHAR(1000) NOT NULL,
    MessageEn      NVARCHAR(1000) NOT NULL,
    NotificationType VARCHAR(30) NOT NULL,
    RelatedUserId  BIGINT NULL,
    CreatedAt      DATETIME2(0) NOT NULL CONSTRAINT DF_Notifications_CreatedAt DEFAULT (SYSUTCDATETIME()),
    ReadAt         DATETIME2(0) NULL,
    CONSTRAINT FK_Notifications_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_Notifications_RelatedUser FOREIGN KEY (RelatedUserId) REFERENCES dbo.Users(UserId)
);
GO
CREATE INDEX IX_Notifications_Patient_Unread ON dbo.Notifications(PatientId, ReadAt, CreatedAt DESC);
GO

/* 15. Audit log: application writes an entry for every login, emergency access and medical change.
   Do not rely on client-provided actor IDs; derive the actor from the authenticated server-side identity. */
CREATE TABLE dbo.AuditLog
(
    AuditLogId       BIGINT IDENTITY(1,1) NOT NULL CONSTRAINT PK_AuditLog PRIMARY KEY,
    ActorUserId      BIGINT NULL,
    PatientId        BIGINT NULL,
    ActionType       VARCHAR(40) NOT NULL,
    EntityName       SYSNAME NULL,
    EntityId         NVARCHAR(100) NULL,
    OldValuesJson    NVARCHAR(MAX) NULL,
    NewValuesJson    NVARCHAR(MAX) NULL,
    IpAddress        VARCHAR(45) NULL,
    UserAgent        NVARCHAR(500) NULL,
    OccurredAt       DATETIME2(0) NOT NULL CONSTRAINT DF_AuditLog_OccurredAt DEFAULT (SYSUTCDATETIME()),
    CONSTRAINT FK_AuditLog_Actor FOREIGN KEY (ActorUserId) REFERENCES dbo.Users(UserId),
    CONSTRAINT FK_AuditLog_Patient FOREIGN KEY (PatientId) REFERENCES dbo.Users(UserId),
    CONSTRAINT CK_AuditLog_Action CHECK
      (ActionType IN ('LOGIN_SUCCESS','LOGIN_FAILED','LOGOUT','QR_ACCESS','QR_REVOKED',
                      'EMERGENCY_ACCESS','CREATE','UPDATE','DELETE','PASSWORD_RESET',
                      'PHONE_CHANGE','FILE_UPLOAD','FILE_UPDATE'))
);
GO
CREATE INDEX IX_AuditLog_Patient_Date ON dbo.AuditLog(PatientId, OccurredAt DESC);
CREATE INDEX IX_AuditLog_Actor_Date ON dbo.AuditLog(ActorUserId, OccurredAt DESC);
GO

/* Helpful view: active medication prescriptions */
CREATE VIEW dbo.vw_ActiveMedications
AS
    SELECT MedicationId, PatientId, MedicationName, Dosage, Frequency,
           Instructions, StartDate, EndDate, PrescribedBy, PrescribedAt
    FROM dbo.Medications
    WHERE IsActive = 1
      AND (StartDate IS NULL OR StartDate <= CONVERT(date, SYSUTCDATETIME()))
      AND (EndDate IS NULL OR EndDate >= CONVERT(date, SYSUTCDATETIME()));
GO

/* Helpful view: patient-facing notifications */
CREATE VIEW dbo.vw_UnreadNotifications
AS
    SELECT NotificationId, PatientId, TitleAr, TitleEn, MessageAr, MessageEn,
           NotificationType, CreatedAt
    FROM dbo.Notifications
    WHERE ReadAt IS NULL;
GO

/*
  IMPORTANT APPLICATION RULES TO IMPLEMENT:
  1. Only PATIENT accounts may be created through patient self-registration.
  2. A specialist registration must match LicensedProfessionals by NationalIdLookupHash,
     LicenseNumber and RoleId, then complete phone OTP verification before activation.
  3. Only DOCTOR may insert/update MedicalInfo, IllnessRecords and Medications.
  4. PHARMACIST and NURSE may create MedicationGiven records according to the project rules.
  5. Only LAB_SPECIALIST may create/update LabResults.
  6. Patient accounts can read their own medical records but cannot modify medical data.
  7. Emergency flow must authenticate the user first, then verify RoleCode='NURSE';
     return the same generic response before authentication whether a national ID exists or not.
  8. On first QR scan, atomically set FirstUsedAt and ExpiresAt=UTC now + 3 minutes.
     Reject further scans after expiry; deactivate the code and require patient reactivation.
     The resulting PatientAccessSession remains open until explicitly closed.
  9. Password reset token is random, stored as a hash, single-use, expires in 15 minutes.
 10. Record every security-sensitive action and every medical change in AuditLog.
*/
GO
