# Walkthrough - Charity Card Procedures Refactoring (Final)

I have successfully refactored the Charity Card Query system by migrating all inline SQL from the original C# controller into standalone Oracle 11g stored procedures.

## 🚀 Accomplishments
- **Reverted to C# Logic**: Migrated the exact SQL logic from the original `CharityCardQueryController.cs` (not relying on older `code.txt` versions).
- **Admin Exemption**: Users with **BRANCHID = "3"** are exempt from the OTP requirement and can sign in directly with their password.
- **Standalone Procedures**: Created 18 independent stored procedures in the `MCECARD` schema.
- **Improved Column Naming**: Ensured all procedures use the correct schema column names (e.g., `CH_COM_ID`, `CH_COM_DESC`).
- **Layered Architecture**: Updated `CharityCardRepository.cs` to invoke these procedures, keeping the controller clean and maintainable.
- **Detailed Documentation**: Provided a comprehensive `procedure_documentation.md` explaining the purpose, parameters, and UI mappings for each procedure.

## 🛠️ Key Components
1.  **[stored_procedures.sql](file:///c:/Users/mtaeem/Desktop/CLONE_07_10_2025/MCE_Electronic_Orders/stored_procedures.sql)**: The complete DDL for all standalone procedures.
2.  **[CharityCardRepository.cs](file:///c:/Users/mtaeem/Desktop/CLONE_07_10_2025/MCE_Electronic_Orders/Repositories/CharityCardRepository.cs)**: Updated data access layer.
3.  **[procedure_documentation.md](file:///c:/Users/mtaeem/Desktop/CLONE_07_10_2025/MCE_Electronic_Orders/procedure_documentation.md)**: Technical guide for the new procedures.

## ✅ Verification
## 1. Timeout Configuration (10 Minutes)
The session and application cookie timeout has been adjusted to **10 minutes** for balanced security and usability.

- **Files Change**: `Startup.cs`
- **Verification**: After 10 minutes of inactivity, any server interaction will require re-login.
- **SQL Integrity**: Procedures were cross-referenced with the original production-ready C# code.
- **Features**:
    - View **Actual Name** (Arabic Name) as registered in the personnel system.
    - View National Number (Username), Email, and **Branch Name** (automatically fetched from database).
    - View and Update Phone Number.
- **Logic Fidelity**: The complex `AutoInject` and `NotInCard` reports preserve the multi-step audit logic required by the system.
