using System.Collections;
using System.Data;
using System.Data.Common;
using System.Diagnostics.CodeAnalysis;
using MenuMint.Data;

namespace MenuMint.Tests.Fakes;

// A fake ADO.NET database. The REAL repositories and the REAL Dapper run on top of it:
// every command is recorded (SQL + parameters) and answered with what the test queued.
// No SQL Server is needed, so these are true unit tests.
public sealed class FakeDatabase : IDbConnectionFactory
{
    private readonly Queue<object?> _answers = new();

    public List<ExecutedCommand> Commands { get; } = new();
    public bool Committed { get; set; }

    public ExecutedCommand Single => Commands.Count == 1
        ? Commands[0]
        : throw new InvalidOperationException($"Expected 1 command but {Commands.Count} ran.");

    /// <summary>Next SELECT returns these result sets.</summary>
    public FakeDatabase Rows(params DataTable[] tables) { _answers.Enqueue(tables); return this; }

    /// <summary>Next INSERT/UPDATE/DELETE affects this many rows.</summary>
    public FakeDatabase Affects(int rows) { _answers.Enqueue(rows); return this; }

    /// <summary>Next scalar query returns this value.</summary>
    public FakeDatabase Scalar(object? value) { _answers.Enqueue(value); return this; }

    public IDbConnection CreateConnection() => new FakeConnection(this);

    internal object? Run(FakeCommand command)
    {
        Commands.Add(new ExecutedCommand(command.CommandText,
            command.Parameters.Cast<DbParameter>().ToDictionary(
                p => p.ParameterName.TrimStart('@'),
                p => p.Value == DBNull.Value ? null : p.Value,
                StringComparer.OrdinalIgnoreCase),
            command.Transaction is not null));

        return _answers.Count > 0
            ? _answers.Dequeue()
            : throw new InvalidOperationException("No answer was queued for: " + command.CommandText);
    }
}

public sealed record ExecutedCommand(string Sql, IReadOnlyDictionary<string, object?> Parameters, bool InTransaction)
{
    public object? this[string name] => Parameters[name];
}

// Builds a result set from objects: one column per property
public static class Table
{
    public static DataTable Of<T>(params T[] rows)
    {
        var table = new DataTable();
        var properties = typeof(T).GetProperties();

        foreach (var p in properties)
            table.Columns.Add(p.Name, Nullable.GetUnderlyingType(p.PropertyType) ?? p.PropertyType);

        foreach (var row in rows)
            table.Rows.Add(properties.Select(p => p.GetValue(row) ?? DBNull.Value).ToArray());

        return table;
    }
}

internal sealed class FakeConnection : DbConnection
{
    private readonly FakeDatabase _db;
    private ConnectionState _state = ConnectionState.Closed;

    public FakeConnection(FakeDatabase db) => _db = db;

    [AllowNull] public override string ConnectionString { get; set; } = "fake";
    public override string Database => "Fake";
    public override string DataSource => "Fake";
    public override string ServerVersion => "1.0";
    public override ConnectionState State => _state;

    public override void Open() => _state = ConnectionState.Open;
    public override void Close() => _state = ConnectionState.Closed;
    public override void ChangeDatabase(string databaseName) { }

    protected override DbTransaction BeginDbTransaction(IsolationLevel level) => new FakeTransaction(this, _db);
    protected override DbCommand CreateDbCommand() => new FakeCommand(_db) { Connection = this };
}

internal sealed class FakeTransaction : DbTransaction
{
    private readonly FakeDatabase _db;

    public FakeTransaction(DbConnection connection, FakeDatabase db) { DbConnection = connection; _db = db; }

    protected override DbConnection DbConnection { get; }
    public override IsolationLevel IsolationLevel => IsolationLevel.ReadCommitted;
    public override void Commit() => _db.Committed = true;
    public override void Rollback() { }
}

internal sealed class FakeCommand : DbCommand
{
    private readonly FakeDatabase _db;

    public FakeCommand(FakeDatabase db) => _db = db;

    [AllowNull] public override string CommandText { get; set; } = "";
    public override int CommandTimeout { get; set; }
    public override CommandType CommandType { get; set; } = CommandType.Text;
    public override bool DesignTimeVisible { get; set; }
    public override UpdateRowSource UpdatedRowSource { get; set; }
    protected override DbConnection? DbConnection { get; set; }
    protected override DbTransaction? DbTransaction { get; set; }
    protected override DbParameterCollection DbParameterCollection { get; } = new FakeParameters();

    public override int ExecuteNonQuery() => Convert.ToInt32(_db.Run(this));
    public override object? ExecuteScalar() => _db.Run(this);
    protected override DbDataReader ExecuteDbDataReader(CommandBehavior behavior) =>
        new DataTableReader((DataTable[])_db.Run(this)!);

    public override void Cancel() { }
    public override void Prepare() { }
    protected override DbParameter CreateDbParameter() => new FakeParameter();
}

internal sealed class FakeParameter : DbParameter
{
    public override DbType DbType { get; set; }
    public override ParameterDirection Direction { get; set; } = ParameterDirection.Input;
    public override bool IsNullable { get; set; }
    [AllowNull] public override string ParameterName { get; set; } = "";
    public override int Size { get; set; }
    [AllowNull] public override string SourceColumn { get; set; } = "";
    public override bool SourceColumnNullMapping { get; set; }
    public override object? Value { get; set; }
    public override void ResetDbType() { }
}

internal sealed class FakeParameters : DbParameterCollection
{
    private readonly List<DbParameter> _items = new();

    public override int Count => _items.Count;
    public override object SyncRoot => _items;
    public override int Add(object value) { _items.Add((DbParameter)value); return _items.Count - 1; }
    public override void AddRange(Array values) { foreach (var v in values) Add(v!); }
    public override void Clear() => _items.Clear();
    public override bool Contains(object value) => _items.Contains((DbParameter)value);
    public override bool Contains(string value) => IndexOf(value) >= 0;
    public override void CopyTo(Array array, int index) => ((ICollection)_items).CopyTo(array, index);
    public override IEnumerator GetEnumerator() => _items.GetEnumerator();
    public override int IndexOf(object value) => _items.IndexOf((DbParameter)value);
    public override int IndexOf(string parameterName) => _items.FindIndex(p => p.ParameterName == parameterName);
    public override void Insert(int index, object value) => _items.Insert(index, (DbParameter)value);
    public override void Remove(object value) => _items.Remove((DbParameter)value);
    public override void RemoveAt(int index) => _items.RemoveAt(index);
    public override void RemoveAt(string parameterName) => RemoveAt(IndexOf(parameterName));
    protected override DbParameter GetParameter(int index) => _items[index];
    protected override DbParameter GetParameter(string parameterName) => _items[IndexOf(parameterName)];
    protected override void SetParameter(int index, DbParameter value) => _items[index] = value;
    protected override void SetParameter(string parameterName, DbParameter value) => _items[IndexOf(parameterName)] = value;
}