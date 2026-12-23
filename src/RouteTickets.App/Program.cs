using RouteTickets.Core.Models;
using RouteTickets.Core.Repositories;
using RouteTickets.Core.Services;

var repository = new InMemoryTripRepository();
var trips = new TripService(repository);
Console.WriteLine("Продажа билетов по участкам маршрута");
try
{
    while (true)
    {
        Console.WriteLine("1. Диспетчер: создать рейс\n0. Выход");
        try
        {
            switch (Read("Выбор"))
            {
                case "0": return;
                case "1": CreateTrip(); break;
                default: Console.WriteLine("Выберите пункт меню."); break;
            }
        }
        catch (ArgumentException error)
        {
            Console.WriteLine(error.Message);
        }
    }
}
catch (EndOfStreamException)
{
    return;
}

static string Read(string prompt)
{
    Console.Write($"{prompt}: ");
    return Console.ReadLine()?.Trim() ?? throw new EndOfStreamException();
}

static int Number(string prompt, int min, int max)
{
    while (true)
    {
        if (int.TryParse(Read(prompt), out int value) && value >= min && value <= max)
            return value;
        Console.WriteLine($"Введите целое число от {min} до {max}.");
    }
}

void CreateTrip()
{
    string id = Read("Код рейса");
    int count = Number("Количество остановок", 2, 1000);
    var stops = new List<Stop>();
    int distance = 0;
    for (int i = 0; i < count; i++)
    {
        string name = Read($"Станция {i + 1}");
        if (i > 0)
            distance += Number($"Км от {stops.Last().Name} до {name}", 1, 100000);

        DateTime time;
        string label = i == count - 1 ? "Прибытие" : "Отправление";
        while (!DateTime.TryParseExact(Read($"{label} по Москве (ДД.ММ.ГГГГ ЧЧ:ММ)"),
            "dd.MM.yyyy HH:mm", null, System.Globalization.DateTimeStyles.None, out time) || time.Year < 2)
            Console.WriteLine("Проверьте дату и время.");
        stops.Add(new Stop(name, distance, new DateTimeOffset(time, TimeSpan.FromHours(3))));
    }
    int standard = Number("Мест стандарт", 0, 10000);
    int comfort = Number("Мест комфорт", 0, 10000);
    var trip = trips.Create(id, stops, standard, comfort);
    Console.WriteLine($"Создан рейс {trip.Id}, {distance} км, мест: {trip.Seats.Count}");
}
