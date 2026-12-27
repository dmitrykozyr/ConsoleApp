namespace Education.Patterns;

// Outbox и Inbox — паттерны надёжной доставки сообщений между сервисами в распределённой архитектуре

// Гарантированно отправит сообщение в Kafka, RabbitMQ или другой брокер после изменения данных в БД
public class Outbox
{
    /*     
        Есть два микросервиса:
        - OrderService — создание заказов
        - PaymentService — оплата заказов

        Когда пользователь создаёт заказ:
        - OrderService сохраняет заказ в БД
        - OrderService отправляет событие OrderCreated в Kafka
        - PaymentService получает событие и начинает обработку оплаты     

        Что если заказ сохранится в БД, но Kafka будет недоступна?

        С Outbox Pattern вместо немедленной отправки в Kafka мы:
        - записываем событие в таблицу Orders и в OutboxMessages
        - Background Worker читает неотправленные сообщения
        - публикуем сообщение в Kafka / RabbitMQ
        - в таблице ставим флаг, что запись обработана
    */

    public class OutboxMessage
    {
        public Guid Id { get; set; }
        public string EventType { get; set; } = null!;
        public string Payload { get; set; } = null!;
        public DateTime CreatedAt { get; set; }
        public DateTime? ProcessedAt { get; set; }
        public string? Error { get; set; }

        // Кроме ID события, имени очереди в Kafka, куда положим сообщение,
        // можем передавать данные события в формате JSON, т.к. у разных событий разная структура
    }

    // Здесь НЕ отправляем сообщение в Kafka, только сохраняем его в БД
    //public async Task CreateOrderAsync(Order order, CancellationToken ct)
    //{
    //    await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);
    //    dbContext.Orders.Add(order);

    //    var orderCreatedEvent = new OrderCreatedEvent
    //    {
    //        OrderId = order.Id,
    //        Amount = order.Amount
    //    };

    //    var outboxMessage = new OutboxMessage
    //    {
    //        Id = Guid.NewGuid(),
    //        EventType = nameof(OrderCreatedEvent),
    //        Payload = JsonSerializer.Serialize(orderCreatedEvent),
    //        CreatedAt = DateTime.UtcNow
    //    };

    //    dbContext.OutboxMessages.Add(outboxMessage);
    //    await dbContext.SaveChangesAsync(ct);
    //    await transaction.CommitAsync(ct);
    //}


    // Фоновый сервис периодически проверяет таблицу Outbox и отправляет сообщения в брокер (упрощённый пример)
    //public class OutboxWorker : BackgroundService
    //{
    //    private readonly IServiceScopeFactory _scopeFactory;
    //    private readonly IKafkaProducer _producer;

    //    public OutboxWorker(IServiceScopeFactory scopeFactory, IKafkaProducer producer)
    //    {
    //        _scopeFactory = scopeFactory;
    //        _producer = producer;
    //    }

    //    protected override async Task ExecuteAsync(CancellationToken ct)
    //    {
    //        while (!ct.IsCancellationRequested)
    //        {
    //            using var scope = _scopeFactory.CreateScope();
    //            var db = scope.ServiceProvider.GetRequiredService<AppDbContext>();

    //            var messages = await db.OutboxMessages
    //                .Where(x => x.ProcessedAt == null)
    //                .OrderBy(x => x.CreatedAt)
    //                .Take(100)
    //                .ToListAsync(ct);

    //            foreach (var message in messages)
    //            {
    //                try
    //                {
    //                    await _producer.ProduceAsync(
    //                        message.EventType,
    //                        message.Payload,
    //                        ct);

    //                    message.ProcessedAt = DateTime.UtcNow;
    //                    message.Error = null;

    //                    await db.SaveChangesAsync(ct);
    //                }
    //                catch (Exception ex)
    //                {
    //                    message.Error = ex.Message;
    //                    await db.SaveChangesAsync(ct);
    //                }
    //            }

    //            await Task.Delay(TimeSpan.FromSeconds(5), ct);
    //        }
    //    }
    //}

}

// Гарантирует, что полученное сообщение не будет обработано повторно
public class Inbox
{
    /*
        Допустим, PaymentService получает сообщение OrderCreated из Kafka

        Он должен:
        - Получить сообщение
        - Проверить его
        - Создать платёж
        - Зафиксировать результат обработки

        Но Kafka может доставить одно сообщение несколько раз
    */

    public class InboxMessage
    {
        public Guid MessageId { get; set; }
        // Consumer нужен, т.к. одно событие могут получать несколько независимых микросервисов,
        // каждый сервис должен иметь собственную запись о факте обработки
        public string Consumer { get; set; } = null!;
        public DateTime ProcessedAt { get; set; }
    }


    // Запись Inbox и создание платежа находятся в одной транзакции
    // Если транзакция завершится ошибкой - обе операции откатятся
    // При повторной доставке сообщения вставка с тем же MessageId и Consumer нарушит уникальность, т.е. сообщение уже было обработано
    // В production вместо простого catch нужно распознавать конкретное нарушение уникальности,
    // например PostgreSQL SQLSTATE 23505, только тогда считать сообщение дубликатом
    // Другие ошибки должны приводить к повторной обработке или соответствующей обработке ошибок
    // После успешной фиксации транзакции consumer подтверждает сообщение брокеру
    //public async Task HandleAsync(OrderCreatedEvent message, Guid messageId, CancellationToken ct)
    //{
    //    await using var transaction = await dbContext.Database.BeginTransactionAsync(ct);

    //    var inboxMessage = new InboxMessage
    //    {
    //        MessageId = messageId,
    //        Consumer = "PaymentService",
    //        ProcessedAt = DateTime.UtcNow
    //    };

    //    dbContext.InboxMessages.Add(inboxMessage);

    //    dbContext.Payments.Add(new Payment
    //    {
    //        OrderId = message.OrderId,
    //        Amount = message.Amount
    //    });

    //    try
    //    {
    //        await dbContext.SaveChangesAsync(ct);
    //        await transaction.CommitAsync(ct);
    //    }
    //    catch (DbUpdateException)
    //    {
    //        await transaction.RollbackAsync(ct);

    //        // Нужно проверить, что причина ошибки — нарушение уникальности Inbox
    //        throw;
    //    }
    //}


}
