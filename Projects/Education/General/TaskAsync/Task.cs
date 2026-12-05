namespace Education;

public class Tasks
{
    #region Разница между Task.Delay и Thread.Sleep

        /*
						        Thread.Sleep		Task.Delay (ПРЕДПОЧТИТЕЛЬНО)
	        Что блокирует		Поток (thread)		Ничего (освобождает поток)
	        Возвращает			void				Task
	        Можно await			Нет					Да
	        Асинхронность		❌ Блокирующий		✅ Неблокирующий
	        Где уместен			Синхронный код,		Асинхронный код (UI, ASP.NET, сервисы)
						        консоль, тесты
        */

    #endregion

    #region Разница между Task.WaitAll и Thread.WhenAll

    /*
        Task.WaitAll():

            - синхронный - блокирует вызывающий поток, пока все переданные задачи не завершатся
            - используется, когда необходимо синхронно дождаться завершения задач, например, в консольных приложениях или методах,
              где асинхронное выполнение не требуется

        Task.WhenAll():

            - асинхронный - возвращает задачу, которая завершится, когда все переданные задачи завершатся,
              позволяет продолжать выполнение кода в вызывающем потоке, не блокируя его
            - лучше использовать в асинхронных методах и контекстах, где важно не блокировать поток,
              например, в веб-приложениях или в UI-приложениях


	                            WaitAll	                            WhenAll
        Тип	                    Синхронный	                        Асинхронно ожидаемая операция
        Блокирует поток	        Да	                                Нет при использовании await
        Возвращает	            void	                            Task
        Исключения	            AggregateException	                При await обычно выбрасывается одно из исключений
        Несколько ошибок	    Доступны через AggregateException	Все ошибки доступны через Task.Exception
    */

    static void Main_1()
        {
            Task task1 = Task.Run(() =>
            {
                // выполнение задачи 1
            });

            Task task2 = Task.Run(() =>
            {
                // выполнение задачи 2
            });

            // Блокирует поток до завершения обеих задач
            Task.WaitAll(task1, task2);
        }

        static async Task Main_2()
        {
            Task task1 = Task.Run(() =>
            {
                // выполнение задачи 1
            });

            Task task2 = Task.Run(() =>
            {
                // выполнение задачи 2
            });

            // Не блокирует поток, ждет завершения задач асинхронно
            await Task.WhenAll(task1, task2);
        }

        // Task.WhenAll не запускает задачи самостоятельно
        // Он объединяет уже созданные задачи в одну ожидаемую операцию
        static async Task Main_3()
        {
            Task t1 = Task.Run(() => throw new Exception("Error 1"));
            Task t2 = Task.Run(() => throw new Exception("Error 2"));

            try
            {
                await Task.WhenAll(t1, t2);
            }
            catch (Exception ex)
            {
                Console.WriteLine(ex.Message);

                // Все исключения:
                Console.WriteLine(t1.Exception);
                Console.WriteLine(t2.Exception);
            }
        }

    #endregion

    #region Task и ValueTask

        public Task<int> GetUserId_1()
        {
            return Task.FromResult(123);
        }

        public static ValueTask<int> GetUserId_2()
        {
            return new ValueTask<int>(123);
        }

        /*
           Используй ValueTask, если:
           - метод вызывается очень часто
           - большая часть вызовов завершается синхронно
           - измерения показывают, что аллокации Task влияют на производительность

            // Получение данных из кеша
            public ValueTask<User?> GetUserAsync(int id)
		    {
                // Пользователь есть в кеше — возвращаем готовый результат без создания Task
			    if (_cache.TryGetValue(id, out User? user))
			    {
				    return ValueTask.FromResult(user);
			    }

                // Пользователя нет — возвращаем ValueTask, оборачивающий Task запроса к БД
			    return new ValueTask<User?>(GetFromDatabaseAsync(id));
		    }

		    private async Task<User?> GetFromDatabaseAsync(int id) =>
			    await _dbContext.Users.FirstOrDefaultAsync(x => x.Id == id);
       */
   
    #endregion

    public static void Main_()
    {
        //General_();
        //Task_();
        //MethodsWithArguments_();
        //Continuation_();
        //ContinuationTask_();
        //ReturnDataFromTask_();
        //ReturnDataFromTask_2_();
        //CallExceptionInTask_();
        //CancelTask_();
        //Cancellation_();
        //CancellationToken_();
        //CancellationTokenSource_();
        //CancelParallelOperations_();
        //Checked_();
        //TaskFactory_();
        //TaskFactory_2_();
        //WaitAll_();
        //Factory_();
        //Lambda_();
        //Parallel_();
        //For_();
        //ForEach_();
        //InsertedTasks_();
        //TasksArray_();
        //ParallelClass_();
        //ParallelFor_();
        //ParallelForEach_();
        //BreakCycle_();
    }

    public static void General_()
    {
        /*
            Task использует пул потоков, но не всегда, иногда может не использовать отдельный поток
            Task.Run ставит работу в очередь ThreadPool. Поток может быть уже существующим

            Ресурсы, связанные с Task, освобождаются автоматически сборщиком мусора
            В классе Task реализуется интерфейс IDisposable

            Задача получения результата блокирует вызывающий код, пока результат не будет вычислен
            при синхронном ожидании через .Result или .Wait(),
            а await не блокирует поток
        */

        static void F1()
        {
            for (int count = 0; count < 5; count++)
            {
                Thread.Sleep(500);
            }
        }

        // Создание Task
        var task1 = new Task(F1);
        var task2 = new Task(F1);

        // Запуск Task
        task1.Start();

        // Ожидание завершения Task
        task1.Wait();

        // Ожидание завершения нескольких Task
        Task.WaitAll(task1, task2);

        // Ожидание завршения одной из Task
        Task.WaitAny(task1, task2);

        // Фабрика задач 1
        var taskFactory1 = new TaskFactory();
        Task task3 = taskFactory1.StartNew(F1);

        // Фабрика задач 2
        var taskFactory2 = Task.Factory.StartNew(F1);

        // Лямбда-выражение
        Task task4 = Task.Factory.StartNew(() => { F1(); });
        task4.Wait();
        task4.Dispose();

        // Еще способ с лямбдой
        var task5 = new Task(() => Console.WriteLine("111"));
        task5.Start();
    }

    public static void CancellationToken_()
    {
        // Для отмены операции нужно:
        // - создать объект CancellationTokenSource
        // - из него получить сам токен
        // - вызвать метод Cancel() у объекта CancellationTokenSource
        // - в самой операции отловить выставление токена через token.IsCancellationRequested

        static void F1(int x, CancellationToken token)
        {
            int result = 1;

            for (int i = 1; i <= x; i++)
            {
                if (token.IsCancellationRequested)
                {
                    Console.WriteLine("Операция прервана токеном");
                    return;
                }

                result *= i;
                Console.WriteLine($"Факториал числа {x} равен {result}");
                Thread.Sleep(5000);
            }
        }

        var cancelTokenSource = new CancellationTokenSource();

        CancellationToken token = cancelTokenSource.Token;

        var task = new Task(() => F1(5, token));

        task.Start();


        string? s = Console.ReadLine();

        if (s == "Y")
        { 
            cancelTokenSource.Cancel();
        }
    }

    public static void ParallelInvoke_()
    {
        // Класс Parallel берет потоки из пула потоков и управляет конкуренцией

        // Для указания метода нужно использовать делегаты:
        // - System.Action<T>
        // - System.Func<T>

        // Метод Invoke сначала инициирует выполнение методов, а затем ожидает их завершения
        // Нельзя указать порядок выполнения
        // Выполнение метода Main приостанавливается, пока не произойдет возврат из метода Invoke

        static void F1()
        {
            Console.WriteLine("F1 начало");

            for (int count = 0; count < 5; count++)
            {
                Thread.Sleep(500);
            }

            Console.WriteLine("F1 конец");
        }

        static void F2()
        {
            Console.WriteLine("F2 начало");

            for (int count = 0; count < 5; count++)
            {
                Thread.Sleep(500);
            }

            Console.WriteLine("F2 конец");
        }

        Console.WriteLine("Начало");
        Parallel.Invoke(F1, F2);
        Console.WriteLine("Конец");
    }

    static int[]? data;
    public static void ParallelFor_()
    {
        static void F1(int i)
        {
            data[i] = data[i] / 10;

            if (data[i] < 10000)
            {
                data[i] = 0;
            }

            if (data[i] >= 10000)
            {
                data[i] = 100;
            }

            if (data[i] > 20000)
            {
                data[i] = 200;
            }
        }

        static void F2(int x)
        {
            int result = 1;

            for (int i = 1; i <= x; i++)
            {
                result *= i;
            }

            Thread.Sleep(3000);
        }


        Console.WriteLine("Начало");
        data = new int[100000000];

        for (int i = 0; i < data.Length; i++)
        {
            data[i] = i;
        }

        Parallel.For(0, data.Length, F1);
        Parallel.For(1, 10, F2);

        Console.WriteLine("Конец");
    }

    public static void ForEach_()
    {
        // Итерация по коллекции, реализующей интерфейс IEnumerable
        // Цикл можно остановить, вызвав ParallelLoopState.Break

        static void F1(int x)
        {
            int result = 1;

            for (int i = 1; i <= x; i++)
            {
                result *= i;
            }

            Console.WriteLine($"Executing task for {x}");
            Console.WriteLine($"Factorial of {x} equals {result}");
            Thread.Sleep(3000);
        }

        var myList = new List<int>() { 1, 3, 5, 8 };

        ParallelLoopResult result = Parallel.ForEach<int>(myList, F1);
    }
}
