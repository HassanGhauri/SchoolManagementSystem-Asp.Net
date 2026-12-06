# School Management System API

ASP.NET Core Web API for the School Management System. It provides user login and management, classes, subjects, and attendance features for the Angular frontend in `School-Management-App-Angular`.

## Features

- JWT-based authentication and role-based authorization for principals, teachers, and students.
- User login and management.
- Class, student, teacher, and subject assignment.
- Attendance marking and attendance history.
- Entity Framework Core data access with a MySQL-compatible database.

All API routes use the `/sms` prefix. There is no Swagger/OpenAPI UI configured in the current project.

## Technology

| Component | Version / details |
| --- | --- |
| .NET SDK | 10.0 or later |
| ASP.NET Core target | .NET 10 (`net10.0`) |
| Entity Framework Core | 8.0.0 |
| MySQL EF Core provider | Pomelo.EntityFrameworkCore.MySql 8.0.0 |
| Database | MySQL-compatible server (connection string is configured by the developer) |
| Container images | .NET SDK 10.0 and ASP.NET runtime 10.0 |

The application targets .NET 10 even though its EF Core and Pomelo package references are 8.0.0. Keep this distinction in mind when installing EF tooling or changing package versions.

## Prerequisites

- .NET 10 SDK.
- A reachable MySQL-compatible database and a database/user for this application.
- Docker Desktop or Docker Engine, if running the API in a container.
- Optional: `dotnet-ef` 8.0.0 for applying the existing Entity Framework migrations.

## Configuration

The API reads its database connection string from `ConnectionStrings:DefaultConnection` and JWT settings from environment variables. For local development, create a `.env` file in this project directory:

```dotenv
JWT_KEY=replace_with_a_random_secret_at_least_32_bytes_long
JWT_ISSUER=SchoolManagementSystem
JWT_AUDIENCE=SchoolManagementSystem
JWT_DURATION=60

ConnectionStrings__DefaultConnection=Server=localhost;Port=3306;Database=school_management;User=your_user;Password=your_password;
```

Replace the database host, port, user, and password with values for your database. Use your provider's required TLS/SSL options when connecting to a managed database. Use a unique, strong `JWT_KEY` in each environment and keep `.env` out of source control. The repository ignores `.env`; do not commit real credentials or use example values as production secrets.

`JWT_DURATION` is the token lifetime in minutes. `JWT_ISSUER` and `JWT_AUDIENCE` must be the same values when issuing and validating tokens.

## Run locally

From this directory:

```sh
dotnet restore
dotnet build
dotnet run --urls http://localhost:10000
```

The API will listen at `http://localhost:10000`. This matches the Angular development environment's API base URL (`http://localhost:10000/sms`). The configured CORS policy permits `http://localhost:4200` and the deployed frontend origin listed in `Program.cs`.

The Visual Studio `http` launch profile uses `http://localhost:5164` instead. If you run with that profile, either change the frontend's development API URL to `http://localhost:5164/sms` or start the backend on port 10000 as shown above.

## Database migrations

The repository includes EF Core migrations in `Migrations/`. The API does not automatically apply migrations on startup. After configuring the database connection, install the matching EF command-line tool if needed and apply the migrations from this project directory:

```sh
dotnet tool install --global dotnet-ef --version 8.0.0
dotnet ef database update
```

If `dotnet-ef` is already installed at another version, update it to 8.0.0 with:

```sh
dotnet tool update --global dotnet-ef --version 8.0.0
```

## Run with Docker

Build the image from this project directory:

```sh
docker build -t school-management-api .
```

Create the `.env` file as described above, then start the container:

```sh
docker run --name school-management-api --env-file .env -p 10000:10000 school-management-api
```

The Dockerfile builds with the .NET 10 SDK image, publishes the API, and runs it on port `10000` using the .NET 10 ASP.NET runtime image. The `.dockerignore` excludes `.env` from the build context; `--env-file` passes the settings to the running container without baking them into the image.

The database must be reachable from inside the container. `localhost` inside the API container refers to that container, not your host machine. If the database is running on the host, use `host.docker.internal` as the database server name where supported. If it is in another container, use the database container's network/service name and attach both containers to the same Docker network. For a managed database, use its host and required connection options.

To stop and remove the API container:

```sh
docker stop school-management-api
docker rm school-management-api
```

Database migrations are not applied by the container startup command. Apply them separately using `dotnet ef database update` with a connection to the target database.

## API route overview

All routes below are relative to `/sms`. Protected routes require a valid JWT in the `Authorization: Bearer <token>` header.

| Area | Routes | Access |
| --- | --- | --- |
| Login | `POST /login` | Public |
| Users | `POST /user` | Public |
| Users | `GET /users`, `GET /user/{id}`, `PUT /user/{id}` | Authenticated |
| Users | `DELETE /user/{id}` | Principal |
| Classes | `GET /classes`, `GET /class/{id}` | Principal, teacher, or student |
| Classes | `POST /class`, `PUT /class/{id}`, `DELETE /class/{id}` | Principal |
| Class assignments | `POST /class/{classId}/add-student/{studentId}`, `POST /class/{classId}/add-teacher/{teacherId}`, `POST /class/{classId}/add-subject/{subjectId}` | Principal |
| Subjects | `GET /subjects`, `GET /subject/{id}` | Principal, teacher, or student |
| Subjects | `POST /subject`, `PUT /subject/{id}`, `DELETE /subject/{id}` | Principal |
| Attendance | `GET /class/{classId}/attendance?date=YYYY-MM-DD`, `PUT /class/{classId}/attendance` | Principal or that class's class teacher |
| Attendance | `GET /student/{studentId}/attendance` (optional `from` and `to` date query parameters) | Principal, teacher, or the student whose history is requested |

For example, after starting the API, log in with a user already present in the database:

```sh
curl -X POST http://localhost:10000/sms/login \
  -H "Content-Type: application/json" \
  -d '{"email":"your-user@example.com","password":"your-password"}'
```

Login returns a JWT that the frontend uses for protected requests.

## Frontend integration

Run the Angular app from `School-Management-App-Angular` using its README instructions. Its development API base URL is `http://localhost:10000/sms`. The API's CORS allowlist must include the frontend's origin; update the backend CORS configuration if you run the frontend from a different host or port.

## Troubleshooting

- **Database connection fails:** Confirm the database is running, the database exists, and the connection string is correct. From Docker, do not use `localhost` for a database running outside the API container.
- **JWT configuration errors:** Check that all four JWT environment variables are present and that the key is at least 32 bytes long.
- **Frontend reports a CORS error:** Confirm the frontend origin is permitted in the `AllowFrontend` policy in `Program.cs`.
- **Frontend cannot reach the API:** Confirm the API is listening on port `10000`, or update the Angular development API URL to match the port used by the backend.
- **Database tables are missing:** Apply the existing migrations with `dotnet ef database update`; the API does not migrate the database on startup.

## Security note

The current user controller contains temporary plain-text password storage and comparison. Do not use this authentication implementation with real user passwords or deploy it to production until password hashing and the related authentication flow are made secure.
