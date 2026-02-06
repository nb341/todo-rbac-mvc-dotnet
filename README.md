# Task Management System

A secure, full-stack Task Management System built with ASP.NET Core MVC, Entity Framework Core, and SQL Server. Features role-based access control (RBAC), JWT authentication, and a responsive UI with TailwindCSS.

## Table of Contents

- [Overview](#overview)
- [Features](#features)
- [Architecture](#architecture)
- [Data Model](#data-model)
- [Access Control](#access-control)
- [Setup Instructions](#setup-instructions)
- [API Documentation](#api-documentation)
- [Testing](#testing)
- [Future Considerations](#future-considerations)

## Overview

This application provides a secure task management system with:
- **Role-Based Access Control (RBAC)** with three roles: Owner, Admin, Viewer
- **2-Level Organization Hierarchy** for multi-tenant support
- **JWT Authentication** for secure API access
- **Audit Logging** for tracking all user actions
- **Responsive Dashboard** with dark mode support
- **Drag-and-Drop** task board for easy status management

## Features

### Core Features
- User authentication (Login/Register) with JWT tokens
- Task CRUD operations with permission checks
- Kanban-style task board with drag-and-drop
- Task filtering by category, priority, and status
- Real-time task statistics and charts
- Comprehensive audit logging

### Bonus Features
- Dark/Light mode toggle (persisted to localStorage)
- Task completion visualization with Chart.js
- Keyboard shortcuts:
  - `Ctrl+N` - New task
  - `Ctrl+D` - Toggle dark mode
  - `Esc` - Close modals

## Architecture

```
todoRefresher/
├── Authorization/           # Custom authorization handlers and policies
│   ├── CustomAuthorizationPolicyProvider.cs
│   ├── JwtCookieMiddleware.cs
│   ├── PermissionRequirement.cs
│   ├── RequirePermissionAttribute.cs
│   └── RoleRequirement.cs
├── Configuration/           # Configuration classes
│   └── JwtSettings.cs
├── Controllers/             # MVC and API controllers
│   ├── Api/
│   │   ├── AuthApiController.cs
│   │   ├── AuditLogApiController.cs
│   │   └── TasksApiController.cs
│   ├── AuthController.cs
│   ├── AuditLogController.cs
│   └── DashboardController.cs
├── Data/                    # Database context and seeding
│   ├── ApplicationDbContext.cs
│   └── DatabaseSeeder.cs
├── Models/
│   ├── DTOs/               # Data Transfer Objects
│   │   ├── AuthDTOs.cs
│   │   ├── AuditLogDTOs.cs
│   │   └── TaskDTOs.cs
│   └── Entities/           # EF Core entities
│       ├── AuditLog.cs
│       ├── Organization.cs
│       ├── Permission.cs
│       ├── Role.cs
│       ├── TaskItem.cs
│       ├── User.cs
│       └── UserPermission.cs
├── Services/               # Business logic services
│   ├── AuditService.cs
│   ├── AuthService.cs
│   ├── CurrentUserService.cs
│   └── TaskService.cs
├── Tests/                  # Unit tests
│   ├── AuthenticationTests.cs
│   ├── RbacTests.cs
│   └── TaskServiceTests.cs
├── Views/                  # Razor views
│   ├── Auth/
│   ├── AuditLog/
│   ├── Dashboard/
│   └── Shared/
├── docker-compose.yml      # Docker configuration for SQL Server
├── appsettings.json        # Application configuration
└── Program.cs              # Application entry point
```

## Data Model

### Entity Relationship Diagram

```
┌─────────────────┐       ┌─────────────────┐
│  Organization   │       │      User       │
├─────────────────┤       ├─────────────────┤
│ Id (PK)         │       │ Id (PK)         │
│ Name            │◄──────│ OrganizationId  │
│ Description     │       │ Username        │
│ ParentOrgId(FK)─┼──┐    │ Email           │
│ CreatedAt       │  │    │ PasswordHash    │
│ UpdatedAt       │  │    │ FirstName       │
│ IsActive        │  │    │ LastName        │
└────────┬────────┘  │    │ Role            │
         │           │    │ CreatedAt       │
         └───────────┘    │ UpdatedAt       │
                          │ LastLoginAt     │
                          │ IsActive        │
                          └────────┬────────┘
                                   │
                    ┌──────────────┼──────────────┐
                    ▼              │              ▼
         ┌─────────────────┐      │   ┌─────────────────┐
         │    TaskItem     │      │   │    AuditLog     │
         ├─────────────────┤      │   ├─────────────────┤
         │ Id (PK)         │      │   │ Id (PK)         │
         │ Title           │      │   │ UserId (FK)     │
         │ Description     │      │   │ Action          │
         │ Status          │      │   │ EntityType      │
         │ Priority        │      │   │ EntityId        │
         │ Category        │      │   │ Details         │
         │ DueDate         │      │   │ IpAddress       │
         │ DisplayOrder    │      │   │ UserAgent       │
         │ CreatedByUserId │◄─────┘   │ Timestamp       │
         │ AssignedToUserId│          │ Success         │
         │ OrganizationId  │          │ ErrorMessage    │
         │ CreatedAt       │          └─────────────────┘
         │ UpdatedAt       │
         │ CompletedAt     │
         │ IsDeleted       │
         └─────────────────┘
```

### Entities

| Entity | Description |
|--------|-------------|
| **Organization** | Supports 2-level hierarchy (parent/child). Users belong to organizations. |
| **User** | System users with username, email, password hash, and role assignment. |
| **TaskItem** | Tasks with title, description, status, priority, category, and due dates. |
| **AuditLog** | Tracks all user actions for security and compliance. |
| **UserPermission** | Optional explicit permission assignments beyond role-based. |

### Enums

```csharp
// Roles (hierarchical)
enum Role { Viewer = 0, Admin = 1, Owner = 2 }

// Task Status
enum TaskStatus { Todo, InProgress, Review, Done }

// Task Priority
enum TaskPriority { Low, Medium, High, Urgent }

// Task Category
enum TaskCategory { Work, Personal, Shopping, Health, Finance, Education, Other }
```

## Access Control

### Role Hierarchy

```
Owner (highest)
  └── Can manage users and organizations
  └── Can view all tasks across org hierarchy
  └── Inherits all Admin permissions

Admin
  └── Can create, edit, delete tasks in organization
  └── Can view audit logs
  └── Can view all tasks in their organization
  └── Inherits all Viewer permissions

Viewer (lowest)
  └── Can view own tasks
  └── Can view tasks assigned to them
  └── Can edit tasks assigned to them
```

### Permission Matrix

| Permission | Viewer | Admin | Owner |
|------------|--------|-------|-------|
| TaskRead | ✓ | ✓ | ✓ |
| TaskListOwn | ✓ | ✓ | ✓ |
| TaskCreate | ✗ | ✓ | ✓ |
| TaskUpdate | ✗ | ✓ | ✓ |
| TaskDelete | ✗ | ✓ | ✓ |
| TaskListOrganization | ✗ | ✓ | ✓ |
| TaskListAll | ✗ | ✗ | ✓ |
| AuditLogRead | ✗ | ✓ | ✓ |
| UserManage | ✗ | ✗ | ✓ |
| OrganizationManage | ✗ | ✗ | ✓ |

### JWT Integration

1. User logs in with credentials
2. Server validates and generates JWT with claims:
   - User ID, username, email
   - Role
   - Organization ID
   - Permissions array
3. JWT stored in HTTP-only cookie for MVC views
4. API requests can use Bearer token in Authorization header
5. Custom middleware extracts JWT from cookie for MVC authentication

## Setup Instructions

### Prerequisites

- .NET 8.0 SDK
- Docker Desktop (for SQL Server)
- Git

### 1. Clone the Repository

```bash
git clone <repository-url>
cd todoRefresher
```

### 2. Start SQL Server with Docker

```bash
docker-compose up -d
```

This starts SQL Server on port 1433 with:
- SA Password: `YourStrong@Passw0rd`
- Database: `TaskManagementDb`

### 3. Configure Environment

The default configuration in `appsettings.json` works with Docker:

```json
{
  "ConnectionStrings": {
    "DefaultConnection": "Server=localhost,1433;Database=TaskManagementDb;User Id=sa;Password=YourStrong@Passw0rd;TrustServerCertificate=True;MultipleActiveResultSets=true"
  },
  "JwtSettings": {
    "SecretKey": "YourSuperSecretKeyThatIsAtLeast32CharactersLong!@#$%",
    "Issuer": "TaskManagementSystem",
    "Audience": "TaskManagementUsers",
    "ExpirationInMinutes": 60
  }
}
```

**Important:** Change the `SecretKey` in production!

### 4. Run the Application

```bash
dotnet restore
dotnet run
```

The application will:
1. Apply database migrations automatically
2. Seed sample data (organizations, users, tasks)
3. Start on https://localhost:5001 (or http://localhost:5000)

### 5. Demo Accounts

| Role | Username | Password |
|------|----------|----------|
| Owner | owner | Password123! |
| Admin | admin | Password123! |
| Viewer | viewer | Password123! |

## API Documentation

### Authentication Endpoints

#### POST /api/auth/login
Authenticate user and receive JWT token.

**Request:**
```json
{
  "usernameOrEmail": "admin",
  "password": "Password123!",
  "rememberMe": false
}
```

**Response:**
```json
{
  "success": true,
  "message": "Login successful",
  "token": "eyJhbGciOiJIUzI1NiIs...",
  "expiresAt": "2024-01-22T12:00:00Z",
  "user": {
    "id": 2,
    "username": "admin",
    "email": "admin@acme.com",
    "fullName": "Jane Admin",
    "role": "Admin",
    "organizationId": 2,
    "permissions": ["TaskRead", "TaskCreate", "TaskUpdate", "TaskDelete", "AuditLogRead"]
  }
}
```

#### POST /api/auth/register
Register a new user.

#### GET /api/auth/me
Get current user profile (requires authentication).

### Task Endpoints

All task endpoints require authentication.

#### GET /api/tasks
List accessible tasks (scoped to role/org).

**Query Parameters:**
- `status` - Filter by status (Todo, InProgress, Review, Done)
- `priority` - Filter by priority (Low, Medium, High, Urgent)
- `category` - Filter by category
- `searchTerm` - Search in title/description
- `page` - Page number (default: 1)
- `pageSize` - Items per page (default: 20)

**Response:**
```json
{
  "tasks": [
    {
      "id": 1,
      "title": "Implement authentication",
      "description": "Set up JWT authentication",
      "status": "Done",
      "priority": "High",
      "category": "Work",
      "dueDate": "2024-01-20T00:00:00Z",
      "createdByUserName": "Jane Admin",
      "assignedToUserName": "Bob Viewer",
      "canEdit": true,
      "canDelete": true
    }
  ],
  "totalCount": 12,
  "page": 1,
  "pageSize": 20,
  "totalPages": 1
}
```

#### POST /api/tasks
Create a new task (requires TaskCreate permission).

**Request:**
```json
{
  "title": "New Feature",
  "description": "Implement new feature",
  "status": "Todo",
  "priority": "High",
  "category": "Work",
  "dueDate": "2024-02-01",
  "assignedToUserId": 3
}
```

#### PUT /api/tasks/{id}
Update a task (if permitted).

#### DELETE /api/tasks/{id}
Delete a task (soft delete, if permitted).

#### PATCH /api/tasks/{id}/status
Update task status only.

**Request:**
```json
{
  "status": "InProgress"
}
```

#### POST /api/tasks/reorder
Reorder tasks (for drag-and-drop).

**Request:**
```json
{
  "tasks": [
    { "taskId": 1, "displayOrder": 0, "status": "InProgress" },
    { "taskId": 2, "displayOrder": 1 },
    { "taskId": 3, "displayOrder": 2 }
  ]
}
```

#### GET /api/tasks/stats
Get task statistics.

**Response:**
```json
{
  "totalTasks": 12,
  "todoCount": 3,
  "inProgressCount": 4,
  "reviewCount": 2,
  "doneCount": 3,
  "overdueCount": 1,
  "completionPercentage": 25.0,
  "byCategory": { "Work": 8, "Personal": 4 },
  "byPriority": { "High": 3, "Medium": 5, "Low": 4 }
}
```

### Audit Log Endpoints

Requires Admin or Owner role.

#### GET /api/audit-log
Get audit logs with filtering.

**Query Parameters:**
- `action` - Filter by action type
- `entityType` - Filter by entity type
- `fromDate` - Start date
- `toDate` - End date
- `page`, `pageSize` - Pagination

## Testing

### Run Tests

```bash
dotnet test
```

### Test Coverage

- **RbacTests** - Tests role hierarchy and permission inheritance
- **AuthenticationTests** - Tests login, registration, token generation
- **TaskServiceTests** - Tests task CRUD with access control

## Future Considerations

### Security Enhancements
- JWT refresh tokens for seamless session extension
- CSRF protection for form submissions
- Rate limiting for API endpoints
- Password complexity requirements
- Account lockout after failed attempts

### Performance Improvements
- RBAC caching for permission checks
- Redis session storage for scalability
- Database query optimization
- Response caching for read-heavy endpoints

### Feature Additions
- Advanced role delegation (custom roles)
- Email notifications for task assignments
- Task comments and attachments
- Recurring tasks
- Bulk task operations
- Export functionality (CSV, PDF)
- Mobile app with push notifications

### Architecture Improvements
- Microservices architecture for scale
- Event sourcing for audit trail
- CQRS pattern for complex queries
- API versioning
- OpenAPI/Swagger documentation

---

## License

This project is created for educational/evaluation purposes.
