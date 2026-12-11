using System.Data;
using Microsoft.Data.SqlClient;

namespace MenuMint.Data;

public class SqlConnectionFactory : IDbConnectionFactory
{
    private readonly string _connectionString;
    private readonly SqlRetryLogicBaseProvider _retry;

    public SqlConnectionFactory(IConfiguration configuration)
    {
        _connectionString = configuration.GetConnectionString("DefaultConnection")
            ?? throw new InvalidOperationException("Connection string 'DefaultConnection' is missing from appsettings.json.");

        // A paused Azure SQL (serverless) database answers the first login with a "not available" error
        // while it wakes up. These retries make that first request wait instead of failing.
        _retry = SqlConfigurableRetryFactory.CreateExponentialRetryProvider(new SqlRetryLogicOption
        {
            NumberOfTries = 7,
            DeltaTime = TimeSpan.FromSeconds(3),
            MaxTimeInterval = TimeSpan.FromSeconds(20),
            TransientErrors = new[] { 40613, 40197, 40501, 49918, 49919, 49920, 10928, 10929, 10053, 10054, 10060 }
        });
    }

    public IDbConnection CreateConnection() =>
        new SqlConnection(_connectionString) { RetryLogicProvider = _retry };
}