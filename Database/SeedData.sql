/*
  Health Care and History - repeatable development seed data
  DEVELOPMENT ONLY. All people, identifiers and phone numbers are fictional.

  SECURITY LIMITATIONS:
  - SHA2_256 below is a deterministic demo lookup value ONLY. It is NOT the
    production HMAC-SHA-256 scheme described in README.md.
  - NationalIdCipher and PhoneCipher are dummy byte values, NOT encryption.
  - PasswordHash is intentionally unusable. These accounts CANNOT log in.
  - Replace all three values using the application's real security services
    before attempting authentication tests. Never use these records in production.
*/

USE HealthCareHistory;
GO
SET NOCOUNT ON;
SET XACT_ABORT ON;
GO

BEGIN TRY
    BEGIN TRANSACTION;

    DECLARE @PatientRole TINYINT = (SELECT RoleId FROM dbo.Roles WHERE RoleCode = 'PATIENT');
    DECLARE @DoctorRole TINYINT = (SELECT RoleId FROM dbo.Roles WHERE RoleCode = 'DOCTOR');
    DECLARE @PharmacistRole TINYINT = (SELECT RoleId FROM dbo.Roles WHERE RoleCode = 'PHARMACIST');
    DECLARE @NurseRole TINYINT = (SELECT RoleId FROM dbo.Roles WHERE RoleCode = 'NURSE');
    DECLARE @LabRole TINYINT = (SELECT RoleId FROM dbo.Roles WHERE RoleCode = 'LAB_SPECIALIST');

    IF @PatientRole IS NULL OR @DoctorRole IS NULL OR @PharmacistRole IS NULL
       OR @NurseRole IS NULL OR @LabRole IS NULL
        THROW 51000, 'Required roles are missing. Run Database.sql first.', 1;

    /* Registry rows: match by unique license number, so reruns do not duplicate them. */
    IF NOT EXISTS (SELECT 1 FROM dbo.LicensedProfessionals WHERE LicenseNumber = N'DEV-DOC-0001')
        INSERT dbo.LicensedProfessionals
            (NationalIdLookupHash, LicenseNumber, RoleId, FullName, IsValid, ValidFrom, ValidTo, SourceName)
        VALUES
            (HASHBYTES('SHA2_256', N'29901011234561'), N'DEV-DOC-0001', @DoctorRole,
             N'أحمد محمد - بيانات تجريبية', 1, '2025-01-01', '2030-12-31', N'DEV TEST REGISTRY');

    IF NOT EXISTS (SELECT 1 FROM dbo.LicensedProfessionals WHERE LicenseNumber = N'DEV-PHA-0001')
        INSERT dbo.LicensedProfessionals
            (NationalIdLookupHash, LicenseNumber, RoleId, FullName, IsValid, ValidFrom, ValidTo, SourceName)
        VALUES
            (HASHBYTES('SHA2_256', N'29802021234562'), N'DEV-PHA-0001', @PharmacistRole,
             N'منى علي - بيانات تجريبية', 1, '2025-01-01', '2030-12-31', N'DEV TEST REGISTRY');

    IF NOT EXISTS (SELECT 1 FROM dbo.LicensedProfessionals WHERE LicenseNumber = N'DEV-NUR-0001')
        INSERT dbo.LicensedProfessionals
            (NationalIdLookupHash, LicenseNumber, RoleId, FullName, IsValid, ValidFrom, ValidTo, SourceName)
        VALUES
            (HASHBYTES('SHA2_256', N'29703031234563'), N'DEV-NUR-0001', @NurseRole,
             N'محمود حسن - بيانات تجريبية', 1, '2025-01-01', '2030-12-31', N'DEV TEST REGISTRY');

    IF NOT EXISTS (SELECT 1 FROM dbo.LicensedProfessionals WHERE LicenseNumber = N'DEV-LAB-0001')
        INSERT dbo.LicensedProfessionals
            (NationalIdLookupHash, LicenseNumber, RoleId, FullName, IsValid, ValidFrom, ValidTo, SourceName)
        VALUES
            (HASHBYTES('SHA2_256', N'29604041234564'), N'DEV-LAB-0001', @LabRole,
             N'سارة إبراهيم - بيانات تجريبية', 1, '2025-01-01', '2030-12-31', N'DEV TEST REGISTRY');

    /* Accounts: the unique national-ID lookup index makes these inserts repeatable. */
    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'30005051234565'))
        INSERT dbo.Users
            (RoleId, NationalIdCipher, NationalIdLookupHash, FullName, Address,
             PhoneCipher, PhoneLookupHash, PasswordHash, IsPhoneVerified, IsActive,
             MustChangePassword, PreferredLanguage)
        VALUES
            (@PatientRole, 0x010203, HASHBYTES('SHA2_256', N'30005051234565'),
             N'يوسف سامي - مريض تجريبي', N'عنوان تجريبي - القاهرة',
             0x040506, HASHBYTES('SHA2_256', N'01000000001'),
             N'DEV_ONLY_REPLACE_WITH_IDENTITY_HASH', 1, 1, 1, 'ar');

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29901011234561'))
        INSERT dbo.Users
            (RoleId, NationalIdCipher, NationalIdLookupHash, FullName, Address,
             PhoneCipher, PhoneLookupHash, PasswordHash, IsPhoneVerified, IsActive,
             MustChangePassword, PreferredLanguage)
        VALUES
            (@DoctorRole, 0x111213, HASHBYTES('SHA2_256', N'29901011234561'),
             N'أحمد محمد - طبيب تجريبي', N'عنوان تجريبي - القاهرة',
             0x141516, HASHBYTES('SHA2_256', N'01000000002'),
             N'DEV_ONLY_REPLACE_WITH_IDENTITY_HASH', 1, 1, 1, 'ar');

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29802021234562'))
        INSERT dbo.Users
            (RoleId, NationalIdCipher, NationalIdLookupHash, FullName, Address,
             PhoneCipher, PhoneLookupHash, PasswordHash, IsPhoneVerified, IsActive,
             MustChangePassword, PreferredLanguage)
        VALUES
            (@PharmacistRole, 0x212223, HASHBYTES('SHA2_256', N'29802021234562'),
             N'منى علي - صيدلانية تجريبية', N'عنوان تجريبي - الجيزة',
             0x242526, HASHBYTES('SHA2_256', N'01000000003'),
             N'DEV_ONLY_REPLACE_WITH_IDENTITY_HASH', 1, 1, 1, 'ar');

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29703031234563'))
        INSERT dbo.Users
            (RoleId, NationalIdCipher, NationalIdLookupHash, FullName, Address,
             PhoneCipher, PhoneLookupHash, PasswordHash, IsPhoneVerified, IsActive,
             MustChangePassword, PreferredLanguage)
        VALUES
            (@NurseRole, 0x313233, HASHBYTES('SHA2_256', N'29703031234563'),
             N'محمود حسن - ممرض تجريبي', N'عنوان تجريبي - الجيزة',
             0x343536, HASHBYTES('SHA2_256', N'01000000004'),
             N'DEV_ONLY_REPLACE_WITH_IDENTITY_HASH', 1, 1, 1, 'ar');

    IF NOT EXISTS (SELECT 1 FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29604041234564'))
        INSERT dbo.Users
            (RoleId, NationalIdCipher, NationalIdLookupHash, FullName, Address,
             PhoneCipher, PhoneLookupHash, PasswordHash, IsPhoneVerified, IsActive,
             MustChangePassword, PreferredLanguage)
        VALUES
            (@LabRole, 0x414243, HASHBYTES('SHA2_256', N'29604041234564'),
             N'سارة إبراهيم - أخصائية تحاليل تجريبية', N'عنوان تجريبي - القاهرة',
             0x444546, HASHBYTES('SHA2_256', N'01000000005'),
             N'DEV_ONLY_REPLACE_WITH_IDENTITY_HASH', 1, 1, 1, 'en');

    DECLARE @PatientId BIGINT = (SELECT UserId FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'30005051234565'));
    DECLARE @DoctorId BIGINT = (SELECT UserId FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29901011234561'));
    DECLARE @PharmacistId BIGINT = (SELECT UserId FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29802021234562'));
    DECLARE @NurseId BIGINT = (SELECT UserId FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29703031234563'));
    DECLARE @LabId BIGINT = (SELECT UserId FROM dbo.Users WHERE NationalIdLookupHash = HASHBYTES('SHA2_256', N'29604041234564'));

    IF @PatientId IS NULL OR @DoctorId IS NULL OR @PharmacistId IS NULL OR @NurseId IS NULL OR @LabId IS NULL
        THROW 51001, 'One or more demo accounts could not be resolved.', 1;

    IF NOT EXISTS (SELECT 1 FROM dbo.MedicalInfo WHERE PatientId = @PatientId)
        INSERT dbo.MedicalInfo (PatientId, BloodType, ChronicDiseases, LastUpdatedBy, LastUpdatedAt)
        VALUES (@PatientId, 'O+', N'بيانات تجريبية فقط - لا تعتمد طبيًا', @DoctorId, SYSUTCDATETIME());

    IF NOT EXISTS (SELECT 1 FROM dbo.IllnessRecords WHERE PatientId = @PatientId AND Diagnosis = N'تشخيص تجريبي')
        INSERT dbo.IllnessRecords (PatientId, Diagnosis, Details, RecordedBy)
        VALUES (@PatientId, N'تشخيص تجريبي', N'سجل تجريبي لا يمثل حالة طبية حقيقية.', @DoctorId);

    IF NOT EXISTS (SELECT 1 FROM dbo.Medications WHERE PatientId = @PatientId AND MedicationName = N'DEMO Medication')
        INSERT dbo.Medications
            (PatientId, MedicationName, Dosage, Frequency, Instructions, StartDate, EndDate, PrescribedBy)
        VALUES
            (@PatientId, N'DEMO Medication', N'مثال فقط', N'مثال فقط',
             N'بيانات تجريبية - لا تستخدم طبيًا', CONVERT(date, GETDATE()),
             DATEADD(day, 5, CONVERT(date, GETDATE())), @DoctorId);

    IF NOT EXISTS (SELECT 1 FROM dbo.MedicationGiven WHERE PatientId = @PatientId AND MedicationName = N'DEMO Medication' AND Notes = N'سجل تجريبي فقط')
        INSERT dbo.MedicationGiven
            (PatientId, MedicationName, DoseGiven, GivenAt, GivenBy, Notes)
        VALUES
            (@PatientId, N'DEMO Medication', N'جرعة تجريبية', SYSUTCDATETIME(), @NurseId, N'سجل تجريبي فقط');

    IF NOT EXISTS (SELECT 1 FROM dbo.LabResults WHERE PatientId = @PatientId AND TestName = N'DEMO CBC')
        INSERT dbo.LabResults
            (PatientId, ResultType, TestName, ResultSummary, OriginalFileName, ContentType, UploadedBy)
        VALUES
            (@PatientId, 'LAB', N'DEMO CBC', N'نتيجة تجريبية - لا تمثل تحليلًا حقيقيًا',
             N'demo-result.pdf', N'application/pdf', @LabId);

    IF NOT EXISTS (SELECT 1 FROM dbo.Notifications WHERE PatientId = @PatientId AND TitleEn = N'Demo notification')
        INSERT dbo.Notifications
            (PatientId, TitleAr, TitleEn, MessageAr, MessageEn, NotificationType, RelatedUserId)
        VALUES
            (@PatientId, N'إشعار تجريبي', N'Demo notification',
             N'هذا إشعار تجريبي لا يمثل حدثًا حقيقيًا.',
             N'This is a fictional development notification.', 'GENERAL', @NurseId);

    IF NOT EXISTS (SELECT 1 FROM dbo.AuditLog WHERE ActorUserId = @DoctorId AND PatientId = @PatientId AND EntityName = N'IllnessRecords' AND EntityId = N'DEMO')
        INSERT dbo.AuditLog (ActorUserId, PatientId, ActionType, EntityName, EntityId, NewValuesJson)
        VALUES (@DoctorId, @PatientId, 'CREATE', N'IllnessRecords', N'DEMO', N'{"note":"Development seed record"}');

    COMMIT TRANSACTION;
    PRINT 'Development seed data is present. Re-running this script will not add duplicate demo records.';
END TRY
BEGIN CATCH
    IF XACT_STATE() <> 0 ROLLBACK TRANSACTION;
    THROW;
END CATCH;
GO
