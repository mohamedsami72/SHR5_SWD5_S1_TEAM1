# Health Care and History — Database Package

SQL Server database assets for the **Health Care and History** ASP.NET MVC project.

## Package contents

```text
Database/
├── Database.sql   # Creates the database, tables, indexes and views
└── SeedData.sql   # Fictional development data; safe to run repeatedly
ERD.png            # Entity relationship overview
ERD.dot            # Editable Graphviz source for the ERD
README.md
.gitignore
```

## Requirements

- Microsoft SQL Server 2019 or newer
- SQL Server Management Studio (SSMS) or Azure Data Studio

## Setup

1. Open `Database/Database.sql` in SSMS and connect to your SQL Server instance.
2. Execute it **once on a new database/server**. It creates `HealthCareHistory` and its schema.
3. Open `Database/SeedData.sql` and execute it to add fictional development records.
4. You may execute `SeedData.sql` again: its inserts are guarded to avoid duplicating the demo records.
5. Refresh Object Explorer and inspect `Databases > HealthCareHistory > Tables`.

**Important:** `Database.sql` is an initial-install script, not a migration script. It is not designed to be run again after the tables have been created. Back up any existing database before applying future schema changes.

## Main tables

| Table | Purpose |
|---|---|
| Roles | Five application roles |
| Users | Patient and professional accounts |
| LicensedProfessionals | Registry used to validate professional registration |
| PhoneVerification | One-time phone verification codes |
| MedicalInfo | Blood type and chronic conditions |
| IllnessRecords | Diagnoses and illness history |
| Medications | Doctor prescriptions |
| MedicationGiven | Medicines dispensed/administered by staff |
| LabResults | Lab/radiology metadata and private file-storage key |
| AccessCodes | Patient QR access token lifecycle |
| PatientAccessSessions | Specialist sessions opened after QR scan |
| EmergencyAccessSessions | Emergency access history |
| PasswordResets | Single-use password reset tokens |
| Notifications | Patient notifications |
| AuditLog | Security and medical change audit trail |

## Required application-side rules

The schema stores the data, but it does **not** by itself enforce every business permission. Implement and test these rules in ASP.NET Core authorization and service logic:

- Patient: read only their own medical records; may change only their own phone/password through verified flows.
- Doctor: may create/update diagnoses, prescriptions, blood type and chronic conditions.
- Pharmacist: may record medicines dispensed according to the agreed project rules.
- Nurse/paramedic: may record medicines actually administered and emergency access.
- Lab/radiology specialist: may create/update lab and radiology records.
- Every write must derive the actor from the authenticated server-side identity, check patient scope and write an audit record in the same database transaction where practical.
- A QR token's first successful scan must atomically set `FirstUsedAt` and `ExpiresAt = UTC now + 3 minutes`. The QR token window and the resulting specialist session are separate lifetimes.
- Emergency lookup must not reveal whether a national ID exists before the nurse/paramedic is authenticated.

## Security — do not skip

- **Never commit real patient data, national IDs, phone numbers, passwords, license data, QR tokens or medical files.**
- `SeedData.sql` is for database-relationship demonstrations only. Its `HASHBYTES('SHA2_256', ...)` lookup values are deterministic demo values, **not** the production HMAC-SHA-256 scheme. Do not use those values to test the real application's lookup flow unless the application has an explicitly isolated demo mode using the exact same demo algorithm.
- The sample `NationalIdCipher` and `PhoneCipher` bytes are placeholders, **not encrypted data**.
- The sample `PasswordHash` string is intentionally unusable. It is **not** a valid ASP.NET Core Identity password hash, and the demo accounts cannot log in.
- In the real application, normalize identifiers consistently, compute HMAC-SHA-256 with a secret held outside source control, and use the identical HMAC process for `Users` and `LicensedProfessionals`. Encrypt recoverable identifiers/phone numbers using authenticated encryption such as AES-GCM. Hash passwords using ASP.NET Core Identity's password hasher (or another reviewed password-hashing implementation), never plain SHA-256.
- Store uploaded lab/radiology files encrypted in private storage. Keep only a storage key and metadata in SQL Server; do not expose files from a public web directory.
- `AuditLog` is a table, not an automatic auditing mechanism. The application must write to it for successful/failed login, QR access/revocation, emergency access, password/phone changes, file operations and all medical changes.

## Known implementation limitations / review status

- The SQL package defines the data model and foreign keys. It does not include the ASP.NET MVC application, authentication controllers, OTP/SMS provider, file-storage implementation, QR workflow, or role authorization code.
- SQL foreign keys do not ensure that `PatientId` belongs to a PATIENT account or that `RecordedBy`/`UploadedBy` has the correct role. Enforce these checks in the application (or add database procedures/permissions if the architecture requires database-level enforcement).
- `MedicationGiven` is a shared record table. The application must distinguish pharmacist dispensing from nurse administration and enforce the correct actor role.
- The three-minute QR lifecycle, atomic one-time use, session closure, and reset-token single-use are application workflows; the columns alone do not implement them.
- The seed data is repeatable by guarded inserts, but its demo hashes/cipher/password values are intentionally unsuitable for production or real login testing.
- This package has been reviewed statically. It has **not** been executed against a live SQL Server instance in this environment, so do not treat it as a successful SQL Server runtime test.
