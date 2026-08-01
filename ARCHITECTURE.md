# Architecture & Design Overview (`webapi`)

This project is built on **ASP.NET Core Minimal API (.NET 8.0)** using a **Feature-Mirrored Clean Architecture** alongside enterprise messaging, caching, and validation services.

---

## Architectural Layers & Feature Mirroring

```text
Domain/                             # Pure business entities & contracts
├── Users/                          # User entity & IUserRepository contract
└── Weather/                        # WeatherForecast entity

Application/                        # Use Cases, DTOs, Validators & Event definitions
└── Users/                          # UserService, UserDtos, UserInputValidator, UserEvents

Infrastructure/                     # Persistence, Messaging & Caching
├── Users/                          # InMemoryUserRepository, JsonPlaceholderUserService
├── Caching/                        # RedisCacheService (IDistributedCache)
└── Messaging/                      # Kafka & RabbitMQ Producers & Consumers
    ├── Kafka/                      # KafkaProducerService & KafkaConsumerHostedService
    └── RabbitMQ/                   # RabbitMQPublisher & RabbitMQConsumerHostedService

Endpoints/                          # Minimal API Presentation layer
├── Filters/                        # IEndpointFilter middleware filters
│   └── ValidationFilter.cs         # Generic FluentValidation EndpointFilter
├── UserEndpoints.cs                # /users, /users/{id}, /external/users
└── WeatherEndpoints.cs             # /weatherforecast
```

---

## Technical Integrations

### 1. Request Validation (FluentValidation)
- **Framework**: `FluentValidation` coupled with a generic ASP.NET Core `IEndpointFilter` (`ValidationFilter<T>`).
- **Mechanism**: Intercepts `POST /users` and `PUT /users/{userId:long}` requests to validate `UserInput` DTO models.
- **Error Response**: Returns standardized HTTP 400 `ValidationProblem` responses with property-level error messages when validation rules fail.

### 2. Redis Cache
- **Pattern**: Cache-Aside for `GET /users` and `GET /users/{id}` with 5-minute TTL.
- **Invalidation**: Clears collection (`users:all`) and item keys (`users:{id}`) on `POST`, `PUT`, and `DELETE`.

### 3. Apache Kafka
- **Role**: Event streaming log.
- **Producer**: Publishes `UserEvent` to topic `user-events`.
- **Consumer**: Hosted `BackgroundService` listening on consumer group `webapi-user-consumer-group`.

### 4. RabbitMQ
- **Role**: Message queuing broker.
- **Publisher**: Publishes persistent messages to topic exchange `user-exchange`.
- **Consumer**: Hosted `BackgroundService` bound to queue `webapi-user-queue` matching routing keys `user.#`.

---

## Running Infrastructure Locally

Start Redis, RabbitMQ, and Kafka containers via Docker:

```bash
docker compose up -d
```

- **RabbitMQ Management Dashboard**: `http://localhost:15672` (Credentials: `guest` / `guest`)
- **Redis Port**: `6379`
- **Kafka Broker Port**: `9092`

---

## Build & Run

```bash
dotnet build
dotnet run
```
