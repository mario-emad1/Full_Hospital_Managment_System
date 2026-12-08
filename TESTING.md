# Test Checklist

Run these tests before submission. Tick each box when the result is correct.

- **Part 1** tests the database application (ADO.NET module).
- **Part 2** tests the multithreading, asynchronous and network modules.

---

# Part 1 – Database application

Run these tests before submission. Start from fresh sample data: drop `HospitalDB`, then run `Database/01_schema.sql` and `Database/02_seed.sql`. Log in as **admin / admin123** unless a step says otherwise.

## A. Database and connection

- [ ] **A1. Database created.** Both scripts run without errors. `SELECT COUNT(*) FROM Patients;` returns 10.
- [ ] **A2. Application connects.** The login window opens and `admin` can log in.
- [ ] **A3. Connection error is handled.** Open **Connection Settings** and enter the server `wrong-server`. Press **Test Connection**. A clear error message appears and the application does not crash. Put the correct server back.

## B. Read and display

- [ ] **B1.** The Dashboard shows the counts (patients 10, doctors 6, departments 5), the upcoming appointments and the charts.
- [ ] **B2.** Patients, Doctors, Departments and Appointments each show their records in the grid.

## C. CRUD and refresh (Doctors, Departments, Appointments; Patients: Add and Edit)

- [ ] **C1. Insert.** Add a department `Neurology`. It appears in the grid straight away.
- [ ] **C2. Update.** Select `Neurology`, press **Edit**, change the description and press **Save**. The grid shows the new value.
- [ ] **C3. Delete.** Select `Neurology` and press **Delete**, then **Yes**. It disappears from the grid.
- [ ] **C4.** Repeat C1–C3 for a doctor and for an appointment.
- [ ] **C4a.** Add two new doctors and leave **Email empty** for both. Both are saved (no "already exists" error).
- [ ] **C4b.** Appointments → edit the past appointment **"Fever in child"** (Dr. Mona Samir) → set Status to `Completed` → Save. It is saved. Changing the date of an appointment to a past date is still rejected.
- [ ] **C5.** Add a patient, then edit the patient. The grid refreshes after each step.
- [ ] **C6. Persistence.** Close the application and open it again. The changes are still there.

## D. Search and filtering

- [ ] **D1.** Patients: type `Sara` and press **Search** → 1 patient. Set Gender to `Female` → only female patients.
- [ ] **D2.** Doctors: set Department to `Cardiology` → 2 doctors.
- [ ] **D3.** Appointments: set Status to `Completed` → only completed appointments. Try the date range and the doctor filter too.
- [ ] **D4.** Search for `' OR 1=1 --`. No extra records appear and there is no error, because the search uses parameters.

## E. Input validation

- [ ] **E1.** Add a doctor with an empty name → a red error icon and message appear. Nothing is saved.
- [ ] **E2.** Phone `abc` → "Enter a valid phone number."
- [ ] **E3.** Email `test@` → "Enter a valid email address."
- [ ] **E4.** New appointment with no reason → "Reason is required".
- [ ] **E5.** Patient date of birth in the future → "Enter a valid date of birth."

## F. Database exception handling

- [ ] **F1. Duplicate key.** Add a department called `Cardiology` (it already exists) → a "record already exists" message. No crash.
- [ ] **F2. Constraint (record in use).** Delete the department `Cardiology` → a message says it has doctors and cannot be deleted.
- [ ] **F3. Slot conflict.** Book a second appointment for **Dr. Ahmed Hassan** tomorrow at **09:00** → a conflict message.

## G. Patient History (DataSet, SqlDataAdapter, BindingSource)

Log in as **admin** or **reception**.

- [ ] **G1.** Open **Patient History**. The left grid shows all patients. The status line says `10 patients and 14 appointments loaded`.
- [ ] **G2.** Click **Mohamed Ali**. The labels show his name, date of birth, phone and email. The right grid shows only his 2 appointments.
- [ ] **G3.** Click **Youssef Tarek**. The Email label shows `(no email)`, which is how a NULL value is shown.
- [ ] **G4.** The "Visits" line shows the count, completed count, first and last visit. Add a new patient on the Patients screen and select them in Patient History. It shows `0 appointments ... first: none | last: none` (MIN/MAX returned NULL).
- [ ] **G5.** Set "Show appointments" to `Completed`. Only completed appointments of the selected patient remain.
- [ ] **G6.** Search `Sara` → 1 patient. Search `0112233440` → all patients (match by phone). Gender `Male` → only male patients.

## H. Transaction (Doctors → Transfer & Remove)

- [ ] **H1. Commit.** Select **Dr. Salma Youssef** → **Transfer & Remove**. The window shows `Appointments: 2`. Choose **Dr. Ahmed Hassan** and press **Transfer**.
  The message reads: "Transaction committed: 2 appointment(s) moved and Dr. Salma Youssef was removed."
  Dr. Salma disappears from the Doctors grid. On the Appointments screen, her 2 appointments now belong to Dr. Ahmed Hassan.

- [ ] **H2. Rollback (step 1 succeeds, step 2 fails).** Select **Dr. Ahmed Hassan** → **Transfer & Remove** → choose **Dr. Omar Khaled** → **Transfer**.
  Step 1 (moving the appointments) succeeds. Step 2 (deleting the doctor) fails, because Dr. Ahmed is linked to the `dr.ahmed` login.
  The message says the transaction was rolled back.
  Check: Dr. Ahmed is still in the Doctors grid, and on the Appointments screen (filter doctor = Dr. Ahmed Hassan) all his appointments are still his.

- [ ] **H3. Rollback (step 1 fails).** First add an appointment for **Dr. Omar Khaled** tomorrow at **09:00** (Dr. Ahmed already has that slot).
  Then select **Dr. Omar Khaled** → **Transfer & Remove** → choose **Dr. Ahmed Hassan** → **Transfer**.
  The message says the receiving doctor already has an appointment at that time and the transaction was rolled back.
  Dr. Omar and all his appointments are unchanged.

- [ ] **H4. Validation.** Open **Transfer & Remove** and press **Transfer** without choosing a receiving doctor → "Select the doctor who will receive the appointments."

You can confirm the results in SSMS:

```sql
SELECT d.FullName, COUNT(a.AppointmentId) AS Appointments
FROM Doctors d LEFT JOIN Appointments a ON a.DoctorId = d.DoctorId
GROUP BY d.FullName ORDER BY d.FullName;
```

## I. Reports and charts

- [ ] **I1.** The Dashboard charts match the data (for example, appointments per department).
- [ ] **I2.** **Reports** → each of the 6 report types shows data with named columns (for example Doctor Workload: Doctor, Department, Total, Scheduled, Completed, Cancelled). A date range changes the results. CSV export and print preview work.
- [ ] **I3.** After H1, the Dashboard and the "Doctor Workload" report show the new numbers.

## J. Roles

- [ ] **J1.** Log in as **reception**. Doctors and Departments are read-only. Patient History is visible. Reports is hidden.
- [ ] **J2.** Log in as **dr.ahmed**. Only Dashboard and Appointments (read-only, own appointments only) are visible.

---

# Part 2 – Multithreading, asynchronous programming and network

**Before you start:** create the database (README section 2), then start both projects (README section 4). Log in as `admin` / `admin123`.

---

## K. Multithreading and asynchronous programming

Open **Data Processing**.

| # | Test | Expected result | ✓ |
|---|---|---|---|
| K1 | Set Rows to `5000`, press **Create Sample CSV...**, save the file | The progress bar moves to 100%. The log shows a line from the worker thread `SampleCsvWriter` with a different thread id. Status: **Completed** | ☐ |
| K2 | Press **Import Patients CSV...** and choose the file from K1 | Progress goes from 0% to 100%. Status: **In Progress**, then **Completed**. The grid lists the rejected rows (wrong phone numbers) | ☐ |
| K3 | During K2, move the window, open **Doctors** and **Departments**, then come back to **Data Processing** | The window moves smoothly. Other screens open. The import is still running or has finished. (Screens that read patients wait until the import ends: see README 7.1) | ☐ |
| K4 | Create a new sample file, import it, and press **Cancel Operation** at about 50% | Status: **Cancelled**. Message: "the transaction was rolled back". Open **Patients**: the number of patients did not change | ☐ |
| K5 | After K4, import the same file again | The import starts again and finishes (**Completed**) | ☐ |
| K6 | Import the file from K1 a second time | All valid rows are counted as "skipped" (already exist). No duplicates are added | ☐ |
| K7 | Press **Start Data Quality Scan** | Progress goes to 100%. The grid lists issues, including **Possible duplicate patient** rows (the near-duplicates from the sample file) | ☐ |
| K8 | Run the scan with Workers = `1`, then with Workers = `8` | Both runs find the **same number of issues** (the `lock` keeps the shared results correct) | ☐ |
| K9 | Start the scan and press **Cancel Operation** | Status: **Cancelled**. All buttons are enabled again | ☐ |
| K10 | Start one operation and look at the other start buttons | They are disabled until the operation ends (only one operation runs at a time) | ☐ |
| K11 | Open the CSV file in Excel (this locks the file) and import it; also import a text file without the correct first line | Status: **Failed** with a clear message. The buttons are enabled again. The application does not crash | ☐ |
| K12 | Stop SQL Server (or set a wrong server in Connection Settings) and start the scan | Status: **Failed** with a database message. No crash | ☐ |
| K13 | **Reports** → load a report → **Export CSV** | The progress bar shows during export; the file is created | ☐ |

## L. Network application

Use the **Network Server** screen (main application) and two **Department Client** windows.

| # | Test | Expected result | ✓ |
|---|---|---|---|
| L1 | Server: port `5050` → **Start Server** | Status: **Listening on port 5050**. Log: "Server started" | ☐ |
| L2 | Press **Start Server** again (button is disabled) / try a port used by another program | Already running cannot be started again. Port in use → clear error message | ☐ |
| L3 | Client 1: `127.0.0.1`, `5050`, "Cardiology Desk", Cardiology → **Connect** | Client status: **Connected**. Welcome message in the history. Server list shows the client | ☐ |
| L4 | Client 2: "Pediatrics Desk", Pediatrics → **Connect** | Both clients are in the server list. Client 1 gets the notice "Pediatrics Desk is now online" | ☐ |
| L5 | Client 1: **Get Appointments** (pick a date that has appointments) | The grid shows the Cardiology appointments from the database | ☐ |
| L6 | Client 2: search patient `Sara` | The grid shows matching patients | ☐ |
| L7 | Client 1: send several messages to reception, one after another | Each message appears in **Messages from departments**. Each gets an ACK in the client history | ☐ |
| L8 | Client 1: **Test Connection (Echo)** many times | Each echo comes back. No new connection is needed | ☐ |
| L9 | Server: type a notice → **Broadcast to All** | Both clients show the notice | ☐ |
| L10 | Server: select Client 2 in the list → **Send to Selected** | Only Client 2 shows the notice | ☐ |
| L11 | Main application → **Appointments** → cancel an appointment of Cardiology | Client 1 shows "UPDATE from reception" and its appointment list refreshes | ☐ |
| L12 | Client 2: **Disconnect** | Server log: "disconnected". The server list now has 1 client. Client 1 gets "went offline" and keeps working (try L8 again) | ☐ |
| L13 | Close Client 1 with the X button | The client disconnects first, then closes. The server removes it | ☐ |
| L14 | Kill a client in Task Manager | The server log shows "lost connection" and removes it. No crash | ☐ |
| L15 | With clients connected, press **Stop Server** | Clients show "The server was shut down" and go back to **Disconnected**. Server: **Stopped**, list empty | ☐ |
| L16 | **Start Server** again, then **Connect** the clients again | Everything works again | ☐ |
| L17 | Client: connect when the server is stopped | Message: "no server is listening". Client stays usable | ☐ |
| L18 | Client: wrong address (`10.255.255.1`) / unknown host (`abc.invalid`) / port `80` / empty address / empty message | A clear message for each case. No crash | ☐ |
| L19 | Close the main application while the server has clients | The server stops first, the clients are told, then the window closes | ☐ |
| L20 | (Optional) Two computers on the same network: use the IP shown on the server screen | The client connects from the other computer | ☐ |

## M. Complete project

| # | Test | ✓ |
|---|---|---|
| M1 | The solution opens and builds in Visual Studio with no errors | ☐ |
| M2 | Login works for `admin`, `reception` and `dr.ahmed` (the doctor does not see Data Processing or Network Server) | ☐ |
| M3 | Patients, Doctors, Departments, Appointments: add, edit, delete, search and filter still work | ☐ |
| M4 | Doctors → **Transfer & Remove** transaction still works (commit and rollback) | ☐ |
| M5 | Patient History (DataSet, DataRelation, BindingSource) still works | ☐ |
| M6 | Dashboard and Reports (charts, export, print preview) still work | ☐ |
| M7 | Patients imported in section A appear in the Patients screen and in reports | ☐ |
