using System.Collections.Concurrent;
using System.Collections.Immutable;

namespace Education;

public class Threads
{
    #region Конкурентные коллекции

        /*
            Используют мелкогранулярные блокировки:
	        - ConcurrentDictionary
              Разбивает данные на бакеты
	          Если один поток пишет в ключ A, а другой — в ключ B (из другого бакета) - они не мешают друг другу
	        - Блокировка в деревьях
	          У каждого узла есть свой замок
	          При обходе структуры поток захватывает блокировку следующего узла и отпускает предыдущий
        */

        public void ConcurrentDictionary_()
        {
            /*
                Есть две отдельные операции, между которыми другой поток может изменить словарь:

                    if (!dictionary.ContainsKey(1))
		            {
			            dictionary.TryAdd(1, "One");
		            }  
		
		        Лучше использовать атомарный метод:

			        dictionary.TryAdd(1, "One");
            */

            var dictionary = new ConcurrentDictionary<int, string>();
            dictionary.TryAdd(1, "One");
            dictionary.TryGetValue(1, out var value);
            dictionary.TryUpdate(1, "Updated", "One");
            dictionary.TryRemove(1, out var removed);

            dictionary.AddOrUpdate(
                key: 1,
                addValue: "New",
                updateValueFactory: (_, oldValue) => oldValue + "_Updated");
        }

        public void ConcurrentQueue_()
        {
            /*
                Наиболее часто используемая конкурентная коллекция для случаев,
                где задачи должны обрабатываться в порядке поступления (очереди сообщений, буферы обработки данных)

		        Методы:
                - Enqueue(T item)
                  Добавление элемента
                - TryDequeue(out T result)
                  Попытка извлечения элемента
                  Атомарная операция - устраняет распространённую ошибку:
                  если сначала проверить IsEmpty, а затем вызвать Dequeue,
                  другой поток может опустошить очередь между этими двумя вызовами, что приведёт к исключению
                  TryDequeue объединяет проверку и извлечение в одну неделимую операцию
            */

            var queue = new ConcurrentQueue<string>();

            queue.Enqueue("task1");

            if (queue.TryDequeue(out string task))
            {
                // обработка
            }
        }

        public void ConcurrentStack()
        {
            /*
		        Ключевые методы:
                - Push(T item) - помещение в стек
                - TryPop(out T result) - извлечение
                - TryPeek(out T result) - просмотр верхнего элемента без извлечения

		        Нужен для:
                - алгоритмы обхода в глубину
                - кэширование последних данных
                - обработка с приоритетом последних данных
            */
        }

    #endregion

    #region Неизменяемые коллекции

        /*
            Используются:
            - в многопоточных приложениях, где несколько потоков изменяют одну коллекцию одновременно
            - нужны, чтобы гарантировать, что коллекция не изменится после создания

            ImmutableList<T>
            ImmutableArray<T>
            ImmutableDictionary<TKey, TValue>
            ImmutableHashSet<T>
            ImmutableQueue<T>
            ImmutableStack<T>
        */

        // Проблема: anotherUsers и users ссылаются на один объект. Изменение через одну ссылку влияет на другую
        public void Immutable_1()
        {
            var users = new List<string>
            {
                "Alex",
                "Bob"
            };

            var anotherUsers = users;
            anotherUsers.Add("John");
            Console.WriteLine(users.Count); // 3
        }

        // С ImmutableList ситуация другая
        // Add() не изменяет исходную коллекцию, а возвращает новую версию
        public void Immutable_2()
        {
            var users = ImmutableList.Create("Alex", "Bob");

            var anotherUsers = users.Add("John");

            Console.WriteLine(users.Count);        // 2
            Console.WriteLine(anotherUsers.Count); // 3
        }

    #endregion

    public class Counter
    {
        public int X;

        public int Y;

        public Counter() { }

        public Counter(int x, int y)
        {
            X = x;
            Y = y;
        }

        public void Count()
        {
            for (int i = 1; i < 9; i++)
            {
                Console.WriteLine("Вторичный поток:");

                Console.WriteLine(i * X * Y);

                Thread.Sleep(400);
            }
        }
    }

    static readonly bool stop;

    public static void General_()
    {
        /*
            Каждому потоку выделяется квант времени, планированием занимается ОС

            Статусы потока содержатся в перечислении ThreadState:
            - Unstarted         не запущен
            - Running           запущен и работает
            - Background        выполняется в фоновом режиме
            - StopRequested     получил запрос на остановку
            - Stopped           завершен
            - SuspendRequested  получил запрос на приостановку
            - Suspended         приостановлен
            - WaitSleepJoin     заблокирован методами Sleep или Join
            - AbortRequested    для потока вызван метод Abort, но остановка еще не произошла
            - Aborted           остановлен, но еще окончательно не завершен
        */

        var lockCompleted = new object();

        void F1()
        {
            lock (lockCompleted) 
            { 
                Console.WriteLine("F1"); 
            }
        }

        var thread = new Thread(F1);

        //new Thread(F1).Start(); // Эквивалентно предыдущей записи

        thread.Name = "Thread 1";

        thread.Start();

        // CurrentThread - поток, выполняющий данный метод
        Console.WriteLine("IsAlive " + Thread.CurrentThread.IsAlive);
        Console.WriteLine("IsBackground " + Thread.CurrentThread.IsBackground);
        Console.WriteLine("ThreadState " + Thread.CurrentThread.ThreadState);
    }

    public static void Interrupt_()
    {
        static void F1()
        {
            for (; ; )
            {
                Console.WriteLine("for");
            }
        }

        Console.WriteLine("Start" + Environment.CurrentManagedThreadId);

        var thread = new Thread(F1);

        thread.Start();

        Thread.Sleep(2000);

        thread.Interrupt(); // Прерывает поток, когда тот находится в блокирующем состоянии (Sleep, Wait или Join)

        Console.WriteLine("End" + Environment.CurrentManagedThreadId);
    }

    public static void Priorities_()
    {
        /*
            Приоритеты потоков, располагаются в перечислении ThreadPriority:
            - Lowest
            - BelowNormal
            - Normal - по умолчанию
            - AboveNormal
            - Highest
        */

        static void F1()
        {
            Console.WriteLine("Start " + Environment.CurrentManagedThreadId + " " + Thread.CurrentThread.Priority);

            for (int i = 0; i < 3; i++)
            {
                Console.WriteLine("-- Loop " + Environment.CurrentManagedThreadId + " " + Thread.CurrentThread.Priority);
            }

            Console.WriteLine("End " + Environment.CurrentManagedThreadId + " " + Thread.CurrentThread.Priority);
        }

        var thread = new Thread[5];

        for (int i = 0; i < 5; i++)
        {
            thread[i] = new Thread(F1);
        }

        thread[0].Priority = ThreadPriority.Lowest;
        thread[1].Priority = ThreadPriority.Normal;
        thread[2].Priority = ThreadPriority.Highest;
        thread[3].Priority = ThreadPriority.BelowNormal;
        thread[4].Priority = ThreadPriority.AboveNormal;

        for (int i = 0; i < 5; i++)
        {
            thread[i].Start();
        }
    }

    public static void Pool_()
    {
        void F1()
        {
            ThreadPool.GetAvailableThreads(out int availableThreads, out int availableIOThreads);

            Console.WriteLine("Потоков в пуле "             + availableThreads);
            Console.WriteLine("Свободных потоков в пуле "   + availableIOThreads);
        }

        void F2(object state)
        {
            Thread.CurrentThread.Name = "1";

            Console.WriteLine("Начало потока " + Thread.CurrentThread.Name);

            Thread.Sleep(1000);

            Console.WriteLine("Конец потока " + Thread.CurrentThread.Name);
        }

        void F3(object state)
        {
            Thread.CurrentThread.Name = "2";

            Console.WriteLine("Начало потока " + Thread.CurrentThread.Name);

            Thread.Sleep(1000);

            Console.WriteLine("Конец потока " + Thread.CurrentThread.Name);
        }



        Console.WriteLine("Начало");

        ThreadPool.QueueUserWorkItem(new WaitCallback(F2));

        F1();

        ThreadPool.QueueUserWorkItem(F3); // Помещаем F3 в очередь пула потоков

        Thread.Sleep(1000);

        Console.WriteLine("Конец");
    }

    public static void ForegroundBackground_()
    {
        // Есть два варианта работы вторичных потоков:
        // - Foreground - будет работать после завершения первичного потока (по умолчанию)
        // - Background - завершает работу вместе с первичным потоком

        var lockCompleted = new object();

        void F1()
        {
            lock (lockCompleted)
            {
                Console.WriteLine("F1"); 
            }
        }

        var thread = new Thread(F1);

        thread.IsBackground = true;

        thread.Start();
    }

    public static void Join_()
    {
        // Заставляет первичный поток ждать завершения вторичного
        // С Join будет: 1 2 3
        // Без Join:     1 3 2

        static void F1()
        {
            Thread.Sleep(500);

            Console.WriteLine("F1: " + Environment.CurrentManagedThreadId);
        }

        Console.WriteLine("Start: " + Environment.CurrentManagedThreadId);

        var thread = new Thread(F1);

        thread.Start();

        thread.Join();

        Console.WriteLine("End: " + Environment.CurrentManagedThreadId);
    }

    // Каждый поток работает со своей статической переменной, а не общей для всех
    [ThreadStatic]
    static int counter = 0;

    public static void AccessStaticVariables_()
    {
        static void F1()
        {
            if (counter < 10)
            {
                counter++;

                Console.WriteLine("Начало " + Environment.CurrentManagedThreadId + ", счетчик " + counter);

                var thread = new Thread(F1); // Плохо - каждый раз создаем новый поток

                thread.Start();

                thread.Join();
            }
        }

        Console.WriteLine("Начало " + Environment.CurrentManagedThreadId);

        var thread = new Thread(F1);

        thread.Start();

        thread.Join();

        Console.WriteLine("Конец " + Environment.CurrentManagedThreadId);
    }

    public static void Interlocked_()
    {
        var count_1 = 0;
        var count_2 = 0;

        // Результат каждый раз будет разный
        Task.WaitAll
        (
            Task.Run(() => { for (int i = 0; i < 10000; i++) count_1++; }),
            Task.Run(() => { for (int i = 0; i < 10000; i++) count_1++; }),
            Task.Run(() => { for (int i = 0; i < 10000; i++) count_1++; }),
            Task.Run(() => { for (int i = 0; i < 10000; i++) count_1++; })
        );

        // Результат каждый раз будет одинаковый - делать так при работе с потоками
        Task.WaitAll
        (
            Task.Run(() => { for (int i = 0; i < 10000; i++) Interlocked.Increment(ref count_2); }),
            Task.Run(() => { for (int i = 0; i < 10000; i++) Interlocked.Increment(ref count_2); }),
            Task.Run(() => { for (int i = 0; i < 10000; i++) Interlocked.Increment(ref count_2); }),
            Task.Run(() => { for (int i = 0; i < 10000; i++) Interlocked.Increment(ref count_2); })
        );

        Console.WriteLine(count_1);
        Console.WriteLine(count_2);
    }

    private static int count = 0;
    private static readonly object lockObject = new();
    public static void Monitor_()
    {
        /*
            Создадим класс Counter, который будет инкрементировать счетчик из нескольких потоков
            Используем Monitor для синхронизации доступа к счетчику
        */

        static int GetCount()
        {
            // Захватываем блокировку на объекте lockObject
            Monitor.Enter(lockObject);
            try
            {
                return count;
            }
            finally
            {
                // Освобождаем блокировку
                Monitor.Exit(lockObject);
            }
        }

        static void Increment()
        {
            // Захватываем блокировку на объекте lockObject
            Monitor.Enter(lockObject);
            try
            {
                count++;
                Console.WriteLine($"Current Count: {count}");
            }
            finally
            {
                // Освобождаем блокировку
                Monitor.Exit(lockObject);
            }
        }


        static void Main_()
        {
            var threads = new Thread[10];
        
            for (int i = 0; i < threads.Length; i++)
            {
                threads[i] = new Thread(() =>
                {
                    for (int j = 0; j < 1000; j++)
                    {
                        Increment();
                    }
                });

                threads[i].Start();
            }

            // Ожидаем завершения всех потоков
            foreach (var thread in threads)
            {
                thread.Join();
            }

            Console.WriteLine($"Final Count: { GetCount() }");
        }

    }

    public static void Lock_()
    {
        // Внутри lock может одновременно работать один поток
        // locker - это пустой объект-заглушка типа object
        // Внутри lock нельзя вызывать await, т.к. возможна ситуация, что объект синхронизации берется одним потоком, а отпускается другим
        // Может привести к deadlock

        var locker = new object();

        string value = string.Empty;

        void F1()
        {
            Thread.Sleep(1000);

            lock (locker)
            {
                value = "Обновляем значение";
            }
        }

        Task.Factory.StartNew(F1);

        Console.WriteLine("Первичный потом ждет");

        lock (locker)
        {
            value = "Обновляем значение в первичном потоке";

            Console.WriteLine("Значение: " + value);
        }

        Thread.Sleep(1000);

        Console.WriteLine("Отпускаем рабочий поток");
    }

    public static void Deadlock_()
    {
        // Дедлок произойдет, если
        // - сначала вызовем Method1()
        // - затем в другом потоке Method3()
        // - оба метода используют блокировку lock1, а Method2() использует блокировку lock2, что может привести к блокировке обоих потоков

        var lock1 = new object();
        var lock2 = new object();

        void Method1()
        {
            lock (lock1)
            {
                Method2();
            }
        }

        void Method2()
        {
            lock (lock2)
            {
                Method3();
            }
        }

        void Method3()
        {
            lock (lock1)
            {
                // ...
            }
        }
    }

    private static readonly Semaphore semaphore = new(2, 2);
    private static readonly SemaphoreSlim semaphoreSlim = new(2, 2);
    public static void Semaphore_()
    {
        /*            
            Позволяет ограничить количество потоков, имеющих доступ к ресурсу путем создания счетчика, который:
            - уменьшается, когда поток получает доступ к ресурсу
            - увеличивается, когда поток освобождает ресурс

            Если счетчик равен нулю - другие потоки ждут освобождения ресурса
            Позволяет ограничить число запросов к БД

            1й аргумент - начальное количество слотов
            2й аргумент - максимальное количество слотов
            3й аргумент - имя семафора

            Semaphore:
            - использует системные ресурсы и может работать с процессами, а не только с потоками
            - более тяжелый и медленный, т.к. взаимодействует с ядром ОС
            - может использоваться для синхронизации между процессами
            - поддерживает методы для ожидания и освобождения семафора с возможностью задания таймаута

            SemaphoreSlim:
            - легковесный и оптимизированный для работы с потоками в пределах одного процесса
            - быстрее, т.к. использует блокировки на уровне пользователя
            - предназначен только для синхронизации потоков внутри одного процесса
            - предоставляет более простые методы, такие как Wait(), Release(), поддерживает асинхронные операции через WaitAsync()
        */


        static void SemaphoreExample(object id)
        {
            // Ожидание семафора
            semaphore.WaitOne();

            // Имитация работы с ресурсом
            Thread.Sleep(2000);

            // Освобождение семафора
            semaphore.Release();
        }

        static void MainSemaphore()
        {
            for (int i = 0; i < 5; i++)
            {
                Thread thread = new(SemaphoreExample);
                thread.Start(i);
            }
        }



        static async Task SemaphoreSlimExample(int id)
        {
            // Ожидание семафора асинхронно
            await semaphoreSlim.WaitAsync();

            // Имитация работы с ресурсом
            await Task.Delay(2000);

            // Освобождение семафора
            semaphoreSlim.Release();
        }

        static async Task MainSemaphoreSlim()
        {
            Task[] tasks = new Task[5];

            for (int i = 0; i < tasks.Length; i++)
            {
                // Локальная переменная для захвата переменной цикла
                int taskId = i;

                tasks[i] = Task.Run(() => SemaphoreSlimExample(taskId));
            }

            await Task.WhenAll(tasks);
        }
    }

    public static void Mutex_()
    {
        // Позволяет блокировать доступ к ресурсу не только в пределах одного процесса, но и между процессами
        // Создает объект блокировки, который одновременно может быть захвачен только одним потоком
        // Нет межпроцессорной синхронизации

        var mutex = new Mutex(false, "Mutex");

        void F1()
        {
            mutex.WaitOne();

            Console.WriteLine("F1");

            // Запускаем метод, который тоже использует данный конкретный mutex
            // Пока F2() не отработает, F1 будет ждать
            F2();

            mutex.ReleaseMutex();
        }

        void F2()
        {
            // Приостанавливаем выполнение потока, пока не будет получен mutex
            mutex.WaitOne();

            Console.WriteLine("F2");

            // После выполнения всех действий поток освобождает
            mutex.ReleaseMutex();
        }



        var thread = new Thread[5];

        for (int i = 0; i < 5; i++)
        {
            thread[i] = new Thread(F1)
            {
                Name = i.ToString()
            };

            thread[i].Start();
        }
    }

    #region ПРИМЕРЫ

        public class Example_1
        {
            static void Main_()
            {
                var thread = new Thread(() =>
                {
                    Console.WriteLine($"Worker: {Thread.CurrentThread.ManagedThreadId}");

                    DoWork("Worker");
                });

                thread.Start();

                DoWork("Main");
            }

            static void DoWork(string Name)
            {
                for (int i = 0; i < 5; i++)
                {
                    Console.WriteLine($"{i} {Name}");
                    Thread.Sleep(1000);
                }
            }
        }

    #endregion
}
