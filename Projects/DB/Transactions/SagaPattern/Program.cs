#region SAGA

/*
    Используется, когда транзакция разносится на несколько независимых микросервисов, у каждого из которых своя БД
    Если на каком-то шаге произошла ошибка, Saga должна запустить компенсирующие транзакции

    ХОРЕОГРАФИЯ
        Каждый сервис реагирует на событие неудачи и самостоятельно запускает компенсирующую операцию
        - 2–3 простых шага
        - сервисы должны быть максимально автономными

            public async Task CreateOrder()
            {
                await repository.CreateOrder();

                await eventBus.Publish(new OrderCreated());
            }

            public async Task Handle(OrderCreated message)
            {
                var success = await paymentService.Pay();

                if (success)
                    await eventBus.Publish(new PaymentCompleted());
                else
                    await eventBus.Publish(new PaymentFailed());
            }

            public async Task Handle(PaymentCompleted message)
            {
                await deliveryService.CreateDelivery();
            }

    ОРКЕСТРАЦИЯ (предпочтиетельно)
        Координатор знает, что оплата уже прошла, а доставка не удалась, и запускает конкретные компенсации
        - много шагов и ветвлений
        - процесс имеет много ошибок и компенсаций
        - сложный бизнес-процесс с таймаутами, повторами и состояниями

            public async Task Execute()
            {
                await orderService.CreateOrder();

                await paymentService.Pay();

                try
                {
                    await deliveryService.CreateDelivery();
                }
                catch
                {
                    await paymentService.Refund();
                    await orderService.CancelOrder();
                }
            }
*/

#endregion

#region MassTransit

    /*
	    MassTransit
		    Позволяет:
		    - отправлять/принимать сообщения
		    - обрабатывать события
		    - работать с Kafka/RabbitMQ, Retry, Saga и другие механизмы, не работая напрямую с низкоуровневым API брокера

		    Для этого используется State Machine (Автомат состояний)
		    Опишем логику: Если пришло событие А — сделай Б и перейди в состояние В
		    - пакеты MassTransit, MassTransit.AspNetCore
		    - провайдер БД (EntityFrameworkCore для хранения состояния саги)
		    - Описание состояний и данных (Saga State) - сага должна помнить, на каком этапе она находится
		      Если придет 1000 заказов одновременно, MassTransit по CorrelationId поймет,
		      какой ответ от платежной системы относится к какому заказу
		      Если сервер упадет посреди оплаты, после перезагрузки сага прочитает свое состояние из БД и продолжит с того же места
		    - логику OrderStateMachine легко читать и изменять без кучи вложенных if

		    Не заменяет очереди, а работает поверх них, предоставляя удобный API
		    .NET App → MassTransit → RabbitMQ
    */

#endregion

//var builder = WebApplication.CreateBuilder(args);

//builder.Services.AddMassTransit(configurator =>
//{
//    // Добавляем сагу
//    configurator.AddSagaStateMachine<OrderStateMachine, OrderSagaState>()
//        .InMemoryRepository();

//    configurator.UsingRabbitMq((context, cfg) =>
//    {
//        cfg.ConfigureEndpoints(context);
//    });
//});


//var app = builder.Build();
//app.MapGet("/", () => "Hello World!");
//app.Run();
