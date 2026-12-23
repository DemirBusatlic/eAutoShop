using eAutoShop.Worker.Interfaces;
using eAutoShop.Worker.Services;
using eAutoShop.Services.Database;
using Microsoft.EntityFrameworkCore;
using RabbitMQ.Client;

var builder = Host.CreateApplicationBuilder(args);

builder.Services.AddScoped<IGenerateProductReportService, GenerateProductReportService>();
builder.Services.AddScoped<IEmailService, EmailService>();

builder.Services.AddSingleton<IConnectionFactory>(_ =>
{
    var hostName = Environment.GetEnvironmentVariable("RABBITMQ_HOST");
    var userName = Environment.GetEnvironmentVariable("RABBITMQ_USERNAME");
    var password = Environment.GetEnvironmentVariable("RABBITMQ_PASSWORD");
    var portValue = Environment.GetEnvironmentVariable("RABBITMQ_PORT");

    if (string.IsNullOrWhiteSpace(hostName) || string.IsNullOrWhiteSpace(userName) || string.IsNullOrWhiteSpace(password) || !int.TryParse(portValue, out var port) || port < 1 || port > 65535)
    {
        throw new InvalidOperationException("RabbitMQ konfiguracija nije ispravna. " + "Provjerite RABBITMQ_HOST, RABBITMQ_PORT, " + "RABBITMQ_USERNAME i RABBITMQ_PASSWORD.");
    }

    return new ConnectionFactory
    {
        HostName = hostName,
        Port = port,
        UserName = userName,
        Password = password,
        RequestedHeartbeat = TimeSpan.FromSeconds(60),
        AutomaticRecoveryEnabled = true
    };
});

builder.Services.AddSingleton<RabbitMQService>();
builder.Services.AddHostedService<RabbitMqListener>();
builder.Services.AddHostedService<PasswordResetEmailListener>();

var connectionString = builder.Configuration.GetConnectionString("DefaultConnection");

builder.Services.AddDbContext<AutoShopContext>(options => options.UseSqlServer(connectionString));

var host = builder.Build();
host.Run();