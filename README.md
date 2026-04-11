# Healthcare Appointment System — Full Stack

A full-stack healthcare workflow system demonstrating the complete appointment lifecycle:

**Patient → Books Appointment → Admin Confirms → Doctor Processes → Diagnosis → Completed**

---

## Tech Stack

| Layer       | Technology                              |
|-------------|------------------------------------------|
| Backend     | ASP.NET Core (.NET 10), EF Core, JWT     |
| Database    | SQL Server 2022 (Docker)                 |
| Frontend    | React 18 + Vite, Axios, plain CSS        |
| Container   | Docker + Docker Compose                  |

---

## Quick Start (Docker)

```bash
docker compose up --build
```

| Service  | URL                          |
|----------|-------------------------------|
| Frontend | http://localhost:3000         |
| Backend (Swagger) | http://localhost:8080 |
| SQL Server | localhost:1433             |

> The API auto-migrates and seeds the database on startup.

---

## Demo Credentials

| Role    | Email                          | Password   |
|---------|-------------------------------|------------|
| Admin   | admin@healthcare.com           | Admin@123  |
| Doctor  | alice.smith@healthcare.com     | Doctor@123 |
| Doctor  | bob.johnson@healthcare.com     | Doctor@123 |
| Patient | carol.white@email.com          | Patient@123|
| Patient | david.brown@email.com          | Patient@123|

---

## Workflow

1. **Patient** logs in → Books an appointment (select doctor + time)
2. **Admin** logs in → Confirms or Cancels appointment
3. **Doctor** logs in → Starts appointment (Confirmed → InProgress)
4. **Doctor** → Adds medical record (diagnosis + notes) → Marks Completed
5. **Admin** → Views audit logs of all actions

---

## Appointment Status Transitions

```
Scheduled ──(Admin)──► Confirmed ──(Doctor)──► InProgress ──(Doctor)──► Completed
    │                      │
    └──────(Admin)──────────┴──────────────────────────────────────────► Cancelled
```

---

## Local Development (without Docker)

### Backend

```bash
cd HealthcareAppointmentSystem
dotnet run
```

Runs on: http://localhost:5092

### Frontend

```bash
cd frontend
npm install
npm run dev
```

Runs on: http://localhost:5173

Set `VITE_API_URL=http://localhost:5092` in `frontend/.env` for local dev.

---

## API Endpoints

| Method | Endpoint                          | Role          |
|--------|-----------------------------------|---------------|
| POST   | /api/auth/login                   | Public        |
| POST   | /api/auth/register                | Public        |
| GET    | /api/doctors                      | Authenticated |
| POST   | /api/appointments                 | Patient       |
| GET    | /api/appointments                 | All roles     |
| PATCH  | /api/appointments/{id}/status     | Admin/Doctor  |
| POST   | /api/medical-records              | Doctor        |
| GET    | /api/medical-records/{apptId}     | All roles     |
| GET    | /api/audit-logs                   | Admin         |


![Image](https://github.com/user-attachments/assets/fca856dd-b792-463b-98e2-1369aa25758c)
