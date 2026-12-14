using AlertIntake.AnalysisWorkflow;
using AlertIntake.Api.Alertmanager.DTOs;
using AlertIntake.Api.Alertmanager.Mappers;
using AlertIntake.Api.Common.Mappers;
using AlertIntake.Api.Incidents.Mappers;
using AlertIntake.Api.Logs.Mappers;
using AlertIntake.Application;
using AlertIntake.Application.Alerts;
using AlertIntake.Application.Alerts.Services;
using AlertIntake.Application.Incidents.Services;
using AlertIntake.Application.Logs;
using AlertIntake.Application.Logs.DTOs;
using AlertIntake.Application.Logs.Services;
using AlertIntake.Infrastructure;
using Microsoft.AspNetCore.Mvc;

var builder = WebApplication.CreateBuilder(args);

// Add services to the container.
// Learn more about configuring OpenAPI at https://aka.ms/aspnet/openapi
builder.Services.AddOpenApi();
builder.Services.AddApplication();
builder.Services.AddOptions<LogOptions>().BindConfiguration(LogOptions.SectionName);
builder.Services.AddInfrastructure(builder.Configuration);
builder.Services.AddAnalysisWorkflow(builder.Configuration);

var app = builder.Build();

// Configure the HTTP request pipeline.
if (app.Environment.IsDevelopment())
{
    app.MapOpenApi();
}

app.UseHttpsRedirection();

app.MapPost("/alerts/alertmanager", (AlertmanagerWebhookRequestDto webhook, IAlertIntakeService alertIntakeService, ILogger<Program> logger) =>
    {
        var outcome = alertIntakeService.Intake(webhook.ToAlertBatch());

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

app.MapGet("/alerts", (IIncidentQueryService incidentQueryService) =>
    Results.Ok(incidentQueryService.GetAll().Select(incident => incident.ToResponse())));

app.MapGet("/alerts/{id:guid}", (Guid id, IIncidentQueryService incidentQueryService) =>
{
    var outcome = incidentQueryService.GetById(id);

    if (outcome.TryPickT1(out var error, out var incident))
    {
        return error.ToNotFoundProblem();
    }

    return Results.Ok(incident.ToDetailsResponse());
});

// parameters are nullable so that a missing value gets our validation error with a code
app.MapGet("/logs", async (string? service, string? environment, DateTimeOffset? at, ILogRetrievalService logRetrievalService, CancellationToken cancellationToken) =>
{
    var outcome = await logRetrievalService.GetAsync(new GetLogsDto(service ?? string.Empty, environment, at ?? default), cancellationToken).ConfigureAwait(false);

    if (outcome.TryPickT1(out var error, out var result))
    {
        return error.ToLogsProblem();
    }

    return Results.Ok(result.ToResponse());
});

app.Run();

public partial class Program;
