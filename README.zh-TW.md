# ghlearning-aspire-nats-sample

[![.NET](https://github.com/gordon-hung/ghlearning-aspire-nats-sample/actions/workflows/dotnet.yml/badge.svg)](https://github.com/gordon-hung/ghlearning-aspire-nats-sample/actions/workflows/dotnet.yml) [![Ask DeepWiki](https://deepwiki.com/badge.svg)](https://deepwiki.com/gordon-hung/ghlearning-aspire-nats-sample) [![codecov](https://codecov.io/gh/gordon-hung/ghlearning-aspire-nats-sample/graph/badge.svg)](https://codecov.io/gh/gordon-hung/ghlearning-aspire-nats-sample)

[English](README.md) | **繁體中文**

這是一個 .NET Aspire 範例，使用 Aspire NATS 用戶端整合（`Aspire.NATS.Net`，建構於 NATS.Net v2）示範 **NATS** 的主要訊息模式。此整合會註冊 `INatsConnection`，並自動設定健康檢查、記錄與遙測。Aspire app host 會啟動 NATS 伺服器容器與兩個服務：負責發佈的 client，以及負責訂閱的 service。

## 技術堆疊

- .NET 11 / ASP.NET Core Web API
- Aspire 17（`Aspire.Hosting.Nats`、`Aspire.NATS.Net`）
- NATS.Net 2（`NATS.Client.Core`）
- xUnit 與 NSubstitute

## 訊息模式

| Client 端點 | Subject | `ServiceApp` 中的訂閱者 | 模式 |
|---|---|---|---|
| `POST /publish` | `aspire.nats.sample.publish` | `NatsBackgroundService`、`NatsBroadcastBackgroundService` | 發佈/訂閱（扇出） |
| `POST /group` | `aspire.nats.sample.group` | `NatsGroupABackgroundService`（queue group `…group.a`）、`NatsGroupBBackgroundService`（queue group `…group.b`） | Queue group（群組內負載平衡） |
| `POST /request` | `aspire.nats.sample.reply` | `NatsReplyBackgroundService` | 請求/回覆 |
| — | `aspire.nats.sample.*` | `NatsBroadcastBackgroundService` | 萬用字元訂閱 |

每個訂閱者都會以 JSON 記錄收到的訊息；回覆服務還會附上新的 `ReceiveToken` 回傳。

## 專案結構

| 專案 | 職責 |
|---|---|
| `Aspire.NatsSample.AppHost` | Aspire app host。加入 `Nats` 伺服器，並以 `AddDotnetProject` 加入兩個服務。 |
| `Aspire.NatsSample.ServiceDefaults` | 共用的 Aspire 預設：OpenTelemetry、健康檢查、服務探索與韌性。 |
| `Aspire.NatsSample.ClientApp` | 透過 `INatsConnection` 發佈與送出請求的 Web API。 |
| `Aspire.NatsSample.ServiceApp` | 承載各訂閱者背景服務。 |
| `Aspire.NatsSample.ClientApp.UnitTest` / `ServiceApp.UnitTest` | 以模擬的 `INatsConnection` 進行單元測試，不需要 NATS 伺服器。 |

## 開始使用

前置需求：[.NET 11 SDK](https://dotnet.microsoft.com/download) 與容器執行環境（例如 Docker Desktop）。

```bash
dotnet restore
dotnet build
dotnet test
dotnet run --project Aspire.NatsSample.AppHost
```

接著用 `Aspire.NatsSample.ClientApp/AspireNatsSample.ClientApp.http` 或 `/swagger` 呼叫 client，並在 Aspire 儀表板查看 `ServiceApp` 的記錄。

## 給 AI 代理

儲存庫慣例與指令請見 [AGENTS.md](AGENTS.md)。
