public class Program_
{
    static void Main_()
    {
        
    }
}

//!
//===========================================================================================================

public class Program_1
{
    private static async Task WaitAsync()
    {
        Console.WriteLine("W1");
        Thread.Sleep(1_000);    // Блокирует текущий поток на 1 секунду
                                // Никакой асинхронности здесь нет

        Console.WriteLine("W2");
        Task.Delay(1_000).GetAwaiter().GetResult(); // GetAwaiter().GetResult() синхронно ожидает завершения
                                                    // Текущий поток снова блокируется на 1 секунду

        Console.WriteLine("W3");
        await Task.Delay(1_000);    // await обнаруживает, что задача ещё не завершена, и:
                                    // 1.Регистрирует продолжение метода
                                    // 2.Приостанавливает выполнение WaitAsync()
                                    // 3.Возвращает управление вызывающему коду Main()

        Console.WriteLine("W4");
    }

    static async Task Main_1()
    {
        Console.WriteLine("R1");

        // WaitAsync() возвращает Task, но мы его не ожидаем через await
        // Но вызов асинхронного метода не означает, что он сразу выполняется в отдельном потоке
        await WaitAsync();
        Console.WriteLine("R2");
    }
}


// WaitAsync():         R1 W1 W2 W3 R2

// await WaitAsync():   R1 W1 W2 W3 W4 R2

//===========================================================================================================

public class Program_2
{
    static void Main_()
    {
        var collection = new List<int> { 1, 2, 3 };

        int i = 0;

        var z = collection.Select(_ => i++).Where(x => x > 1);

        Console.WriteLine(i);

        var _ = z.ToList();

        Console.WriteLine(i);
    }
}

//===========================================================================================================

public class Program_3
{
    static void Main_3()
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

//===========================================================================================================

public class Program_4
{
    static async Task Main_()
    {
        Console.WriteLine($"Main: {Thread.CurrentThread.ManagedThreadId}");

        var result = await Task.Run(() =>
        {
            Task.Delay(1000);

            Console.WriteLine($"Worker: {Thread.CurrentThread.ManagedThreadId}");

            // Тяжёлые вычисления
            return Calculate();
        });

        Console.WriteLine($"Result: {result}");
    }

    static int Calculate()
    {
        return 5;
    }
}

//===========================================================================================================

public class Program_5
{
    static void Main_5()
    {
        int counter = 0;

        Action<int> increment = (int x) => counter += x;

        increment(2);
        increment(5);

        Console.WriteLine(counter);
    }
}











