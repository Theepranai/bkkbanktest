using FluentValidation;
using webapi.Application.Users;
using webapi.Domain.Users;
using webapi.Endpoints;
using webapi.Infrastructure.Caching;
using webapi.Infrastructure.Messaging.Kafka;
using webapi.Infrastructure.Messaging.RabbitMQ;
using webapi.Infrastructure.Users;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
builder.Services.AddEndpointsApiExplorer();
builder.Services.AddSwaggerGen();
builder.Services.AddHealthChecks();

// Register FluentValidation Validators
builder.Services.AddValidatorsFromAssemblyContaining<UserInputValidator>();

// Register Repositories & Application Services
builder.Services.AddSingleton<IUserRepository, InMemoryUserRepository>();
builder.Services.AddTransient<IUserService, UserService>();

// Register External HTTP Client
builder.Services.AddHttpClient<JsonPlaceholderUserService>(client =>
{
    client.BaseAddress = new Uri("https://jsonplaceholder.typicode.com/");
});

// Register Redis Cache
builder.Services.AddStackExchangeRedisCache(options =>
{
    options.Configuration = builder.Configuration.GetConnectionString("Redis") ?? "localhost:6379";
    options.InstanceName = builder.Configuration["RedisCache:InstanceName"] ?? "webapi_";
});
builder.Services.AddSingleton<ICacheService, RedisCacheService>();

// Register Kafka Producer & Consumer Hosted Service
builder.Services.AddSingleton<IKafkaProducerService, KafkaProducerService>();
builder.Services.AddHostedService<KafkaConsumerHostedService>();

// Register RabbitMQ Publisher & Consumer Hosted Service
builder.Services.AddSingleton<IRabbitMQPublisher, RabbitMQPublisher>();
builder.Services.AddHostedService<RabbitMQConsumerHostedService>();

var app = builder.Build();

// Seed initial external users into repository
using (var scope = app.Services.CreateScope())
{
    var externalUserService = scope.ServiceProvider.GetRequiredService<JsonPlaceholderUserService>();
    var userRepository = scope.ServiceProvider.GetRequiredService<IUserRepository>();
    try
    {
        var externalUsers = await externalUserService.GetUsersAsync();
        foreach (var user in externalUsers)
        {
            userRepository.Add(new UserInput(
                user.Name,
                user.Username,
                user.Email,
                user.Phone,
                user.Website
            ));
        }
    }
    catch
    {
        // Ignore seed failure if external API is unreachable
    }
}

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.UseSwagger();
    app.UseSwaggerUI();
}
else
{
    app.UseHttpsRedirection();
}

app.UseHealthChecks("/health");

// Map Endpoints using extension modules
app.MapUserEndpoints();
app.MapWeatherEndpoints();

app.Run();
