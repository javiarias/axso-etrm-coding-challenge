# PowerTradeReporter
## Overview
A simple .NET service that, given a period of X minutes, will write the aggregated hourly power position (in Europe/London time) built from the provided `PowerService.dll` on startup and every X minutes onwards.

## How to use

```bash
dotnet build
dotnet test # Runs provided unit tests

dotnet run --project src/PowerTradeReporter.Console
```
Parameters come from the command line interface (prioritized) or `appsettings.json`:

| CLI | Config | Description |
|---|---|---|
| `-o PATH` / `--outputPath PATH` | `Config:OutputPath` | Output folder for the app's generated logs and CSVs. A relative path is resolved against the executable's folder  |
| `-i N` / `--intervalMinutes N` | `Config:IntervalMinutes` | Minutes between extracts (1–1440) |
| `-d N` / `--delaySecondsMax N` | `Config:ExtractMaxDelaySeconds` | Maximum delay in seconds between extraction retries (0.0-60.0) |
| `-m N` / `--maxAttempts` | `Config:MaxAttempts` | Maximum number of attempts to extract data before giving up (0-10). 0 disables retries. |

## Layout

```
libs/netstandard2.0/        Provided PowerService.dll
src/
  PowerTradeReporter.Console/   Console host
  PowerTradeReporter.Core/      Aggregation and extraction, CSV writing, options, composition root
  PowerTradeReporter.Worker/    Hosts the background service, scheduling, logging with SeriLog
tests/IntradayReport.Tests/ xUnit, with Moq to facilitate some testing
```

## Logging

Serilog writes to the console and to `logs/PowerTradeReport.log` next to the executable. The `Serilog:MinimumLevel` section of `appsettings.json` allows for controlling which levels are reported. Timestamps use the host's local time, though file names and other internal dates used always use London time.

## Notes: Daylight Savings Time
PowerService.dll provides one extra extract and one less extract when DST is implemented or reverted (a doubled 1 AM extract when an hour is added in autumn, a missing 1 AM extract when an hour is removed in spring). In the cast of autumn, both 1 AM slots are logged normally with no distinction other than their order. This is intentional as I'd rather stick to the formatting required by the instructions than alter it with some sort of identifier to differentiate both 1 AM extracts.

## Notes: Two extracts with the same timestamp
Much like above, rather than alter filenames to fit this possibility (appending _1, _2, etc. to the filename if one already exists), I'd rather stick to the instructions. So, if a new extract has the same filename as one that already exists, it overwrites the oldest one, BUT logs the issue.
