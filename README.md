# Hospital Management System

A Windows desktop application for a small hospital. It is built with **C# / .NET 8 Windows Forms**, **ADO.NET (Microsoft.Data.SqlClient)** and **Microsoft SQL Server**.

It manages departments, doctors, patients and appointments. It also includes a dashboard, reports and charts.

It also has:

- **Background processing** (multithreading and async): import patients from a CSV file, and scan all patient records for errors and duplicates. The window stays responsive, shows real progress, and the work can be cancelled.
- **Network communication** (TCP client/server): the reception desk runs a server. Hospital departments run a separate client application to get their appointment lists, look up patients, send messages to reception, and receive notices and appointment updates.

---

## 1. Requirements

- Windows 10 or 11
- Visual Studio 2022 with the **.NET desktop development** workload (includes the .NET 8 SDK)
- SQL Server **LocalDB** (installed with Visual Studio), SQL Server Express, or another SQL Server
- SQL Server Management Studio (SSMS) or `sqlcmd` to run the setup scripts

The NuGet package `Microsoft.Data.SqlClient` is restored automatically when the project is built.

## 2. Create the database

The scripts are in the `Database` folder. Run them **once, in this order**:

| Order | Script | What it does |
|---|---|---|
| 1 | `Database/01_schema.sql` | Creates the `HospitalDB` database, the 5 tables, primary keys, foreign keys, unique and check constraints, and indexes |
| 2 | `Database/02_seed.sql` | Inserts sample data: 5 departments, 6 doctors, 10 patients, 14 appointments, 3 user accounts |

**With SSMS:** connect to `(localdb)\MSSQLLocalDB`, open each script and press **Execute**.

**With sqlcmd:**

```powershell
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\01_schema.sql"
sqlcmd -S "(localdb)\MSSQLLocalDB" -i "Database\02_seed.sql"
```

> The scripts are made for a new, empty database. To start again from zero, first run `DROP DATABASE HospitalDB;` and then run both scripts again.

## 3. Connection string

The connection settings are in `appsettings.json`:

```json
{
  "Server": "(localdb)\\MSSQLLocalDB",
  "Database": "HospitalDB",
  "UseWindowsAuthentication": true,
  "Username": "",
  "Password": "",
  "ConnectTimeoutSeconds": 5
}
```

If you use another SQL Server instance (for example `.\SQLEXPRESS`), change `Server`. If the application cannot connect when it starts, it opens the **Connection Settings** window. There you can test and save a new connection.

## 4. Run

The solution has **two Windows Forms applications**:

| Project | What it is |
|---|---|
| `HospitalManagementSystem` | The main hospital application. It also contains the **Reception Network Server** (TCP server). |
| `DepartmentClient` | The **Department Terminal** (TCP client). Each department (Cardiology, Pediatrics, ...) runs one copy. |

### 4.1 Build and run in Visual Studio

1. Create the database first (section 2).
2. Open `HospitalManagementSystem.sln` in Visual Studio 2022.
3. **Build → Build Solution** (`Ctrl+Shift+B`). Both projects build.
4. Right-click the solution → **Configure Startup Projects...** → **Multiple startup projects** → set both projects to **Start**.
5. Press **F5**. The main application and one Department Client open.

To open more clients (to test several clients at the same time): right-click `DepartmentClient` → **Debug** → **Start New Instance**.

### 4.2 Build and run from a terminal

In the solution folder:

```powershell
dotnet build HospitalManagementSystem.sln
dotnet run --project HospitalManagementSystem.csproj
dotnet run --project DepartmentClient\DepartmentClient.csproj   # run this in 2 terminals for 2 clients
```

### 4.3 Start the Server

1. Start the main application and log in as `admin` or `reception` (the doctor account cannot see the server).
2. In the left menu, click **Network Server**.
3. Keep the port `5050` (or type another port between 1024 and 65535).
4. Press **Start Server**. The status changes to **Listening on port 5050**, and the log shows "Server started".

The server keeps running when you open other screens. Press **Stop Server** to stop it. Closing the main application also stops it and disconnects all clients.

### 4.4 Connect a Client

1. Start `DepartmentClient` (Department Terminal).
2. **Server address:** `127.0.0.1` when the server runs on the same computer.
3. **Port:** the same port as the server (default `5050`).
4. Type a **Terminal name** (for example `Cardiology Desk`) and choose a **Department**.
5. Press **Connect**. The status changes to **Connected**, and the client appears in the server's list.
6. Now you can press **Get Appointments**, search for a patient, press **Test Connection (Echo)**, or send a message to reception.
7. Press **Disconnect** to leave. You can connect again at any time.

Try also: in the server, type a notice and press **Broadcast to All**. In the main application, cancel an appointment: the connected departments get an update at once.

### 4.5 IP address and port configuration

| Setting | Value |
|---|---|
| Protocol | TCP |
| Default port | `5050` (server and client must use the same port; allowed range 1024–65535) |
| Server listens on | All network interfaces of the computer (`0.0.0.0`) |
| Client address, same computer | `127.0.0.1` (localhost / loopback) |
| Client address, another computer | The server computer's IPv4 address. The server screen shows it next to "Clients connect to:" (for example `192.168.1.20`). Both computers must be on the same network |

If the port is already used by another program, the server shows a message: choose another port and use it in the clients too. When you use two computers, Windows Firewall may ask to allow `HospitalManagementSystem` the first time: allow it on **Private networks**.

### Default logins

| Username | Password | Role | Access |
|---|---|---|---|
| admin | admin123 | Admin | Everything |
| reception | reception123 | Receptionist | Patients, patient history, appointments; doctors and departments read-only |
| dr.ahmed | doctor123 | Doctor | Own appointments only (read-only) |

---

## 5. Database design

| Table | Primary key | Foreign keys | Other rules |
|---|---|---|---|
| `Departments` | `DepartmentId` (IDENTITY) | - | `Name` is UNIQUE |
| `Doctors` | `DoctorId` (IDENTITY) | `DepartmentId` → `Departments` | `Email` is UNIQUE when not NULL |
| `Patients` | `PatientId` (IDENTITY) | - | `Gender` CHECK ('Male', 'Female'); (`FullName`, `DateOfBirth`) is UNIQUE |
| `Appointments` | `AppointmentId` (IDENTITY) | `PatientId` → `Patients`, `DoctorId` → `Doctors` | `Status` CHECK ('Scheduled', 'Completed', 'Cancelled'); a doctor cannot have two active appointments at the same date and time (filtered UNIQUE index `UX_Appointments_DoctorSlot`) |
| `Users` | `UserId` (IDENTITY) | `DoctorId` → `Doctors` (nullable) | `Username` is UNIQUE; `Role` CHECK |

Relationships: one department has many doctors. One doctor has many appointments. One patient has many appointments. A user account can be linked to one doctor.

---

## 6. Where each course requirement is implemented

| # | Requirement | Where to find it |
|---|---|---|
| 1 | Database design, PK/FK, sample data | `Database/01_schema.sql`, `Database/02_seed.sql` |
| 2 | Connection string, `SqlConnection`, `using`, open/close, connection errors | `Infrastructure/ConfigService.cs` (builds the connection string), `Data/DbConnectionFactory.cs`, `Program.cs` (`CanConnect`), `Forms/ConnectionSettingsForm.cs` (test connection) |
| 3 | `SqlDataReader` / `ExecuteReader()` | `Search` methods in `Data/*Repository.cs`, `Data/ReportRepository.cs` |
| 3 | `ExecuteScalar()` (COUNT, MIN, MAX, new ID) | `Data/PatientHistoryRepository.cs` (`GetVisitSummary`: COUNT, MIN, MAX), `Data/DoctorTransferRepository.cs` (`CountAppointments`), `Data/AppointmentRepository.cs` (`HasConflict`), all `Add` methods (`OUTPUT INSERTED.Id`) |
| 3 | NULL handling | `IsDBNull` in all repositories; `DBNull.Value` for empty optional fields; MIN/MAX NULL shown as "none" in Patient History; `nullValue` in the data bindings of `Forms/PatientHistoryForm.cs` |
| 4 | Full CRUD with `ExecuteNonQuery()` | Doctors, Departments and Appointments: Add / Edit / Delete (+ Cancel appointment). Patients: Add / Edit. Rows affected are checked in `Data/DoctorTransferRepository.cs` |
| 5 | Parameterized SQL (`@Id`, `@Name`, ...) | Every query in `Data/`. No user input is joined into SQL text. New code uses typed parameters (`SqlDbType`) |
| 6 | Search and filtering | Patients: text + gender. Doctors: text + department. Departments: text. Appointments: text + doctor + department + status + date range. Patient History: text + gender (SQL) and status (in memory). Reports: date range |
| 7 | `SqlDataAdapter`, `Fill()`, `DataSet`, `DataTable`, disconnected data | `Data/PatientHistoryRepository.cs` (`GetHistoryDataSet`: two adapters, two DataTables, one `DataRelation`); used by `Forms/PatientHistoryForm.cs`. Reports are shown through a `DataTable` (`Models/ReportResult.cs` → `ToDataTable`, used in `Forms/ReportsForm.cs`) |
| 8 | Data binding, `BindingSource` | `Forms/PatientHistoryForm.cs`: master/detail `BindingSource`s, labels bound with `DataBindings.Add`, `BindingSource.Filter`, rebinding after each search. Combo boxes bound with `DataSource` / `DisplayMember` / `ValueMember` in the edit forms |
| 9 | `DataGridView` | All list screens: select a row → Edit / Delete |
| 10 | Refresh after changes | Each list screen calls `LoadData()` again after Add, Edit, Delete, Cancel and Transfer |
| 11 | Select → load → edit → update by primary key | Double-click a row or press **Edit**. The edit form loads the values. **Save** runs `UPDATE ... WHERE <Id> = @Id` |
| 12 | Input validation | `Services/Validator.cs`, `Validate` in each `Services/*Service.cs`, `ValidateForm` in each edit form (`ErrorProvider` messages) |
| 13 | Exception handling (`try` / `catch SqlException` / `finally`) | All repositories; `Data/SqlErrorMapper.cs` turns SQL error numbers into clear messages (duplicate key, record in use, connection problems); `Infrastructure/GlobalErrorHandler.cs`; `finally` in `Data/DoctorTransferRepository.cs`, `Forms/ReportsForm.cs`, `Forms/DashboardControl.cs` |
| 14 | Transaction (`BeginTransaction`, `Commit`, `Rollback`) | `Data/DoctorTransferRepository.cs` → **Doctors → Transfer & Remove** (see below) |
| 15 | Reports, statistics, charts | `Forms/DashboardControl.cs` (counts + charts), `Forms/ReportsForm.cs` (6 reports, CSV export, print), `Controls/BarChartControl.cs`, `Controls/PieChartControl.cs` |

### The transaction scenario

**Doctors → select a doctor → Transfer & Remove** (Admin only). Use it when a doctor leaves the hospital:

1. `UPDATE Appointments SET DoctorId = @ToDoctorId WHERE DoctorId = @FromDoctorId`: all of the doctor's appointments move to the receiving doctor.
2. `DELETE FROM Doctors WHERE DoctorId = @DoctorId`: the doctor is removed.

Both commands use the same `SqlConnection` and the same `SqlTransaction`.

- Both steps succeed → `Commit()`.
- Any step fails → `Rollback()`. No appointment is moved and the doctor is not deleted.

Examples of a failure:

- The receiving doctor already has an appointment at the same date and time.
- The doctor still has a user login account. In the sample data, Dr. Ahmed Hassan has the `dr.ahmed` login.

### Patient History screen

**Patient History** (menu) is a read-only screen that shows disconnected data access and data binding:

- One `DataSet` holds a `Patients` DataTable and an `Appointments` DataTable. Both are filled by `SqlDataAdapter.Fill()` and linked by a `DataRelation`.
- Selecting a patient shows only that patient's appointments (master/detail `BindingSource`). The detail labels follow the selected row.
- The visit summary (count, completed, first and last visit) is read with `ExecuteScalar()`.

---

## 7. Multithreading, asynchronous programming and networking

### 7.1 Data Processing screen (Lab 11)

**Data Processing** (menu, Admin and Receptionist) has three real background operations. They share one progress bar, one status label, one **Cancel Operation** button, a result grid and an activity log. The log shows the thread id of each line, so you can see the work move between the UI thread and worker threads.

| Operation | What it does | Main techniques |
|---|---|---|
| **Create Sample CSV** | Writes a test file of patients (default 2,000 rows). About 3% of rows have a wrong phone number and about 2% are near-duplicates (a spelling mistake in the name). | A new `Thread` (`IsBackground = true`), `Start()`. The thread updates the GUI with `InvokeRequired` + `Invoke()`. |
| **Import Patients CSV** | Reads the file, checks every row with the same rules as the Patient form, and adds the valid rows in **one database transaction**. Rows that already exist are skipped. Rejected rows are listed in the grid. | `async`/`await`, `File.ReadAllLinesAsync`, `Task.Run` for the blocking ADO.NET work, `IProgress<T>`/`Progress<T>`, `CancellationToken`. **Cancel = `Rollback()`**, so no patient is added. |
| **Data Quality Scan** | Checks every patient (phone, email, age, contact details) and compares **every pair** of patients to find possible duplicates (similar name + same birth date, or the same phone). | Several worker tasks started with `Task.Run` share one result list and one progress counter. Both are protected by `lock`. Real progress (comparisons done). Cancel supported. |

Status values shown: **Ready**, **Processing**, **In Progress**, **Cancelling**, **Completed**, **Cancelled**, **Failed**. The elapsed time updates while the operation runs, which shows that the window is not frozen.

The screen stays alive when you go to another menu item. A running import or scan keeps running in the background, and you can come back to see the result.

> **Note about the import.** All imported rows are saved in one transaction, so that **Cancel** can undo everything. While this transaction is open, SQL Server makes other screens that read the `Patients` table (Patients, Patient History, Dashboard) **wait until the import ends**. Doctors, Departments and the Data Processing screen are not affected. With the default 2,000 rows this takes only a few seconds.

### 7.2 Reception Network Server and Department Client (Labs 12 and 13)

The network feature is **communication between hospital departments and the reception desk**.

| Department Client can... | Reception Server... |
|---|---|
| Ask for the appointment list of its department for a date | Reads it from the database and sends it back as a table |
| Search for a patient by name, phone or ID | Reads it from the database and sends it back |
| Send a message to reception | Shows it under **Messages from departments** and sends a confirmation (ACK) |
| Test the connection (Echo) | Sends the same text back |
| Receive notices | **Broadcast to All** or **Send to Selected** |
| Refresh its list when appointments change | Sends an update when an appointment is added, edited, cancelled or deleted in the main application |

**Message format.** TCP is a stream of bytes with no message borders. Every message is sent as a 4-byte length followed by the message as UTF-8 JSON (`Shared/NetworkProtocol.cs`). The reader keeps calling `ReadAsync` until the full message has arrived. Both applications use this same file.

### 7.3 Where each new requirement is implemented

| # | Requirement | Where to find it |
|---|---|---|
| 1 | UI thread, worker threads, `new Thread`, `Start()` | `Forms/DataProcessingForm.cs` → `btnCreateSample_Click`, `CreateSampleFileWorker` |
| 1–2 | `Task`, `Task.Run`, `async`/`await`, async event handlers | `Services/PatientImportService.cs`, `Services/DataQualityScanner.cs`, `Network/ServerRequestHandler.cs`, all `async void ..._Click` handlers |
| 3 | Responsive GUI | No `Thread.Sleep`, `.Wait()` or `.Result` on the UI thread. Elapsed-time timer keeps ticking during work |
| 4 | Thread-safe GUI updates | `InvokeRequired` + `Invoke()`: `DataProcessingForm.RunOnUiThread`. `InvokeRequired` + `BeginInvoke()`: `NetworkServerForm.RunOnUiThread`, `DepartmentClientForm.RunOnUiThread`. `Progress<T>`: `DataProcessingForm.CreateProgress` |
| 5 | Progress reporting | `ProgressBar`, percent label, status label in `DataProcessingForm`; also CSV export in `ReportsForm` |
| 6 | Cancellation | `CancellationTokenSource` / `Cancel()` / `ThrowIfCancellationRequested()` / `OperationCanceledException` in all three operations; import is rolled back (`Data/PatientImportRepository.cs`) |
| 7 | Synchronization, `lock` | `DataQualityScanner` (`_issues`, `_completedUnits`), `HospitalServer` (`_clientsLock` for connected clients, `_logLock`, `_stateLock`), `Infrastructure/Logger.cs` |
| 8 | Exception handling in background work | `try`/`catch`/`finally` in every operation; cancellation is handled separately from errors; the GUI is restored in `EndOperation` |
| 9–10 | Client/Server, TCP/IP, IP address, port, endpoint, 127.0.0.1 | `Network/HospitalServer.cs`, `DepartmentClient/ReceptionConnection.cs` |
| 11 | `TcpListener`, `Start()`, `AcceptTcpClientAsync()`, `Stop()` | `HospitalServer.Start`, `AcceptLoopAsync`, `StopAsync` |
| 12 | `TcpClient`, `ConnectAsync()`, `GetStream()` | `ReceptionConnection.ConnectAsync` |
| 13 | `NetworkStream`, `ReadAsync`, `WriteAsync`, byte arrays, `Encoding.UTF8` | `Shared/NetworkProtocol.cs` (`FramedProtocol`) |
| 14 | Two-way communication | Request → reply for every request type; server → client notices |
| 15 | Continuous communication, message framing | `HospitalServer.HandleClientAsync` and `ReceptionConnection.ReceiveLoopAsync` (receive loops); length-prefix framing |
| 16–17 | Async networking, multi-client | One `Task.Run` per client in `AcceptLoopAsync`; tested with several clients connected at the same time |
| 18 | Connected-client synchronization | `lock (_clientsLock)` on add / remove / list; broadcast uses a copy of the list. `SemaphoreSlim` per connection so two writes never mix their bytes (`Network/ClientConnection.cs`) |
| 19 | Echo / confirmation / broadcast | `ECHO` → `ECHO_REPLY`, `MESSAGE` → `ACK`, **Broadcast to All**, appointment updates |
| 20 | GUI for server and client | `Forms/NetworkServerForm.cs`, `DepartmentClient/DepartmentClientForm.cs` |
| 22 | Status and activity logging | Server activity log (also saved to `Logs/app-*.log`); client communication history |
| 23 | Graceful shutdown | Server sends `SERVER_SHUTDOWN`, cancels, stops the listener, closes all sockets and waits for the tasks. Client sends `BYE`. Closing either window disconnects first (`FormClosing`) |
| 24 | Network input validation | Empty address, invalid host, port range, empty terminal name, empty message, sending while disconnected, starting a running server, connecting twice. Buttons are enabled/disabled by connection state |
| 25 | Network exceptions | `SocketException` (refused, host not found, port in use, time-out), `IOException`, `ObjectDisposedException`, `InvalidDataException`, `OperationCanceledException` |

---

## 8. Project structure

- `Models`: entities, filters, roles, statuses, and report data
- `Data`: ADO.NET repositories (all SQL lives here)
- `Services`: validation and business rules, reports, export, printing, CSV import, data quality scan
- `Forms`: Windows Forms screens and dialogs (including `DataProcessingForm` and `NetworkServerForm`)
- `Controls`: custom GDI+ charts and loading indicator
- `Infrastructure`: configuration, logging, theme, session, application events, and shared helpers
- `Network`: the TCP server (`HospitalServer`, `ClientConnection`, `ServerRequestHandler`)
- `Shared`: the message protocol used by both the server and the client
- `DepartmentClient`: the separate TCP client application
- `Database`: SQL scripts to create the database and the sample data

See `TESTING.md` for the step-by-step test checklist.
