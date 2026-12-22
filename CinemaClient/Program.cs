using System;
using System.Collections.Generic;
using System.Net.Http;
using System.Text;

var client = new CinemaClient("http://localhost:8080");
var random = new Random();

string[] reasons =
{
    "звонок по телефону",
    "поход в туалет",
    "за попкорном",
    "плохо стало в зале",
    "ошиблись залом"
};

List<string> hallViewers = new List<string>();
bool sessionRunning = false;

while (true)
{
    Console.WriteLine();
    Console.WriteLine("1 - Показать фильмы");
    Console.WriteLine("2 - Показать работников");
    Console.WriteLine("3 - Показать зрителей");
    Console.WriteLine("4 - Показать залы");
    Console.WriteLine("5 - Начать сеанс");
    Console.WriteLine("6 - Симулировать выход зрителей из зала");
    Console.WriteLine("0 - Выход");
    Console.Write("Выбор: ");
    string choice = Console.ReadLine() ?? "";

    if (choice == "1")
    {
        Console.WriteLine(client.GetText("/movies"));
    }
    else if (choice == "2")
    {
        Console.WriteLine(client.GetText("/employees"));
    }
    else if (choice == "3")
    {
        Console.WriteLine(client.GetText("/viewers"));
    }
    else if (choice == "4")
    {
        Console.WriteLine(client.GetText("/halls"));
    }
    else if (choice == "5")
    {
        Console.Write("ID зала: ");
        string hallId = Console.ReadLine() ?? "1";
        Console.Write("Длительность (мин): ");
        string mins = Console.ReadLine() ?? "90";
        Console.Write("Название фильма: ");
        string movie = Console.ReadLine() ?? "Сеанс";

        string answer = client.PostText("/halls/start", $"{hallId}|{mins}|{movie}");
        Console.WriteLine(answer);

        hallViewers.Clear();
        string[] blocks = answer.Split('|');
        if (blocks.Length >= 3 && blocks[0] == "OK")
        {
            string viewersPart = blocks[2].Replace("Зрителей: ", "");
            if (!string.IsNullOrWhiteSpace(viewersPart))
            {
                string[] names = viewersPart.Split(';', StringSplitOptions.RemoveEmptyEntries);
                for (int i = 0; i < names.Length; i++)
                {
                    hallViewers.Add(names[i].Trim());
                }
            }
            sessionRunning = true;
            Console.WriteLine("Зал недоступен для новых сеансов на указанное время.");
            Console.WriteLine("В зале сейчас: " + (hallViewers.Count > 0 ? string.Join(", ", hallViewers) : "никого"));
        }
    }
    else if (choice == "6")
    {
        if (!sessionRunning || hallViewers.Count == 0)
        {
            Console.WriteLine("Нет активного сеанса со зрителями.");
            continue;
        }

        int leavingCount = random.Next(1, hallViewers.Count + 1);
        for (int i = 0; i < leavingCount; i++)
        {
            int idx = random.Next(0, hallViewers.Count);
            string person = hallViewers[idx];
            string reason = reasons[random.Next(0, reasons.Length)];
            hallViewers.RemoveAt(idx);
            Console.WriteLine($"Вышел из зала: {person} — причина: {reason}");
        }

        Console.WriteLine("Остались в зале: " + (hallViewers.Count > 0 ? string.Join(", ", hallViewers) : "никого"));
    }
    else if (choice == "0")
    {
        break;
    }
}

class CinemaClient
{
    private readonly HttpClient _http;
    private readonly string _baseUrl;

    public CinemaClient(string baseUrl)
    {
        _baseUrl = baseUrl.TrimEnd('/');
        _http = new HttpClient();
    }

    public string GetText(string path)
    {
        return _http.GetStringAsync(_baseUrl + path).GetAwaiter().GetResult();
    }

    public string PostText(string path, string body)
    {
        var content = new StringContent(body, Encoding.UTF8, "text/plain");
        HttpResponseMessage res = _http.PostAsync(_baseUrl + path, content).GetAwaiter().GetResult();
        return res.Content.ReadAsStringAsync().GetAwaiter().GetResult();
    }
}