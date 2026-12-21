# ghlearning-aspire-nats-sample

[![.NET](https://github.com/gordon-hung/ghlearning-aspire-nats-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-aspire-nats-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-aspire-nats-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-aspire-nats-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-aspire-nats-sample)

**English** | [繁體中文](README.zh-TW.md)

A .NET Aspire sample that shows the main **NATS** messaging patterns with the Aspire NATS client integration (`Aspire.NATS.Net`, built on NATS.Net v2). The integration registers an `INatsConnection` and wires up health checks, logging and telemetry. The Aspire app host starts a NATS server container and two services: a client that publishes and a service that subscribes.

## Tech stack

- .NET 11 / ASP.NET Core Web API
- Aspire 17 (`Aspire.Hosting.Nats`, `Aspire.NATS.Net`)
- NATS.Net 2 (`NATS.Client.Core`)
- xUnit and NSubstitute

## Messaging patterns

| Client endpoint | Subject | Subscribers in `ServiceApp` | Pattern |
|---|---|---|---|
| `POST /publish` | `aspire.nats.sample.publish` | `NatsBackgroundService`, `NatsBroadcastBackgroundService` | Publish/subscribe (fan-out) |
| `POST /group` | `aspire.nats.sample.group` | `NatsGroupABackgroundService` (queue group `…group.a`), `NatsGroupBBackgroundService` (queue group `…group.b`) | Queue groups (load balancing within each group) |
| `POST /request` | `aspire.nats.sample.reply` | `NatsReplyBackgroundService` | Request/reply |
| — | `aspire.nats.sample.*` | `NatsBroadcastBackgroundService` | Wildcard subscription |

Every subscriber logs the received message as JSON; the reply service also sends it back with a new `ReceiveToken`.

## Project structure

| Project | Responsibility |
|---|---|
| `Aspire.NatsSample.AppHost` | Aspire app host. Adds the `Nats` server and both services with `AddDotnetProject`. |
| `Aspire.NatsSample.ServiceDefaults` | Shared Aspire defaults: OpenTelemetry, health checks, service discovery and resilience. |
| `Aspire.NatsSample.ClientApp` | Web API that publishes and sends requests through `INatsConnection`. |
| `Aspire.NatsSample.ServiceApp` | Hosts the subscriber background services. |
| `Aspire.NatsSample.ClientApp.UnitTest` / `ServiceApp.UnitTest` | Unit tests with a substituted `INatsConnection`. No NATS server is needed. |

## Getting started

Prerequisites: [.NET 11 SDK](https://dotnet.microsoft.com/download) and a container runtime such as Docker Desktop.

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project Aspire.NatsSample.AppHost
```

Then call the client with `Aspire.NatsSample.ClientApp/AspireNatsSample.ClientApp.http` or `/swagger`, and watch the `ServiceApp` logs in the Aspire dashboard.

## For AI agents

See [AGENTS.md](AGENTS.md) for repository conventions and commands.
