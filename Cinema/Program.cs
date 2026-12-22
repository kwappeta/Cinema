using System;
using System.Collections.Generic;
using System.IO;
using System.Net;
using System.Text;
using System.Threading.Tasks;

namespace CinemaFileServer
{
    class Hall
    {
        public int Id { get; set; }
        public string Name { get; set; } = "";
        public int Capacity { get; set; }
        public string OccupiedUntil { get; set; } = "";
        public string CurrentMovie { get; set; } = "";
        public List<string> ActiveViewers { get; set; } = new();
    }

    class Movie
    {
        public int Id { get; set; }
        public string Title { get; set; } = "";
        public string Director { get; set; } = "";
        public int DurationMinutes { get; set; }
        public List<string> Actors { get; set; } = new();
    }

    class Employee
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public string Position { get; set; } = "";
        public string Schedule { get; set; } = "";
    }

    class Viewer
    {
        public int Id { get; set; }
        public string FirstName { get; set; } = "";
        public string LastName { get; set; } = "";
        public List<string> Tickets { get; set; } = new();
        public List<string> FavoriteGenres { get; set; } = new();
    }

    class CinemaStorage
    {
        private readonly string _dataDir;
        private readonly string _moviesFile;
        private readonly string _employeesFile;
        private readonly string _viewersFile;
        private readonly string _hallsFile;

        public CinemaStorage(string dataDir = "cinema_data")
        {
            _dataDir = dataDir;
            _moviesFile = Path.Combine(_dataDir, "movies.txt");
            _employeesFile = Path.Combine(_dataDir, "employees.txt");
            _viewersFile = Path.Combine(_dataDir, "viewers.txt");
            _hallsFile = Path.Combine(_dataDir, "halls.txt");
        }

        private List<string[]> ReadRecords(string filePath, int minColumns)
        {
            var records = new List<string[]>();
            if (!File.Exists(filePath)) return records;

            string[] lines = File.ReadAllLines(filePath, Encoding.UTF8);
            for (int i = 0; i < lines.Length; i++)
            {
                string line = lines[i];
                if (string.IsNullOrWhiteSpace(line)) continue;

                string[] parts = line.Split('|');
                if (parts.Length < minColumns) continue;

                for (int j = 0; j < parts.Length; j++)
                {
                    parts[j] = parts[j].Trim();
                }

                records.Add(parts);
            }
            return records;
        }

        private List<string> SplitListField(string raw)
        {
            var result = new List<string>();
            if (string.IsNullOrWhiteSpace(raw)) return result;

            string[] items = raw.Split(';', StringSplitOptions.RemoveEmptyEntries);
            for (int i = 0; i < items.Length; i++)
            {
                result.Add(items[i].Trim());
            }
            return result;
        }

        public List<Hall> GetHalls()
        {
            var list = new List<Hall>();
            List<string[]> rows = ReadRecords(_hallsFile, 3);
            for (int i = 0; i < rows.Count; i++)
            {
                string[] p = rows[i];
                list.Add(new Hall
                {
                    Id = int.TryParse(p[0], out int id) ? id : 0,
                    Name = p[1],
                    Capacity = int.TryParse(p[2], out int cap) ? cap : 0,
                    OccupiedUntil = p.Length > 3 ? p[3] : "",
                    CurrentMovie = p.Length > 4 ? p[4] : "",
                    ActiveViewers = p.Length > 5 ? SplitListField(p[5]) : new List<string>()
                });
            }
            return list;
        }

        public void SaveHalls(List<Hall> halls)
        {
            var lines = new List<string>();
            for (int i = 0; i < halls.Count; i++)
            {
                Hall h = halls[i];
                string viewersJoined = string.Join(";", h.ActiveViewers);
                lines.Add($"{h.Id}|{h.Name}|{h.Capacity}|{h.OccupiedUntil}|{h.CurrentMovie}|{viewersJoined}");
            }
            File.WriteAllLines(_hallsFile, lines, Encoding.UTF8);
        }

        public List<Movie> GetMovies()
        {
            var list = new List<Movie>();
            List<string[]> rows = ReadRecords(_moviesFile, 5);
            for (int i = 0; i < rows.Count; i++)
            {
                string[] p = rows[i];
                list.Add(new Movie
                {
                    Id = int.TryParse(p[0], out int id) ? id : 0,
                    Title = p[1],
                    Director = p[2],
                    DurationMinutes = int.TryParse(p[3], out int dur) ? dur : 0,
                    Actors = SplitListField(p[4])
                });
            }
            return list;
        }

        public List<Employee> GetEmployees()
        {
            var list = new List<Employee>();
            List<string[]> rows = ReadRecords(_employeesFile, 5);
            for (int i = 0; i < rows.Count; i++)
            {
                string[] p = rows[i];
                list.Add(new Employee
                {
                    Id = int.TryParse(p[0], out int id) ? id : 0,
                    FirstName = p[1],
                    LastName = p[2],
                    Position = p[3],
                    Schedule = p[4]
                });
            }
            return list;
        }

        public List<Viewer> GetViewers()
        {
            var list = new List<Viewer>();
            List<string[]> rows = ReadRecords(_viewersFile, 5);
            for (int i = 0; i < rows.Count; i++)
            {
                string[] p = rows[i];
                list.Add(new Viewer
                {
                    Id = int.TryParse(p[0], out int id) ? id : 0,
                    FirstName = p[1],
                    LastName = p[2],
                    Tickets = SplitListField(p[3]),
                    FavoriteGenres = SplitListField(p[4])
                });
            }
            return list;
        }

        public string StartSession(int hallId, int minutes, string movieTitle)
        {
            List<Hall> halls = GetHalls();
            Hall target = null;
            for (int i = 0; i < halls.Count; i++)
            {
                if (halls[i].Id == hallId)
                {
                    target = halls[i];
                    break;
                }
            }
            if (target == null) return "ERR|Зал не найден";

            List<Viewer> viewers = GetViewers();
            var matched = new List<string>();
            string hallTag = target.Name.ToLowerInvariant();

            for (int i = 0; i < viewers.Count; i++)
            {
                Viewer v = viewers[i];
                bool hasTicket = false;
                for (int t = 0; t < v.Tickets.Count; t++)
                {
                    if (v.Tickets[t].ToLowerInvariant().Contains(hallTag))
                    {
                        hasTicket = true;
                        break;
                    }
                }
                if (hasTicket)
                {
                    matched.Add($"{v.FirstName} {v.LastName}");
                }
            }

            target.OccupiedUntil = DateTime.Now.AddMinutes(minutes).ToString("HH:mm");
            target.CurrentMovie = movieTitle;
            target.ActiveViewers = matched;
            SaveHalls(halls);

            return $"OK|Зал {target.Name} занят до {target.OccupiedUntil}|Зрителей: {string.Join(";", matched)}";
        }
    }

    class Program
    {
        static async Task Main()
        {
            Console.OutputEncoding = Encoding.UTF8;
            const string url = "http://localhost:8080/";
            var storage = new CinemaStorage();

            var listener = new HttpListener();
            listener.Prefixes.Add(url);
            listener.Start();
            Console.WriteLine($"Сервер запущен: {url}");

            while (true)
            {
                HttpListenerContext ctx = await listener.GetContextAsync();
                _ = Task.Run(() => HandleRequest(ctx, storage));
            }
        }

        private static void HandleRequest(HttpListenerContext context, CinemaStorage storage)
        {
            HttpListenerRequest req = context.Request;
            HttpListenerResponse res = context.Response;
            res.ContentEncoding = Encoding.UTF8;
            res.ContentType = "text/plain; charset=utf-8";

            string path = (req.Url?.AbsolutePath ?? "/").TrimEnd('/').ToLowerInvariant();
            string body = "";
            int code = 200;

            if (req.HttpMethod == "GET")
            {
                if (path == "/movies")
                {
                    List<Movie> m = storage.GetMovies();
                    var sb = new StringBuilder();
                    for (int i = 0; i < m.Count; i++)
                        sb.AppendLine($"{m[i].Id}|{m[i].Title}|{m[i].Director}|{m[i].DurationMinutes}|{string.Join(";", m[i].Actors)}");
                    body = sb.ToString();
                }
                else if (path == "/employees")
                {
                    List<Employee> e = storage.GetEmployees();
                    var sb = new StringBuilder();
                    for (int i = 0; i < e.Count; i++)
                        sb.AppendLine($"{e[i].Id}|{e[i].FirstName}|{e[i].LastName}|{e[i].Position}|{e[i].Schedule}");
                    body = sb.ToString();
                }
                else if (path == "/viewers")
                {
                    List<Viewer> v = storage.GetViewers();
                    var sb = new StringBuilder();
                    for (int i = 0; i < v.Count; i++)
                        sb.AppendLine($"{v[i].Id}|{v[i].FirstName}|{v[i].LastName}|{string.Join(";", v[i].Tickets)}|{string.Join(";", v[i].FavoriteGenres)}");
                    body = sb.ToString();
                }
                else if (path == "/halls")
                {
                    List<Hall> h = storage.GetHalls();
                    var sb = new StringBuilder();
                    for (int i = 0; i < h.Count; i++)
                        sb.AppendLine($"{h[i].Id}|{h[i].Name}|{h[i].Capacity}|{h[i].OccupiedUntil}|{h[i].CurrentMovie}|{string.Join(";", h[i].ActiveViewers)}");
                    body = sb.ToString();
                }
                else
                {
                    code = 404;
                    body = "Неизвестный путь";
                }
            }
            else if (req.HttpMethod == "POST" && path == "/halls/start")
            {
                using var reader = new StreamReader(req.InputStream, Encoding.UTF8);
                string payload = reader.ReadToEnd().Trim();
                string[] parts = payload.Split('|');
                int hallId = parts.Length > 0 && int.TryParse(parts[0], out int hid) ? hid : 0;
                int minutes = parts.Length > 1 && int.TryParse(parts[1], out int min) ? min : 90;
                string movie = parts.Length > 2 ? parts[2] : "Сеанс";

                body = storage.StartSession(hallId, minutes, movie);
                if (body.StartsWith("ERR")) code = 400;
            }
            else
            {
                code = 405;
                body = "Метод не поддерживается";
            }

            byte[] buf = Encoding.UTF8.GetBytes(body);
            res.StatusCode = code;
            res.ContentLength64 = buf.Length;
            res.OutputStream.Write(buf, 0, buf.Length);
            res.OutputStream.Close();
        }
    }
}