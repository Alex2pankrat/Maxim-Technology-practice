using NUnit.Framework;
using System;
using System.Collections.Generic;
using System.Linq;
using AlekseyPankratov;

namespace AlekseyPankratov.Tests
{
    [TestFixture]
    public class AlgorithmTests
    {
        private readonly BruteForceAlgorithm bruteForce = new BruteForceAlgorithm();
        private readonly SpiralSearchAlgorithm spiralSearch = new SpiralSearchAlgorithm();
        private readonly ExpandingSquareAlgorithm expandingSquare = new ExpandingSquareAlgorithm();

        [Test]
        public void LargeMapWithRandomDrivers_AllAlgorithms_ShouldPass()
        {
            var random = new Random(42); // Фиксированное значение для воспроизводимости
            var mapSize = 50;
            var driverCount = 100;
            var drivers = new List<Driver>();
            var map = new MapService(mapSize, mapSize);

            for (int i = 0; i < driverCount; i++)
            {
                while (true)
                {
                    try
                    {
                        var driver = new Driver(i + 1, new Point(random.Next(0, mapSize), random.Next(0, mapSize)));
                        map.AddDriver(driver);
                        drivers.Add(driver);
                        break;
                    }
                    catch (ArgumentException) { /* Позиция занята, пробуем снова */ }
                }
            }
            var order = new Order(new Point(random.Next(0, mapSize), random.Next(0, mapSize)));

            var expectedDriverIds = drivers
                .OrderBy(d => d.Position.DistanceTo(order.Position))
                .ThenBy(d => d.Id)
                .Take(5)
                .Select(d => d.Id)
                .ToList();

            var bruteForceResult = bruteForce.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, bruteForceResult.Select(d => d.Id).ToList(), "BruteForce не прошел на сгенерированной карте.");

            var spiralResult = spiralSearch.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, spiralResult.Select(d => d.Id).ToList(), "SpiralSearch не прошел на сгенерированной карте.");

            var squareResult = expandingSquare.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, squareResult.Select(d => d.Id).ToList(), "ExpandingSquare не прошел на сгенерированной карте.");
        }

        [Test]
        public void FewerThanFiveDrivers_AllAlgorithms_ShouldPass()
        {
            var map = new MapService(10, 10);
            map.AddDriver(new Driver(1, new Point(1, 1)));
            map.AddDriver(new Driver(2, new Point(8, 8)));
            map.AddDriver(new Driver(3, new Point(5, 5)));
            var order = new Order(new Point(0, 0));
            var expectedDriverIds = new List<int> { 1, 3, 2 };

            var bruteForceResult = bruteForce.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, bruteForceResult.Select(d => d.Id).ToList(), "BruteForce не справился, когда водителей меньше 5.");

            var spiralResult = spiralSearch.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, spiralResult.Select(d => d.Id).ToList(), "SpiralSearch не справился, когда водителей меньше 5.");

            var squareResult = expandingSquare.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, squareResult.Select(d => d.Id).ToList(), "ExpandingSquare не справился, когда водителей меньше 5.");
        }

        [Test]
        public void NoDrivers_AllAlgorithms_ShouldReturnEmpty()
        {
            var map = new MapService(10, 10);
            var order = new Order(new Point(5, 5));
            var expectedDriverIds = new List<int>();

            var bruteForceResult = bruteForce.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, bruteForceResult.Select(d => d.Id).ToList(), "BruteForce должен вернуть пустой список, если нет водителей.");

            var spiralResult = spiralSearch.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, spiralResult.Select(d => d.Id).ToList(), "SpiralSearch должен вернуть пустой список, если нет водителей.");

            var squareResult = expandingSquare.FindNearestDrivers(map, order.Position, 5);
            CollectionAssert.AreEqual(expectedDriverIds, squareResult.Select(d => d.Id).ToList(), "ExpandingSquare должен вернуть пустой список, если нет водителей.");
        }
    }
}