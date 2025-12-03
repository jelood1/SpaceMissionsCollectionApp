using System;
using System.Collections.Generic;
using System.IO;
using System.Linq;
using System.Text.Json;
using System.Text.Json.Serialization;

namespace SpaceMissionsCollectionApp
{
    #region Доменные типы

    public enum MissionStatus
    {
        Planned,
        InProgress,
        Completed,
        Failed
    }

    public enum DroneKind
    {
        Scout,
        Miner,
        Gas
    }

    public enum WorldType
    {
        Planet,
        Asteroid,
        GasGiant
    }

    public struct SectorCoordinate
    {
        public int X { get; set; }
        public int Y { get; set; }
        public int Z { get; set; }

        public override string ToString()
        {
            return string.Format("[{0}; {1}; {2}]", X, Y, Z);
        }
    }

    public class TargetWorld
    {
        public string Name { get; set; }
        public WorldType Type { get; set; }
        public double Gravity { get; set; }

        public override string ToString()
        {
            return string.Format("{0} ({1}, g={2})", Name, Type, Gravity);
        }
    }

    public class Mission : IComparable<Mission>
    {
        public int Id { get; set; }

        public string CodeName { get; set; }
        public string Description { get; set; }

        public MissionStatus Status { get; set; }
        public DroneKind DroneKind { get; set; }

        public SectorCoordinate Sector { get; set; }
        public TargetWorld Target { get; set; }

        public int Priority { get; set; }
        public int CollectedSamples { get; set; }
        public double DistanceLy { get; set; }

        public DateTime CreatedAt { get; set; }

        public Mission()
        {
            CreatedAt = DateTime.Now;
        }

        public int CompareTo(Mission other)
        {
            if (ReferenceEquals(other, null)) return 1;

            int cmp = Priority.CompareTo(other.Priority);
            if (cmp != 0) return cmp;

            cmp = DistanceLy.CompareTo(other.DistanceLy);
            if (cmp != 0) return cmp;

            return Id.CompareTo(other.Id);
        }

        public override string ToString()
        {
            return string.Format(
                "Id={0}, CodeName={1}, Status={2}, Drone={3}, Priority={4}, Samples={5}, Dist={6} ly, Target={7} ({8}, g={9}), Sector={10}, CreatedAt={11}",
                Id,
                CodeName,
                Status,
                DroneKind,
                Priority,
                CollectedSamples,
                DistanceLy,
                Target != null ? Target.Name : "null",
                Target != null ? Target.Type.ToString() : "null",
                Target != null ? Target.Gravity.ToString() : "null",
                Sector,
                CreatedAt
            );
        }
    }

    #endregion

    public class MissionManager
    {
        private readonly Dictionary<int, Mission> _missions = new Dictionary<int, Mission>();
        private readonly DateTime _initTime;
        private int _nextId = 1;
        private readonly string _filePath;

        public MissionManager(string filePath)
        {
            _filePath = filePath;
            _initTime = DateTime.Now;
            LoadFromFile();
        }

        #region Загрузка / сохранение

        private void LoadFromFile()
        {
            if (!File.Exists(_filePath))
            {
                Console.WriteLine("Файл \"{0}\" не найден. Коллекция будет пустой.", _filePath);
                return;
            }

            try
            {
                string json = File.ReadAllText(_filePath);

                var options = new JsonSerializerOptions
                {
                    PropertyNameCaseInsensitive = true
                };

                options.Converters.Add(new JsonStringEnumConverter());

                List<Mission> list = JsonSerializer.Deserialize<List<Mission>>(json, options);

                if (list == null)
                {
                    Console.WriteLine("Ошибка десериализации. Коллекция будет пустой.");
                    return;
                }

                _missions.Clear();

                foreach (Mission m in list)
                {
                    _missions[m.Id] = m;
                    if (m.Id >= _nextId)
                        _nextId = m.Id + 1;
                }

                Console.WriteLine("Загружено миссий: {0}", _missions.Count);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при чтении файла: {0}", ex.Message);
                Console.WriteLine("Коллекция будет пустой.");
            }
        }

        public void SaveToFile()
        {
            try
            {
                var list = new List<Mission>(_missions.Values);

                var options = new JsonSerializerOptions
                {
                    WriteIndented = true
                };
                options.Converters.Add(new JsonStringEnumConverter());

                string json = JsonSerializer.Serialize(list, options);

                File.WriteAllText(_filePath, json);

                Console.WriteLine("Коллекция сохранена в \"{0}\"", _filePath);
            }
            catch (Exception ex)
            {
                Console.WriteLine("Ошибка при сохранении файла: {0}", ex.Message);
            }
        }

        #endregion

        #region Команды

        public void PrintHelp()
        {
            Console.WriteLine("help - помощь");
            Console.WriteLine("info - информация о коллекции");
            Console.WriteLine("show - показать все элементы");
            Console.WriteLine("insert - добавить миссию");
            Console.WriteLine("update id - обновить миссию");
            Console.WriteLine("remove_key id - удалить миссию");
            Console.WriteLine("clear - очистить коллекцию");
            Console.WriteLine("save - сохранить");
            Console.WriteLine("execute_script file - выполнить скрипт");
            Console.WriteLine("replace_if_lower id - заменить если новая меньше");
            Console.WriteLine("filter_status STATUS - фильтр по статусу");
            Console.WriteLine("group_by_status - группировка по статусу");
            Console.WriteLine("exit - выход");
        }

        public void PrintInfo()
        {
            Console.WriteLine("Тип коллекции: Dictionary<int, Mission>");
            Console.WriteLine("Дата инициализации: {0}", _initTime);
            Console.WriteLine("Количество элементов: {0}", _missions.Count);
        }

        public void ShowAll()
        {
            foreach (var m in _missions.Values)
                Console.WriteLine(m);
        }

        public void InsertMissionInteractive()
        {
            Mission m = ReadMissionFromConsole();
            m.Id = _nextId++;
            _missions[m.Id] = m;
            Console.WriteLine("Добавлена миссия Id={0}", m.Id);
        }

        public void UpdateMissionInteractive(int id)
        {
            if (!_missions.ContainsKey(id))
            {
                Console.WriteLine("Миссии с таким Id нет.");
                return;
            }

            Mission old = _missions[id];
            Mission m = ReadMissionFromConsole();
            m.Id = id;
            m.CreatedAt = old.CreatedAt;

            _missions[id] = m;
            Console.WriteLine("Миссия обновлена.");
        }

        public void RemoveByKey(int id)
        {
            if (_missions.Remove(id))
                Console.WriteLine("Удалено.");
            else
                Console.WriteLine("Id не найден.");
        }

        public void Clear()
        {
            _missions.Clear();
            Console.WriteLine("Коллекция очищена.");
        }

        public void ReplaceIfLower(int id)
        {
            if (!_missions.ContainsKey(id))
            {
                Console.WriteLine("Id не найден.");
                return;
            }

            Mission oldMission = _missions[id];
            Mission newMission = ReadMissionFromConsole();
            newMission.Id = id;
            newMission.CreatedAt = oldMission.CreatedAt;

            if (newMission.CompareTo(oldMission) < 0)
            {
                _missions[id] = newMission;
                Console.WriteLine("Заменено.");
            }
            else
            {
                Console.WriteLine("Новая миссия не \"меньше\" старой.");
            }
        }

        public void FilterByStatus(string status)
        {
            MissionStatus st;
            if (!Enum.TryParse(status, true, out st))
            {
                Console.WriteLine("Статус неверный.");
                return;
            }

            foreach (Mission m in _missions.Values)
                if (m.Status == st)
                    Console.WriteLine(m);
        }

        public void GroupByStatus()
        {
            foreach (var group in _missions.Values.GroupBy(m => m.Status))
            {
                Console.WriteLine("=== {0} ===", group.Key);
                foreach (var m in group)
                    Console.WriteLine(m);
            }
        }

        #endregion

        #region Ввод объекта

        private Mission ReadMissionFromConsole()
        {
            Mission m = new Mission();

            m.CodeName = ReadRequired("Кодовое имя: ");
            Console.Write("Описание: ");
            m.Description = Console.ReadLine();

            m.Status = ReadEnum<MissionStatus>("Статус (Planned, InProgress, Completed, Failed): ");
            m.DroneKind = ReadEnum<DroneKind>("Тип дрона (Scout, Miner, Gas): ");

            SectorCoordinate s = new SectorCoordinate();
            s.X = ReadInt("Sector X: ");
            s.Y = ReadInt("Sector Y: ");
            s.Z = ReadInt("Sector Z: ");
            m.Sector = s;

            TargetWorld t = new TargetWorld();
            t.Name = ReadRequired("Название мира: ");
            t.Type = ReadEnum<WorldType>("Тип мира: ");
            t.Gravity = ReadDouble("Гравитация (>0): ", v => v > 0, "Гравитация должна быть > 0");
            m.Target = t;

            m.Priority = ReadInt("Приоритет (1-10): ");
            m.CollectedSamples = ReadInt("Собрано образцов: ");
            m.DistanceLy = ReadDouble("Расстояние (>0): ", v => v > 0, "Расстояние > 0");

            return m;
        }

        private string ReadRequired(string text)
        {
            while (true)
            {
                Console.Write(text);
                string s = Console.ReadLine();
                if (!string.IsNullOrWhiteSpace(s))
                    return s;
                Console.WriteLine("Не может быть пустым.");
            }
        }

        private int ReadInt(string text)
        {
            while (true)
            {
                Console.Write(text);
                int v;
                if (int.TryParse(Console.ReadLine(), out v))
                    return v;

                Console.WriteLine("Ошибка. Введите число.");
            }
        }

        private double ReadDouble(string text, Func<double, bool> predicate, string error)
        {
            while (true)
            {
                Console.Write(text);
                double v;
                if (double.TryParse(Console.ReadLine(), System.Globalization.NumberStyles.Any,
                    System.Globalization.CultureInfo.InvariantCulture, out v))
                {
                    if (predicate(v)) return v;
                    Console.WriteLine(error);
                }
                else
                {
                    Console.WriteLine("Ошибка. Используйте точку.");
                }
            }
        }

        private T ReadEnum<T>(string text) where T : struct
        {
            while (true)
            {
                Console.Write(text);
                string s = Console.ReadLine();

                T value;
                if (Enum.TryParse<T>(s, true, out value))
                    return value;

                Console.WriteLine("Неверное значение. Допустимые: {0}",
                    string.Join(", ", Enum.GetNames(typeof(T))));
            }
        }

        #endregion

        #region Execute Script

        public void ExecuteScript(string file)
        {
            if (!File.Exists(file))
            {
                Console.WriteLine("Файл не найден.");
                return;
            }

            foreach (string raw in File.ReadAllLines(file))
            {
                string line = raw.Trim();
                if (string.IsNullOrWhiteSpace(line) || line.StartsWith("#"))
                    continue;

                Console.WriteLine(">>> " + line);
                ProcessCommand(line, true);
            }
        }

        #endregion

        public bool ProcessCommand(string input, bool fromScript)
        {
            string[] parts = input.Split(new[] { ' ' }, 2);
            string cmd = parts[0].ToLower();
            string arg = parts.Length > 1 ? parts[1] : "";

            switch (cmd)
            {
                case "help": PrintHelp(); break;
                case "info": PrintInfo(); break;
                case "show": ShowAll(); break;
                case "insert": InsertMissionInteractive(); break;

                case "update":
                    int idU;
                    if (int.TryParse(arg, out idU))
                        UpdateMissionInteractive(idU);
                    break;

                case "remove_key":
                    int idR;
                    if (int.TryParse(arg, out idR))
                        RemoveByKey(idR);
                    break;

                case "clear": Clear(); break;
                case "save": SaveToFile(); break;

                case "execute_script":
                    ExecuteScript(arg);
                    break;

                case "replace_if_lower":
                    int idL;
                    if (int.TryParse(arg, out idL))
                        ReplaceIfLower(idL);
                    break;

                case "filter_status":
                    FilterByStatus(arg);
                    break;

                case "group_by_status":
                    GroupByStatus();
                    break;

                case "exit":
                    if (!fromScript)
                        return false;
                    break;

                default:
                    Console.WriteLine("Неизвестная команда.");
                    break;
            }

            return true;
        }
    }

    public class Program
    {
        public static void Main(string[] args)
        {
            Console.OutputEncoding = System.Text.Encoding.UTF8;

            string path = "missions.json";
            Console.Write("Введите путь к JSON-файлу (Enter для missions.json): ");
            string inp = Console.ReadLine();
            if (!string.IsNullOrWhiteSpace(inp))
                path = inp;

            MissionManager m = new MissionManager(path);

            while (true)
            {
                Console.Write("> ");
                string cmd = Console.ReadLine();
                if (!m.ProcessCommand(cmd, false))
                    break;
            }
        }
    }
}
