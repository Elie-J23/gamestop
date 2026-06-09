using GameStop.Models;
using Microsoft.Data.SqlClient;

namespace GameStop.Services;

public class SqlProcessingRepository : IProcessingRepository
{
    private readonly string _connectionString;
    private readonly ILogger<SqlProcessingRepository> _logger;

    public SqlProcessingRepository(IConfiguration configuration, ILogger<SqlProcessingRepository> logger)
    {
        _connectionString = configuration.GetConnectionString("AzureSql")
            ?? throw new InvalidOperationException("ConnectionStrings:AzureSql is missing.");
        _logger = logger;
    }

    public async Task SaveProcessedAsync(ProcessingStatusRecord record, CancellationToken cancellationToken = default)
    {
        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        const string sql = """
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ProcessingEvents' AND xtype='U')
            BEGIN
                CREATE TABLE ProcessingEvents
                (
                    EventId UNIQUEIDENTIFIER NOT NULL PRIMARY KEY,
                    EventType NVARCHAR(200) NOT NULL,
                    Source NVARCHAR(200) NOT NULL,
                    Status NVARCHAR(100) NOT NULL,
                    ResultMessage NVARCHAR(1000) NULL,
                    CreatedUtc DATETIME2 NOT NULL,
                    ProcessedUtc DATETIME2 NOT NULL
                )
            END

            MERGE ProcessingEvents AS target
            USING (SELECT @EventId AS EventId) AS source
            ON target.EventId = source.EventId
            WHEN MATCHED THEN
                UPDATE SET
                    EventType = @EventType,
                    Source = @Source,
                    Status = @Status,
                    ResultMessage = @ResultMessage,
                    CreatedUtc = @CreatedUtc,
                    ProcessedUtc = @ProcessedUtc
            WHEN NOT MATCHED THEN
                INSERT (EventId, EventType, Source, Status, ResultMessage, CreatedUtc, ProcessedUtc)
                VALUES (@EventId, @EventType, @Source, @Status, @ResultMessage, @CreatedUtc, @ProcessedUtc);
            """;

        await using var command = new SqlCommand(sql, connection);
        command.Parameters.AddWithValue("@EventId", record.EventId);
        command.Parameters.AddWithValue("@EventType", record.EventType);
        command.Parameters.AddWithValue("@Source", record.Source);
        command.Parameters.AddWithValue("@Status", record.Status);
        command.Parameters.AddWithValue("@ResultMessage", (object?)record.ResultMessage ?? DBNull.Value);
        command.Parameters.AddWithValue("@CreatedUtc", record.CreatedUtc);
        command.Parameters.AddWithValue("@ProcessedUtc", record.ProcessedUtc);

        await command.ExecuteNonQueryAsync(cancellationToken);
    }

    public async Task<IReadOnlyList<ProcessingStatusRecord>> GetRecentAsync(int count = 50, CancellationToken cancellationToken = default)
    {
        var results = new List<ProcessingStatusRecord>();

        await using var connection = new SqlConnection(_connectionString);
        await connection.OpenAsync(cancellationToken);

        var sql = $"""
            IF NOT EXISTS (SELECT * FROM sysobjects WHERE name='ProcessingEvents' AND xtype='U')
            BEGIN
                SELECT TOP 0
                    CAST(NULL AS UNIQUEIDENTIFIER) AS EventId,
                    CAST(NULL AS NVARCHAR(200)) AS EventType,
                    CAST(NULL AS NVARCHAR(200)) AS Source,
                    CAST(NULL AS NVARCHAR(100)) AS Status,
                    CAST(NULL AS NVARCHAR(1000)) AS ResultMessage,
                    CAST(NULL AS DATETIME2) AS CreatedUtc,
                    CAST(NULL AS DATETIME2) AS ProcessedUtc
            END
            ELSE
            BEGIN
                SELECT TOP ({count})
                    EventId,
                    EventType,
                    Source,
                    Status,
                    ResultMessage,
                    CreatedUtc,
                    ProcessedUtc
                FROM ProcessingEvents
                ORDER BY ProcessedUtc DESC
            END
            """;

        await using var command = new SqlCommand(sql, connection);
        await using var reader = await command.ExecuteReaderAsync(cancellationToken);

        while (await reader.ReadAsync(cancellationToken))
        {
            results.Add(new ProcessingStatusRecord
            {
                EventId = reader.GetGuid(0),
                EventType = reader.GetString(1),
                Source = reader.GetString(2),
                Status = reader.GetString(3),
                ResultMessage = reader.IsDBNull(4) ? null : reader.GetString(4),
                CreatedUtc = reader.GetDateTime(5),
                ProcessedUtc = reader.GetDateTime(6)
            });
        }

        return results;
    }
}
