using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Running;

namespace AlekseyPankratov
{
    // Структура, представляющая ячейку с координатами X и Y
    public struct Point
    {
        public int X { get; }
        public int Y { get; }

        public Point(int x, int y)
        {
            X = x;
            Y = y;
        }

        // Вычисляет расстояние до другой точки
        public double DistanceTo(Point other)
        {
            int dx = X - other.X;
            int dy = Y - other.Y;
            return Math.Sqrt(dx * dx + dy * dy);
        }

        public override string ToString()
        {
            return $"({X}, {Y})";
        }

        public override bool Equals(object obj)
        {
            return obj is Point point && X == point.X && Y == point.Y;
        }

        public override int GetHashCode()
        {
            return HashCode.Combine(X, Y);
        }
    }

    // Класс, представляющий водителя с уникальным ID и позицией
    public class Driver
    {
        public int Id { get; }
        public Point Position { get; set; }

        public Driver(int id, Point position)
        {
            Id = id;
            Position = position;
        }

        public override string ToString()
        {
            return $"Водитель {Id} в {Position}";
        }
    }

    // Класс, представляющий заказ с позицией
    public class Order
    {
        public Point Position { get; }

        public Order(Point position)
        {
            Position = position;
        }

        public override string ToString()
        {
            return $"Заказ в {Position}";
        }
    }

    // Интерфейс для сервиса карты
    public interface IMapService
    {
        void AddDriver(Driver driver);
        void UpdateDriverPosition(int driverId, Point newPosition);
        void RemoveDriver(int driverId);
        List<Driver> GetNearestDrivers(Point orderPosition, int count);
        bool IsValidPosition(Point position);
    }

    // Реализация сервиса карты
    public class MapService : IMapService
    {
        private Dictionary<int, Driver> _drivers;
        private int _width;
        private int _height;
        // Сетка для отслеживания местоположения водителей, true - занято
        private bool[,] _grid;

        public MapService(int width, int height)
        {
            _width = width;
            _height = height;
            _drivers = new Dictionary<int, Driver>();
            _grid = new bool[width, height]; // Инициализировать пустую сетку
        }

        public void AddDriver(Driver driver)
        {
            if (!IsValidPosition(driver.Position))
            {
                throw new ArgumentException($"Позиция {driver.Position} находится за пределами карты.");
            }

            // Проверить, есть ли уже водитель в этой позиции
            if (_grid[driver.Position.X, driver.Position.Y])
            {
                throw new ArgumentException($"Водитель уже находится на позиции {driver.Position}");
            }

            _drivers[driver.Id] = driver;
            _grid[driver.Position.X, driver.Position.Y] = true; // Отметить позицию как занятую
        }

        public void UpdateDriverPosition(int driverId, Point newPosition)
        {
            if (!IsValidPosition(newPosition))
            {
                throw new ArgumentException($"Позиция {newPosition} находится за пределами карты.");
            }

            if (_drivers.TryGetValue(driverId, out Driver driver))
            {
                // Проверить, есть ли уже водитель в новой позиции
                if (_grid[newPosition.X, newPosition.Y])
                {
                    throw new ArgumentException($"Водитель уже есть на позиции {newPosition}");
                }

                // Отметить старую позицию как свободную
                _grid[driver.Position.X, driver.Position.Y] = false;

                driver.Position = newPosition;

                // Отметить новую позицию как занятую
                _grid[driver.Position.X, driver.Position.Y] = true;
            }
            else
            {
                throw new ArgumentException($"Водителя с ID {driverId} не существует.");
            }
        }

        public void RemoveDriver(int driverId)
        {
            if (_drivers.TryGetValue(driverId, out Driver driver))
            {
                // Отметить позицию как свободную
                _grid[driver.Position.X, driver.Position.Y] = false;
                _drivers.Remove(driverId);
            }
        }

        public List<Driver> GetNearestDrivers(Point orderPosition, int count)
        {
            var allDrivers = _drivers.Values.ToList();
            return allDrivers
                .OrderBy(driver => driver.Position.DistanceTo(orderPosition))
                .Take(count)
                .ToList();
        }

        public bool IsValidPosition(Point position)
        {
            return position.X >= 0 && position.X < _width && position.Y >= 0 && position.Y < _height;
        }

        // Получить всех водителей
        public List<Driver> GetAllDrivers()
        {
            return _drivers.Values.ToList();
        }

        public int Width => _width;

        public int Height => _height;
    }

    // Интерфейс для алгоритмов поиска водителей
    public interface IDriverFindingAlgorithm
    {
        List<Driver> FindNearestDrivers(MapService mapService, Point orderPosition, int count);
    }

    // Алгоритм 1: Прямой перебор - Вычисляет расстояния до всех водителей и сортирует
    public class BruteForceAlgorithm : IDriverFindingAlgorithm
    {
        public List<Driver> FindNearestDrivers(MapService mapService, Point orderPosition, int count)
        {
            var allDrivers = mapService.GetAllDrivers();
            return allDrivers
                .OrderBy(driver => driver.Position.DistanceTo(orderPosition))
                .ThenBy(driver => driver.Id)
                .Take(count)
                .ToList();
        }
    }

    // Алгоритм 2: Спиральный поиск - Поиск в расширяющемся спиральном паттерне от местоположения заказа
    public class SpiralSearchAlgorithm : IDriverFindingAlgorithm
    {
        public List<Driver> FindNearestDrivers(MapService mapService, Point orderPosition, int count)
        {
            var foundDrivers = new List<Driver>();
            var checkedPositions = new HashSet<Point>();
            var allDrivers = mapService.GetAllDrivers();

            // Проверить начальную позицию
            TryAddDriverAtPosition(orderPosition.X, orderPosition.Y, allDrivers, foundDrivers, checkedPositions, mapService);

            // Направления: 0:Вправо, 1:Вниз, 2:Влево, 3:Вверх
            int[] dx = { 1, 0, -1, 0 };
            int[] dy = { 0, 1, 0, -1 };

            int x = orderPosition.X;
            int y = orderPosition.Y;
            int direction = 0;
            int segmentLength = 1;
            int stepsInCurrentSegment = 0;
            int turns = 0;

            int maxRadius = Math.Max(mapService.Width, mapService.Height) * 2;

            while (true)
            {
                // Движение по спирали
                x += dx[direction];
                y += dy[direction];
                stepsInCurrentSegment++;

                // Проверяем новый квадрат
                TryAddDriverAtPosition(x, y, allDrivers, foundDrivers, checkedPositions, mapService);

                // Проверка условия выхода
                if (foundDrivers.Count >= count)
                {
                    double maxDist = foundDrivers.OrderBy(d => d.Position.DistanceTo(orderPosition)).Take(count).Last().Position.DistanceTo(orderPosition);
                    int squareProxyRadius = Math.Max(Math.Abs(x - orderPosition.X), Math.Abs(y - orderPosition.Y));
                    if (squareProxyRadius > maxDist)
                    {
                        break;
                    }
                }

                // Поворот спирали
                if (stepsInCurrentSegment == segmentLength)
                {
                    stepsInCurrentSegment = 0;
                    direction = (direction + 1) % 4;
                    turns++;
                    if (turns % 2 == 0)
                    {
                        segmentLength++;
                    }
                }

                if (Math.Abs(x - orderPosition.X) > maxRadius || Math.Abs(y - orderPosition.Y) > maxRadius)
                {
                    break;
                }
            }

            return foundDrivers
                .OrderBy(driver => driver.Position.DistanceTo(orderPosition))
                .ThenBy(driver => driver.Id)
                .Take(count)
                .ToList();
        }

        private void TryAddDriverAtPosition(int x, int y, List<Driver> allDrivers, List<Driver> foundDrivers,
                                           HashSet<Point> checkedPositions, MapService mapService)
        {
            var pos = new Point(x, y);
            if (mapService.IsValidPosition(pos) && checkedPositions.Add(pos))
            {
                var driverAtPos = allDrivers.FirstOrDefault(d => d.Position.Equals(pos));
                if (driverAtPos != null)
                {
                    foundDrivers.Add(driverAtPos);
                }
            }
        }
    }

    // Алгоритм 3: Поиск по расширяющемуся квадрату (3x3, 5x5 и т.д.)
    public class ExpandingSquareAlgorithm : IDriverFindingAlgorithm
    {
        public List<Driver> FindNearestDrivers(MapService mapService, Point orderPosition, int count)
        {
            var foundDrivers = new List<Driver>();
            var allDrivers = mapService.GetAllDrivers();
            var checkedPositions = new HashSet<Point>();

            int centerX = orderPosition.X;
            int centerY = orderPosition.Y;

            TryAddDriverAtPosition(centerX, centerY, allDrivers, foundDrivers, checkedPositions, mapService);

            int radius = 1;
            int maxRadius = Math.Max(mapService.Width, mapService.Height) * 2;

            while (radius < maxRadius)
            {
                // Поиск по периметру квадрата
                for (int i = -radius; i <= radius; i++)
                {
                    TryAddDriverAtPosition(centerX + i, centerY - radius, allDrivers, foundDrivers, checkedPositions, mapService);
                    TryAddDriverAtPosition(centerX + i, centerY + radius, allDrivers, foundDrivers, checkedPositions, mapService);
                    TryAddDriverAtPosition(centerX - radius, centerY + i, allDrivers, foundDrivers, checkedPositions, mapService);
                    TryAddDriverAtPosition(centerX + radius, centerY + i, allDrivers, foundDrivers, checkedPositions, mapService);
                }

                // Проверка условия выхода
                if (foundDrivers.Count >= count)
                {
                    double maxDist = foundDrivers.OrderBy(d => d.Position.DistanceTo(orderPosition)).Take(count).Last().Position.DistanceTo(orderPosition);
                    if (radius > maxDist)
                    {
                        break;
                    }
                }

                radius++;
            }

            return foundDrivers
                .OrderBy(d => d.Position.DistanceTo(orderPosition))
                .ThenBy(d => d.Id)
                .Take(count)
                .ToList();
        }

        private void TryAddDriverAtPosition(int x, int y, List<Driver> allDrivers, List<Driver> foundDrivers,
                                           HashSet<Point> checkedPositions, MapService mapService)
        {
            var pos = new Point(x, y);
            if (mapService.IsValidPosition(pos) && checkedPositions.Add(pos))
            {
                var driverAtPos = allDrivers.FirstOrDefault(d => d.Position.Equals(pos));
                if (driverAtPos != null)
                {
                    foundDrivers.Add(driverAtPos);
                }
            }
        }
    }

    class Program
    {
        static MapService mapService;
        static Random random = new Random();

        static void Main(string[] args)
        {
            Console.WriteLine("Выберите режим работы:");
            Console.WriteLine("1. Обычный (демонстрация)");
            Console.WriteLine("2. Сравнение производительности");
            Console.Write("Введите 1 или 2: ");
            string choice = Console.ReadLine();

            if (choice == "2")
            {
                var summary = BenchmarkRunner.Run<AlgorithmBenchmarks>();
                Console.WriteLine(summary);
            }
            else
            {
                SetupMapSize();
                PopulateDrivers();
                Order order = PlaceOrder();
                Console.WriteLine($"\nНовый заказ в: {order.Position}");

                var bruteForceAlg = new BruteForceAlgorithm();
                var spiralSearchAlg = new SpiralSearchAlgorithm();
                var expandingSquareAlg = new ExpandingSquareAlgorithm();

                int count = 5;
                Console.WriteLine($"\nПоиск {count} ближайших водителей с использованием разных алгоритмов...");

                var bruteForceResult = bruteForceAlg.FindNearestDrivers(mapService, order.Position, count);
                Console.WriteLine("\n Алгоритм прямого перебора");
                PrintResults(bruteForceResult, order.Position);

                var spiralSearchResult = spiralSearchAlg.FindNearestDrivers(mapService, order.Position, count);
                Console.WriteLine("\n Алгоритм спирального поиска");
                PrintResults(spiralSearchResult, order.Position);

                var expandingSquareResult = expandingSquareAlg.FindNearestDrivers(mapService, order.Position, count);
                Console.WriteLine("\n Алгоритм поиска по расширяющемуся квадрату");
                PrintResults(expandingSquareResult, order.Position);
            }
        }

        static void SetupMapSize()
        {
            Console.WriteLine("Укажите размерность карты N M (например: 20 30).");
            Console.WriteLine("Нажмите Enter для продолжения с размерностью 10 на 10.");
            string input = Console.ReadLine();

            int n = 10, m = 10;
            if (!string.IsNullOrWhiteSpace(input))
            {
                var parts = input.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[0], out int parsedN) && int.TryParse(parts[1], out int parsedM))
                {
                    n = parsedN;
                    m = parsedM;
                }
                else
                {
                    Console.WriteLine("Неверный формат. Используется размер по умолчанию 10x10.");
                }
            }
            mapService = new MapService(n, m);
            Console.WriteLine($"Создана карта размером {n}x{m}.\n");
        }

        static void PopulateDrivers()
        {
            Console.WriteLine("Выберите способ добавления водителей:");
            Console.WriteLine("1. Добавить водителей вручную");
            Console.WriteLine("2. Сгенерировать N водителей");
            Console.WriteLine("Нажмите Enter, чтобы сгенерировать 10 водителей.");
            string choice = Console.ReadLine();

            if (choice == "1")
            {
                AddDriversManually();
            }
            else if (choice == "2")
            {
                Console.Write("Введите количество водителей для генерации: ");
                string countInput = Console.ReadLine();
                if (int.TryParse(countInput, out int count))
                {
                    GenerateRandomDrivers(count);
                }
                else
                {
                    Console.WriteLine("Неверный формат. Будет сгенерировано 10 водителей.");
                    GenerateRandomDrivers(10);
                }
            }
            else
            {
                GenerateRandomDrivers(10);
            }
        }

        static void AddDriversManually()
        {
            int driverId = 1;
            while (true)
            {
                Console.WriteLine($"Добавление водителя ID {driverId}. Введите координаты X Y (или Enter для завершения):");
                string input = Console.ReadLine();
                if (string.IsNullOrWhiteSpace(input))
                {
                    break;
                }

                var parts = input.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                {
                    var position = new Point(x, y);
                    try
                    {
                        mapService.AddDriver(new Driver(driverId, position));
                        Console.WriteLine($"Водитель {driverId} добавлен в {position}.");
                        driverId++;
                    }
                    catch (ArgumentException ex)
                    {
                        Console.WriteLine($"Ошибка: {ex.Message}");
                    }
                }
                else
                {
                    Console.WriteLine("Неверный формат координат.");
                }
            }
        }

        static void GenerateRandomDrivers(int count)
        {
            int driversAdded = 0;
            int maxAttempts = count * 100;
            int attempts = 0;
            int driverId = 1;

            while (driversAdded < count && attempts < maxAttempts)
            {
                int x = random.Next(0, mapService.Width);
                int y = random.Next(0, mapService.Height);
                var position = new Point(x, y);

                try
                {
                    mapService.AddDriver(new Driver(driverId, position));
                    driversAdded++;
                    driverId++;
                }
                catch (ArgumentException)
                {
                    // Позиция занята
                }
                attempts++;
            }

            Console.WriteLine($"Сгенерировано и добавлено {driversAdded} водителей.");
        }

        static Order PlaceOrder()
        {
            Console.WriteLine("\nВведите координаты X Y для заказа.");
            Console.WriteLine("Нажмите Enter для случайного размещения заказа.");
            string input = Console.ReadLine();

            if (string.IsNullOrWhiteSpace(input))
            {
                int maxAttempts = mapService.Width * mapService.Height;
                for (int i = 0; i < maxAttempts; i++)
                {
                    int x = random.Next(0, mapService.Width);
                    int y = random.Next(0, mapService.Height);
                    bool isOccupied = mapService.GetAllDrivers().Any(d => d.Position.X == x && d.Position.Y == y);
                    if (!isOccupied)
                    {
                        return new Order(new Point(x, y));
                    }
                }
                Console.WriteLine("Не удалось найти свободное место для случайного заказа.");
                return new Order(new Point(0, 0));
            }
            else
            {
                var parts = input.Split(new[] { ' ', ',' }, StringSplitOptions.RemoveEmptyEntries);
                if (parts.Length == 2 && int.TryParse(parts[0], out int x) && int.TryParse(parts[1], out int y))
                {
                    return new Order(new Point(x, y));
                }
                else
                {
                    Console.WriteLine("Неверный формат. Заказ будет размещен в (0,0).");
                    return new Order(new Point(0, 0));
                }
            }
        }

        static void PrintResults(List<Driver> drivers, Point orderPosition)
        {
            if (drivers.Count == 0)
            {
                Console.WriteLine(" Водители не найдены.");
                return;
            }

            for (int i = 0; i < drivers.Count; i++)
            {
                var distance = drivers[i].Position.DistanceTo(orderPosition);
                Console.WriteLine($"  {i + 1}. {drivers[i]} - Расстояние: {distance:F2}");
            }
        }
    }

}