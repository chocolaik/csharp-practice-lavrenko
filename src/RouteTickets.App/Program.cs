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
        Console.WriteLine("1. Диспетчер: создать рейс\n2. Покупатель: найти и забронировать место\n3. Покупатель: оплатить бронь\n4. Покупатель: вернуть билет\n5. Диспетчер: статистика рейса\n0. Выход");
        try
        {
            switch (Read("Выбор"))
            {
                case "0": return;
                case "1": CreateTrip(); break;
                case "2": FindSeats(); break;
                case "3": PayTicket(); break;
                case "4": RefundTicket(); break;
                case "5": ShowReport(); break;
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

void FindSeats()
{
    var routes = repository.ListTrips();
    if (routes.Count == 0)
    {
        Console.WriteLine("Нет рейсов.");
        return;
    }
    for (int i = 0; i < routes.Count; i++)
    {
        var route = routes[i];
        Console.WriteLine($"{i + 1}. {route.Id}: {string.Join(" - ", route.Stops.Select(s => s.Name))}");
    }

    var trip = routes[Number("Номер рейса в списке", 1, routes.Count) - 1];
    for (int i = 0; i < trip.Stops.Count; i++)
        Console.WriteLine($"{i + 1}. {trip.Stops[i].Name} {trip.Stops[i].Departure:dd.MM.yyyy HH:mm}");

    int from = Number("Откуда", 1, trip.Stops.Count) - 1;
    int to = Number("Куда", 1, trip.Stops.Count) - 1;
    var segment = new Segment(trip, from, to);
    var seats = new AvailabilityService(repository, TimeProvider.System).FindAvailable(segment);
    if (seats.Count == 0)
    {
        Console.WriteLine("Нет свободных мест.");
        return;
    }
    foreach (var seat in seats)
    {
        string category = seat.Class == SeatClass.Standard ? "Стандарт" : "Комфорт";
        decimal price = FareCalculator.Calculate(segment, seat.Class);
        Console.WriteLine($"Место {seat.Number}, {category}, {price} руб.");
    }

    int number = Number("Номер места для брони (0 - назад)", 0, trip.Seats.Count);
    if (number == 0)
        return;

    var booking = new BookingService(repository, TimeProvider.System).Reserve(segment, number);
    Console.WriteLine($"Бронь №{booking.Id}, место {number}, {booking.Price} руб.");
    Console.WriteLine($"Оплатить до {booking.ExpiresAt:dd.MM.yyyy HH:mm:ss} по Москве.");
}

void PayTicket()
{
    int id = Number("Номер брони", 1, int.MaxValue);
    var service = new BookingService(repository, TimeProvider.System);
    var booking = service.GetForPayment(id);
    var segment = booking.Segment;
    var start = segment.Trip.Stops[segment.FromIndex];
    var end = segment.Trip.Stops[segment.ToIndex];
    string category = booking.Seat.Class == SeatClass.Standard ? "Стандарт" : "Комфорт";
    string route = $"Рейс {segment.Trip.Id}, {start.Name} - {end.Name}, {start.Departure:dd.MM.yyyy HH:mm} МСК";
    string seat = $"Место {booking.Seat.Number}, {category}, {booking.Price} руб.";
    Console.WriteLine(route);
    Console.WriteLine(seat);
    if (Number("1 - подтвердить оплату, 0 - назад", 0, 1) == 0)
        return;

    service.Pay(id);
    Console.WriteLine($"Билет №{id}. Статус: оплачен.");
    Console.WriteLine(route);
    Console.WriteLine(seat);
}

void RefundTicket()
{
    int id = Number("Номер билета", 1, int.MaxValue);
    var service = new BookingService(repository, TimeProvider.System);
    var quote = service.PreviewRefund(id);
    Console.WriteLine($"Сбор {quote.Fee:F2} руб., к возврату {quote.Amount:F2} руб.");
    if (Number("1 - подтвердить возврат, 0 - назад", 0, 1) == 0)
        return;

    service.Refund(quote);
    Console.WriteLine($"Билет №{id} возвращён. Место освобождено.");
}

void ShowReport()
{
    var routes = repository.ListTrips();
    if (routes.Count == 0)
    {
        Console.WriteLine("Нет рейсов.");
        return;
    }

    Console.WriteLine($"Рейсы: {string.Join(", ", routes.Select(trip => trip.Id))}");
    string id = Read("Код рейса");
    var report = new ReportService(repository, TimeProvider.System).Create(id);
    Console.WriteLine($"Рейс {id}. Действующих билетов: {report.TicketCount}. Выручка: {report.Revenue:F2} руб.");
    foreach (var leg in report.Legs)
        Console.WriteLine($"{leg.From} - {leg.To}: {leg.Sold}/{leg.Capacity}");
}
