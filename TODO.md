# TODO - Real-time Processing System (GameStop MVC)

- [x] Update `GameStop.csproj` with required packages (Azure Storage Queues, SignalR client/server helpers, SQL client if needed).
- [x] Add configuration sections to `appsettings.json` for Azure SQL, Azure Storage, and Azure Function.
- [x] Create models for processing requests and status tracking.
- [x] Create service interfaces and implementations:
  - [x] Queue service (Azure Storage Queue)
  - [x] SQL persistence service (Azure SQL)
  - [x] Azure Function notifier service
- [x] Add SignalR hub for real-time status broadcasting.
- [x] Add background hosted service for queue polling and processing.
- [x] Add `ProcessingController` with submit and dashboard endpoints.
- [x] Add `Views/Processing/Index.cshtml` dashboard with SignalR live updates.
- [x] Update `Program.cs` for DI registrations, hosted service, and SignalR endpoint mapping.
- [ ] Build and validate compilation.
- [x] Update TODO progress.
