using AlertIntake.Api.Alertmanager.DTOs;
using AlertIntake.Api.Alertmanager.Mappers;
using AlertIntake.Api.Common.Mappers;
using AlertIntake.Application;
using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.Services;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddApplication();

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/alerts/alertmanager", (AlertmanagerWebhookRequestDto webhook, IAlertIntakeService intake, ILogger<Program> logger) =>
    {
        var outcome = intake.Intake(webhook.ToAlertBatch());

        if (outcome.TryPickT1(out var error, out var result))
        {
            return error.ToValidationProblem();
        }

        // counts only, never alert content
        logger.LogInformation(
            "Alert intake: {Created} created, {Duplicates} duplicates, {Ignored} ignored",
            result.Created, result.Duplicates, result.Ignored);

        return Results.Accepted();
    })
    .WithMetadata(new RequestSizeLimitAttribute(1_048_576));

app.Run();

public partial class Program;
