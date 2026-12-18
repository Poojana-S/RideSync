# RideSync – Real-Time Ride-Hailing Dispatch & Live Tracking System

RideSync is a **.NET 10** console application and **Microsoft SQL Server** (`RideSyncDB`) ride-hailing dispatch and live tracking system built with a layered architecture (`Entity`, `DAO`, `Service`, `Analytics`, `Exceptions`, `Util`, and `Console UI`) and an automated **NUnit** test suite (`41` passing unit tests).

---

## Features

- **Live Dashboard (Concurrent + Auto-Refresh)**
  - Fetches riders with `Requested` trips and `Online` drivers concurrently using `Task.WhenAll` on independent SQL connections.
  - Auto-refreshes every 3 seconds using `PeriodicTimer` and `CancellationTokenSource` until a key is pressed.
- **Manage Rider / Manage Driver / Manage Vehicle (CRUD)**
  - Create/Register, Update, Delete, Get By ID, and Get All operations with input and foreign-key validation.
  - Update and Delete menus display existing records before prompting for an ID.
- **Ride Matching & Trip Lifecycle**
  - Preset pickup zone selection (matching seeded driver coordinates) plus custom latitude/longitude input.
  - Region-based Haversine lookup (`10.0` km search radius) showing available `Online` drivers in the pickup area.
  - Pessimistic concurrency control (`IsolationLevel.Serializable` with `UPDLOCK, ROWLOCK`) when claiming a driver.
  - Guided flow: Request Ride → Generate Trip → Display Nearby Drivers → Select Driver → Confirm Match → Auto-Start Trip, plus Complete Trip and Cancel Trip.
- **Automatic Fare Calculation & Fare Polymorphism**
  - `CompleteTrip` calculates the fare automatically from elapsed duration (`50.00 + elapsedMinutes * 10.00`, minimum 1 minute) using `FareStrategy`:
    - `SurgeFareStrategy` (`1.5x`) when fewer than 3 drivers are `Online`
    - `StandardFareStrategy` (`1.0x`) otherwise
  - Standalone Fare Polymorphism demonstration in the main menu.
- **In-Memory Analytics (LINQ)**
  - Drivers by status (`Online` / `Offline` / `OnTrip`)
  - Trip count by zone (displays available zones before selecting a zone ID)
  - Stale driver detection based on last location ping age
  - Low-supply zone detection (`< 5` online drivers, showing available zones first)

---

## Tech Stack

- **Runtime:** .NET 10 (`net10.0`)
- **Database:** Microsoft SQL Server (`Microsoft.Data.SqlClient`)
- **Configuration:** `Microsoft.Extensions.Configuration.Json` (`appsettings.json`)
- **Testing:** NUnit (`RideSync.Tests` with `MockRideSyncDao` — 41 tests passing)

---

## Project Structure

```text
RideSync/
├── RideSync.slnx
├── README.md
├── RideSync/
│   ├── Dao/
│   │   ├── IRideSyncDao.cs
│   │   └── RideSyncDaoImpl.cs
│   ├── Database/
│   │   └── Queries.sql
│   ├── Entity/
│   │   ├── Driver.cs
│   │   ├── FareStrategy.cs
│   │   ├── LocationPing.cs
│   │   ├── Rating.cs
│   │   ├── Rider.cs
│   │   ├── Trip.cs
│   │   ├── Vehicle.cs
│   │   └── Zone.cs
│   ├── Exceptions/
│   │   ├── DriverNotFoundException.cs
│   │   └── NoDriversAvailableException.cs
│   ├── Main/
│   │   └── MainModule.cs
│   ├── Service/
│   │   ├── IRideSyncAnalytics.cs
│   │   ├── IRideSyncService.cs
│   │   ├── RideSyncAnalyticsImpl.cs
│   │   └── RideSyncServiceImpl.cs
│   ├── Util/
│   │   ├── DBConnection.cs
│   │   └── PropertyUtil.cs
│   ├── Program.cs
│   ├── appsettings.json
│   └── RideSync.csproj
├── RideSync.Tests/
│   ├── MockRideSyncDao.cs
│   ├── RideSyncTests.cs
│   └── RideSync.Tests.csproj
└── Screenshots/
    ├── App/
    └── Jira/
```

---

## Setup & Running

### 1. Database Setup
1. Open SQL Server Management Studio (SSMS) or `sqlcmd`.
2. Run [`RideSync/Database/Queries.sql`](RideSync/Database/Queries.sql) to create `RideSyncDB`, tables (`Riders`, `Vehicles`, `Drivers`, `LocationPing`, `Trips`, `Ratings`), constraints, indexes, and sample seed data (`200` location pings).
3. Update the connection string in [`RideSync/appsettings.json`](RideSync/appsettings.json) to match your SQL Server instance:
   ```json
   {
     "ConnectionStrings": {
       "RideSyncDB": "Server=YOUR_SERVER;Database=RideSyncDB;Trusted_Connection=True;TrustServerCertificate=True;"
     }
   }
   ```

### 2. Run the Application
```powershell
dotnet run --project RideSync/RideSync.csproj
```

### 3. Run Unit Tests
Tests use `MockRideSyncDao` and run without requiring a live SQL Server connection:
```powershell
dotnet test RideSync.Tests/RideSync.Tests.csproj
```

---

## Console Menu Overview

1. **Live Dashboard** — Concurrent auto-refreshing view of requested riders and online drivers
2. **Manage Rider** — Create, Update, Delete, Get By ID, Get All Riders
3. **Manage Driver** — Register, Update Status, Delete, Get By ID, Get All Drivers
4. **Manage Vehicle** — Create, Update, Delete, Get By ID, Get All Vehicles
5. **Ride Matching** — Request Ride (guided match + confirm + auto-start), Match Driver, Confirm Match, Start Trip, Complete Trip (auto-calculated fare), Cancel Trip, Display Trips
6. **Analytics** — Drivers by Status, Trip Count by Zone, Stale Drivers, Low Supply Zones (`< 5` online drivers)
7. **Fare** — Fare Polymorphism demonstration (`StandardFareStrategy` vs `SurgeFareStrategy`)
0. **Exit**

---

## Application & Database Screenshots

### Database ER Diagram (`RideSyncDB`)
![RideSyncDB ER Diagram](Screenshots/App/ER%20Diagram.png)

### Seeded Table Verification (`LocationPing`: 200 rows)
![Verify Seeded Tables](Screenshots/App/Verify%20Tables.png)

### Live Auto-Refreshing Dispatch Dashboard
![Live Dashboard](Screenshots/App/Live%20Dashboard.png)

### In-Memory LINQ Analytics
![RideSync Analytics](Screenshots/App/Analytics.png)

### Fare Strategy Polymorphism Demonstration
![Fare Polymorphism](Screenshots/App/Fare.png)

### Automated Unit Test Results (41/41 Passing in Test Explorer)
![NUnit Test Results](Screenshots/App/Test%20Case.png)

---

## Agile Sprint Plan & Jira Board (`Nov 16 – Dec 11, 2026`)

| Sprint | Dates | Focus | Story Points | Status |
|---|---|---|---|---|
| **Sprint 1** | Nov 16 – Nov 18 | Database Schema, Seeding & Verification | 11 | Done |
| **Sprint 2** | Nov 19 – Nov 25 | Domain Entities & Polymorphic Fare Model | 13 | Done |
| **Sprint 3** | Nov 26 – Dec 2 | Service Contracts, Exceptions, Analytics & Concurrency | 26 | Done |
| **Sprint 4** | Dec 3 – Dec 11 | ADO.NET Connectivity, Console UI, Testing & Docs | 37 | Done |

### Epics Overview
![Jira Epics](Screenshots/Jira/Epics.png)

<details>
<summary>Sprint Backlog & Completed Board Screenshots (Sprints 1–4)</summary>

#### Sprint 1 (Nov 16 – Nov 18)
![Sprint 1 Backlog](Screenshots/Jira/Sprint%201.png)
![Sprint 1 Completed Board](Screenshots/Jira/Sprint%201%20Completed.png)

#### Sprint 2 (Nov 19 – Nov 25)
![Sprint 2 Backlog](Screenshots/Jira/Sprint%202.png)
![Sprint 2 Completed Board](Screenshots/Jira/Sprint%202%20Completed.png)

#### Sprint 3 (Nov 26 – Dec 2)
![Sprint 3 Backlog](Screenshots/Jira/Sprint%203.png)
![Sprint 3 Completed Board](Screenshots/Jira/Sprint%203%20Completed.png)

#### Sprint 4 (Dec 3 – Dec 11)
![Sprint 4 Backlog](Screenshots/Jira/Sprint%204.png)
![Sprint 4 Completed Board](Screenshots/Jira/Sprint%204%20Completed.png)

</details>
