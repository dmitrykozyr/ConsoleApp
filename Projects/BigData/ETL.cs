/*
    Большие данные не нужно целиком помещать в память приложения

    Нужно:
    - читать потоково
    - обрабатывать ограниченными пакетами
    - контролировать параллелизм
    - записывать данные средствами массовой загрузки СУБД


    Схема ETL-процесса (Extract, Transform, Load):

        Источник данных                 (API · CSV · Excel · Kafka · БД)
                ↓
        Extract — чтение                (Streaming · Batch Reading)
                ↓
        Transform — преобразование      (Mapping · Validation · Normalization)
                ↓
        Batch Processing                (Пакеты фиксированного размера)
                ↓
        Load — массовая запись          (SqlBulkCopy · PostgreSQL COPY)
                ↓
        Хранение и оптимизация          (Indexes · Partitioning · Archiving)


    Не загружать всё сразу
    Ограничивать потребление памяти размером пакета и буферов

    Разделять этапы
    Чтение, преобразование и запись должны иметь понятные границы
*/


// Вариант A. Потоковое чтение через IAsyncEnumerable
public class ExtractA
{
    public async IAsyncEnumerable<Order> GetOrdersAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(ct);

        await using var command = new SqlCommand("SELECT Id, Amount FROM Orders", connection);

        await using var reader = await command.ExecuteReaderAsync(ct);

        while (await reader.ReadAsync(ct))
        {
            yield return new Order
            {
                Id = reader.GetInt64(0),
                Amount = reader.GetDecimal(1)
            };
        }
    }

    // Использование
    // Потоковое чтение удерживает соединение и reader открытыми, пока перечисление не завершено
    // Не нужно выполнять параллельные запросы через то же соединение
    public void Main_()
    {
        await foreach (var order in GetOrdersAsync(ct))
        {
            await ProcessOrderAsync(order, ct);
        }
    }
}

// Вариант B. Пакетная загрузка
public class ExtractB
{
    // Для больших таблиц лучше выбирать следующую порцию по последнему обработанному ключу
    public async IAsyncEnumerable<Order> GetOrdersAsync([EnumeratorCancellation] CancellationToken ct = default)
    {
        const int batchSize = 10_000;
        long lastId = 0;

        while (true)
        {
            var batch = await dbContext.Orders
                .AsNoTracking()
                .Where(x => x.Id > lastId)
                .OrderBy(x => x.Id)
                .Take(batchSize)
                .ToListAsync(ct);

            if (batch.Count == 0)
                break;

            await ProcessBatchAsync(batch, ct);
            lastId = batch[^1].Id;
        }
    }
}


// На этом этапе данные приводятся к нужной модели, очищаются, валидируются и обогащаются
public class Transform
{
    public sealed class OrderTransformer
    {
        public OrderEntity Transform(OrderDto dto) => new()
        {
            ExternalId = dto.Id,
            Amount = Math.Round(dto.Amount, 2),
            CreatedAt = dto.CreatedAt.ToUniversalTime(),
            CustomerName = dto.CustomerName.Trim()
        };
    }

    // Использование
    var transformed = batch
        .Select(transformer.Transform)
        .ToList();
}


// Вариант A. SQL Server — SqlBulkCopy
public class LoadA
{
    public void SqlBulkCopy()
    {
        await using var connection = new SqlConnection(connectionString);
        await connection.OpenAsync(cancellationToken);

        using var bulkCopy = new SqlBulkCopy(connection)
        {
            DestinationTableName = "dbo.Orders",
            BatchSize = 10_000, // Размер порции, отправляемой за раз
            BulkCopyTimeout = 300
        };

        // Маппинг
        bulkCopy.ColumnMappings.Add("ExternalId", "ExternalId");
        bulkCopy.ColumnMappings.Add("Amount", "Amount");
        bulkCopy.ColumnMappings.Add("CustomerName", "CustomerName");

        // dataReader — потоковый источник строк, реализующий IDataReader, позволяет не собирать весь пакет в большой DataTable
        // WriteToServerAsync - асинхронная массовая запись
        await bulkCopy.WriteToServerAsync(dataReader, cancellationToken);
    }
}

// Вариант B. PostgreSQL — COPY через Npgsql
public class LoadB
{
    public void NpgsqlCopy()
    {
        await using var connection = new NpgsqlConnection(connectionString);
        await connection.OpenAsync(ct);

        await using var importer = await connection.BeginBinaryImportAsync(
            "COPY orders (external_id, amount, customer_name) FROM STDIN (FORMAT BINARY)",
            ct);

        foreach (var order in orders)
        {
            await importer.StartRowAsync(ct);
            await importer.WriteAsync(order.ExternalId,     NpgsqlTypes.NpgsqlDbType.Bigint, ct);
            await importer.WriteAsync(order.Amount,         NpgsqlTypes.NpgsqlDbType.Numeric, ct);
            await importer.WriteAsync(order.CustomerName,   NpgsqlTypes.NpgsqlDbType.Text, ct);
        }

        await importer.CompleteAsync(ct);
    }
}

// Вариант C. Параллельная пакетная обработка
public class LoadC
{
    // Нельзя использовать один экземпляр DbContext одновременно из нескольких потоков
    // Нужно создавать отдельный scope/context на операцию
    // Избыточный параллелизм может перегрузить БД и снизить общую производительность
    public void ParallelLoad()
    {
        await Parallel.ForEachAsync(
            batches,
            new ParallelOptions
            {
                MaxDegreeOfParallelism = 4,
                CancellationToken = cancellationToken
            },
            async (batch, token) =>
            {
                var transformed = batch
                    .Select(transformer.Transform)
                    .ToList();

                await bulkWriter.BulkInsertAsync(transformed, token);
            });
    }
}

// Вариант D. Pipeline через System.Threading.Channels
public class LoadD
{
    // Channel помогает развязать скорость чтения, преобразования и записи
    // Ограниченный канал создаёт backpressure: производитель ждёт, если потребители не успевают
    // Производителя и потребителей запускают согласованно, ошибки передают через завершение канала, а все фоновые задачи обязательно ожидают
    // Для нескольких consumers каждый получает собственные ресурсы доступа к БД
    public void ChannelsLoad()
    {
        var channel = Channel.CreateBounded<List<OrderDto>>(
            new BoundedChannelOptions(5)
            {
                FullMode = BoundedChannelFullMode.Wait
            });

        // Producer
        await foreach (var batch in ReadBatchesAsync(token))
        {
            await channel.Writer.WriteAsync(batch, token);
        }

        channel.Writer.Complete();

        // Consumer
        await foreach (var batch in channel.Reader.ReadAllAsync(token))
        {
            var transformed = batch.Select(transformer.Transform).ToList();

            await bulkWriter.BulkInsertAsync(transformed, token);
        }
    }
}


public class RangePartitioning
{
    // Партиционирование делит большую таблицу на части по ключу
    // Это помогает управлять историческими данными и может ускорить запросы, если СУБД исключает ненужные партиции

        CREATE TABLE orders
        (
            id BIGINT NOT NULL,
            created_at DATE NOT NULL,
            amount NUMERIC(18, 2)
        )
        PARTITION BY RANGE(created_at);

        CREATE TABLE orders_2025
        PARTITION OF orders
        FOR VALUES FROM('2025-01-01') TO('2026-01-01');

        CREATE TABLE orders_2026
        PARTITION OF orders
        FOR VALUES FROM('2026-01-01') TO('2027-01-01');


    // Запрос с фильтром по ключу партиционирования

        SELECT *
        FROM orders
        WHERE created_at >= DATE '2026-01-01'
          AND created_at <  DATE '2027-01-01';
}

public class PartitionFunction
{
    // Партиционирование не ускоряет автоматически любой запрос и не заменяет индексы
    // Нужно проверять планы выполнения

    CREATE PARTITION FUNCTION OrdersPartitionFunction(DATE)
    AS RANGE RIGHT FOR VALUES
    (
        '2025-01-01',
        '2026-01-01',
        '2027-01-01'
    );

        CREATE PARTITION SCHEME OrdersPartitionScheme
    AS PARTITION OrdersPartitionFunction
    ALL TO([PRIMARY]);

        CREATE TABLE dbo.Orders
    (
        Id BIGINT NOT NULL,
        CreatedAt DATE NOT NULL,
        Amount DECIMAL(18, 2)
    )
    ON OrdersPartitionScheme(CreatedAt);
}


public class StagingTables
{
    /*
        Данные сначала загружаются в промежуточную таблицы,
        а затем проверяются и переносятся в основные таблицы

            Внешний источник            (Файл, API или другая система)
                    ↓
            StagingOrders               (Сырые загруженные данные)
                    ↓
            Проверка и дедупликация     (Валидация, отбраковка, нормализация)
                    ↓
            Основная таблица Orders     (INSERT / UPDATE / UPSERT)
    */

    INSERT INTO Orders(Id, CreatedAt, Amount)
    SELECT Id, CreatedAt, Amount
    FROM StagingOrders;
}
