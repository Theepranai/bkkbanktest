# Architecture & Design Overview (`webapi`)

This project is built on **ASP.NET Core Minimal API (.NET 8.0)** using a **Feature-Mirrored Clean Architecture** alongside enterprise messaging and caching services.

---

## Architectural Layers & Feature Mirroring

```text
Domain/                             # Pure business entities & contracts
├── Users/                          # User entity & IUserRepository contract
└── Weather/                        # WeatherForecast entity

Application/                        # Use Cases, DTOs & Event definitions
└── Users/                          # UserService, UserDtos, UserEvents

Infrastructure/                     # Persistence, Messaging & Caching
├── Users/                          # InMemoryUserRepository, JsonPlaceholderUserService
├── Caching/                        # RedisCacheService (IDistributedCache)
└── Messaging/                      # Kafka & RabbitMQ Producers & Consumers
    ├── Kafka/                      # KafkaProducerService & KafkaConsumerHostedService
    └── RabbitMQ/                   # RabbitMQPublisher & RabbitMQConsumerHostedService

Endpoints/                          # Minimal API Presentation layer
├── UserEndpoints.cs                # /users, /users/{id}, /external/users
└── WeatherEndpoints.cs             # /weatherforecast
```

---

## Technical Integrations

### 1. Redis Cache
- **Pattern**: Cache-Aside for `GET /users` and `GET /users/{id}` with 5-minute TTL.
- **Invalidation**: Clears collection (`users:all`) and item keys (`users:{id}`) on `POST`, `PUT`, and `DELETE`.

### 2. Apache Kafka
- **Role**: Event streaming log.
- **Producer**: Publishes `UserEvent` to topic `user-events`.
- **Consumer**: Hosted `BackgroundService` listening on consumer group `webapi-user-consumer-group`.

### 3. RabbitMQ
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
