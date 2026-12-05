using System.Runtime.CompilerServices;

namespace Education;

public class AsyncAwait
{
    // Метод, помеченный словом async, может выполняться синхронно, если в нем нет операторов await

    #region Отмена асинхронных операций

    public static void F1()
    {
        static void F2(int n, CancellationToken token)
        {
            int result = 1;

            for (int i = 1; i <= n; i++)
            {
                if (token.IsCancellationRequested)
                {
                    Console.WriteLine("Отмена операции");
                    return;
                }

                result *= i;

                Console.WriteLine(result);

                Thread.Sleep(1000);
            }
        }

        static async Task F3(int n, CancellationToken token)
        {
            if (token.IsCancellationRequested)
            {
                return;
            }

            await Task.Run(() => F2(n, token));
        }

        var cts = new CancellationTokenSource();

        CancellationToken token = cts.Token;

        F3(5, token);

        Thread.Sleep(3000);

        cts.Cancel();
    }

    #endregion

    #region IAsyncEnumerable

    /*
        Для возвращения нескольких значений применяются итераторы, но они:
        - синхронные
        - блокируют вызывающий поток
        - не могут использоваться в асинхронном контексте

        Асинхронные стримы обходят эту проблему, позволяя получать множество значений
        и возвращать их по мере готовности асинхронно

        Полезно при работе с асинхронными источниками данных, такими как БД или веб-API
    */

    public class A
    {
        readonly string[] data = { "Tom", "Sam", "Kate", "Alice", "Bob" };

        public async IAsyncEnumerable<string> F1()
        {
            for (int i = 0; i < data.Length; i++)
            {
                await Task.Delay(500);

                yield return data[i];
            }
        }
    }

    public static async Task F2()
    {
        var objA = new A();

        IAsyncEnumerable<string> data = objA.F1();

        await foreach (var name in data)
        {
            Console.WriteLine(name);
        }
    }

    #endregion

    #region Возвращение Task<T> из асинхронного метода

    public static async Task F3()
    {
        static int F4(int n)
        {
            int result = 1;

            for (int i = 1; i <= n; i++) 
            { 
                result *= i; 
            }

            return result;
        }

        static async Task<int> F5(int n) 
        { 
            return await Task.Run(() => F4(n)); 
        }

        // Чтобы получить результат асинхронного метода, применяем оператор await
        int n1 = await F5(5);
        int n2 = await F5(6);
    }

    #endregion

    #region Последовательный вызов

    /*
        Асинхронный метод может содержать множество выражений await
        Когда система встречает await, выполнение в асинхронном методе останавливается, пока не завершится асинхронная задача
        После завершения задачи управление переходит к следующему оператору await и так далее
        Это позволяет вызывать асинхронные задачи последовательно в определенном порядке
        Здесь факториалы вычислятся последовательно и вывод будет строго детерминирован
        Применяется, если одна задача зависит от результатов другой
    */

    public static void F4()
    {
        static void F5(int n)
        {
            int result = 1;

            for (int i = 1; i <= n; i++) 
            { 
                result *= i;
            }

            Console.WriteLine($"Factorial of number {n} equals {result}");
        }

        static async Task F6()
        {
            await Task.Run(() => F5(4));
            await Task.Run(() => F5(3));
            await Task.Run(() => F5(5));
        }
    }

    #endregion

    #region Параллельный вызов, WhenAll

    /*
        Можем запустить все задачи параллельно и через метод Task.WhenAll отследить их завершение

        Запускаются задачи, затем Task.WhenAll создает новую задачу, которая будет выполнена
        после выполнения всех предоставленных задач, то есть t1, t2, t3

        С помощью await ожидаем ее завершения

        В итоге три задачи запустятся параллельно,
        но вызывающий метод, благодаря оператору await, будет ожидать, пока они все завершатся
    */

    public static void F5()
    {
        static void F6(int n)
        {
            int result = 1;

            for (int i = 1; i <= n; i++) 
            { 
                result *= i; 
            }

            Console.WriteLine(result);
        }

        static async Task F7()
        {
            Task t1 = Task.Run(() => F6(4));
            Task t2 = Task.Run(() => F6(3));
            Task t3 = Task.Run(() => F6(5));

            await Task.WhenAll(t1, t2, t3);
        }
    }

    #endregion

    #region ConfigureAwait

    public static void F18()
    {
        /*            
            Используется в асинхронном программировании для управления контекстом выполнения после завершения асинхронной операции

            ConfigureAwait(true) по умолчанию:
                - после завершения асинхронной операции продолжает выполнение в том-же контексте синхронизации, в котором была вызвана операция
                - при вызове метода из UI-потока, продолжение так-же выполнится в UI-потоке
                - может быть важно для обновления UI, но может привести к блокировке потока, если вызывающий код ожидает завершения других операций

            ConfigureAwait(false):
                - продолжение не будет выполняться в исходном контексте, что позволяет избежать блокировок
                - позволяет приложению выполняться в любом доступном потоке
                - полезно при выполнении фоновых операций, которые не требуют доступа к UI
                - используется, если не будем взаимодействовать с UI или контекстом синхронизации после завершения асинхронной операции
        */

        static async Task F1(IHttpClientFactory httpClientFactory)
        {
            using HttpClient client = httpClientFactory.CreateClient();

            string result = await client.GetStringAsync("https://api.github.com")
                                        .ConfigureAwait(false);

            Console.WriteLine($"Fetched {result.Length} characters.");
        }

        static async Task Main_(IHttpClientFactory httpClientFactory)
        {
            Console.WriteLine("Start");

            await F1(httpClientFactory).ConfigureAwait(true);

            // Выполнение после завершения асинхронной операции может продолжиться в любом доступном потоке,
            // что полезно для библиотек или фоновых задач, где контекст выполнения не важен
            await F1(httpClientFactory).ConfigureAwait(false);

            Console.WriteLine("End");
        }
    }

    #endregion

    #region Контекст синхронизации

    /*
	    Определяет, где должно выполняться продолжение асинхронного кода

	    Есть UI-поток 1, который отвечает за интерфейс

		    private async void Button_Click(object sender, EventArgs e)
		    {
			    label.Text = "Загрузка...";

			    await Task.Delay(3000);

			    label.Text = "Готово!";
		    }

	    1. Метод начинает выполняться в UI-потоке 1
	    2. Доходит до await
	    3. UI-поток освобождается и может обрабатывать нажатия, перерисовку
	    4. Через 3 секунды операция завершается
	    5. Продолжение возвращается в UI-контекст
	    6. Код после await выполняется в UI-потоке 1

	    Это важно, потому что обращаться к элементам интерфейса из другого потока обычно нельзя

	    По умолчанию await старается захватить текущий контекст выполнения
        Эквивалентные записи с поведением по умолчанию

		    await Task.Delay(1000);
		    await Task.Delay(1000).ConfigureAwait(true);


	    В случае:

		    await Task.Delay(1000).ConfigureAwait(false);

	    после завершения операции продолжение может выполняться в любом подходящем потоке
    */

    #endregion

    #region Машина состояний

    public async Task<int> GetNumberAsync()
        {
            Console.WriteLine("Start");

            await Task.Delay(3000);

            Console.WriteLine("End");

            return 1;
        }

        // Упрощённо компилятор генерирует что-то похожее на следующее:
	    struct GetNumberAsyncStateMachine : IAsyncStateMachine
        {
            // Хранит состояние метода
            public int State;
            public AsyncTaskMethodBuilder<int> Builder;
            private TaskAwaiter _awaiter;

            // Выполняет метод до следующей точки остановки
            public void MoveNext()
            {
                try
                {
                    if (State == 0)
                    {
                        goto AfterAwait;
                    }

                    var awaiter = Task.Delay(3000).GetAwaiter();

                    if (!awaiter.IsCompleted)
                    {
                        State = 0;
                        _awaiter = awaiter;

                        // Регистрирует продолжение выполнения, если операция ещё не завершена
                        Builder.AwaitUnsafeOnCompleted(
                            ref _awaiter,
                            ref this);

                        return;
                    }

                AfterAwait:

                    _awaiter.GetResult();

                    Builder.SetResult(42);
                }
                catch (Exception ex)
                {
                    Builder.SetException(ex);
                }
            }

            public void SetStateMachine(IAsyncStateMachine stateMachine)
            {
            }
        }

    /*
        Компилятор сгенерировал метод-обёртку, который:
        - создаёт State Machine
        - инициализирует AsyncTaskMethodBuilder<int>
        - вызывает MoveNext()
        - доходит до await и использует механизм Awaiter:

            var awaiter = Task.Delay(3000).GetAwaiter();

            if (!awaiter.IsCompleted)
            {
                // Сохраняем состояние
                // Регистрируем продолжение
                // Приостанавливаем метод
            }
            else
            {
                // Продолжаем выполнение сразу
            }

        Если Task.Delay ещё не завершился:
        - сохраняется состояние State Machine (если в методе есть переменные - они сохраняются)
        - сохраняются необходимые локальные переменные
        - регистрируется продолжение через Awaiter
        - MoveNext() возвращает управление

        Метод не блокирует поток
        Через три секунды таймер инициирует завершение Task.Delay
        Зарегистрированное продолжение вызывает MoveNext() повторно
        Теперь машина состояний знает, что нужно продолжить выполнение после await

        Выполняется:

            Console.WriteLine("End");
            return 1;

        В Release-сборке компилятор обычно генерирует State Machine как struct
        Если метод завершается синхронно, без приостановки, State Machine может остаться на стеке и не потребовать отдельного выделения памяти
        Если выполнение приостанавливается, состояние должно пережить выход из первоначального вызова метода - оно перемещается в управляемую кучу
        Поэтому асинхронность имеет определённые накладные расходы
    */

    #endregion

    #region ПРИМЕРЫ

    public class Example_1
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

            static async Task Main_()
            {
                Console.WriteLine("R1");

                // WaitAsync() возвращает Task, но мы его не ожидаем через await
                // Но вызов асинхронного метода не означает, что он сразу выполняется в отдельном потоке
                await WaitAsync();
                Console.WriteLine("R2");
            }

            // WaitAsync():         R1 W1 W2 W3 R2

            // await WaitAsync():   R1 W1 W2 W3 W4 R2
        }

        public class Example_2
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

    #endregion

}
