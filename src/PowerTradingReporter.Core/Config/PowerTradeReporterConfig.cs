using System;
using System.Collections.Generic;
using System.ComponentModel.DataAnnotations;
using System.Text;

namespace PowerTradeReporter.Core.Config;

/// <summary>
/// Container for all the project's configuration settings
/// </summary>
public sealed class PowerTradeReporterConfig
{

    /// <summary>
    /// Path the CSV extracts are written to. Created on start-up if missing.
    /// </summary>
    [Required(AllowEmptyStrings = false,
        ErrorMessage = "No output folder found! Set Config:OutputPath or pass --o <path> or --outputPath <path>.")]
    public string OutputPath { get; set; } = string.Empty;

    /// <summary>
    /// Minutes between trade extracts.
    /// </summary>
    [Range(1, 1_440, ErrorMessage = "Config:IntervalMinutes must be between 1 and 1440!")]
    public int IntervalMinutes { get; set; } = 60;

    /// <summary>
    /// Extra attempts made when the trading system fails. 0 disables retries.
    /// </summary>
    [Range(0, 10)]
    public int MaxRetryAttempts { get; set; } = 3;

    /// <summary>
    /// Maximum delay between retries in seconds.
    /// </summary>
    [Range(0.0, 60.0)]
    public double ExtractMaxDelaySeconds { get; set; } = 30.0;

    /// <summary>
    /// Timezone used for periods and file names. 
    /// </summary>
    [Required(AllowEmptyStrings = false)]
    public string Timezone { get; set; } = "Europe/London";

    public TimeSpan IntervalMinutesSpan => TimeSpan.FromMinutes(IntervalMinutes);
}
