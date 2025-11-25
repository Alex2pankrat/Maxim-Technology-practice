using System;
using System.Collections.Generic;
using System.Linq;
using BenchmarkDotNet.Attributes;
using BenchmarkDotNet.Order;

namespace AlekseyPankratov
{
    [MemoryDiagnoser]
    [Orderer(SummaryOrderPolicy.FastestToSlowest)]
    [RankColumn]
    public class AlgorithmBenchmarks
    {
        private MapService mapService;
        private Order order;
        private const int DriverCount = 500;
        private const int MapSize = 100;
        private readonly BruteForceAlgorithm bruteForceAlg = new BruteForceAlgorithm();
        private readonly SpiralSearchAlgorithm spiralSearchAlg = new SpiralSearchAlgorithm();
        private readonly ExpandingSquareAlgorithm expandingSquareAlg = new ExpandingSquareAlgorithm();

        [GlobalSetup]
        public void Setup()
        {
            mapService = new MapService(MapSize, MapSize);
            var random = new Random(42);

            int driversAdded = 0;
            int driverId = 1;
            int maxAttempts = DriverCount * 10;

            while (driversAdded < DriverCount && maxAttempts > 0)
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
                }
                maxAttempts--;
            }

            int orderAttempts = mapService.Width * mapService.Height;
            while (orderAttempts > 0)
            {
                int x = random.Next(0, mapService.Width);
                int y = random.Next(0, mapService.Height);
                var orderPosition = new Point(x, y);

                bool isOccupied = mapService.GetAllDrivers().Any(d => d.Position.Equals(orderPosition));
                if (!isOccupied)
                {
                    order = new Order(orderPosition);
                    break;
                }
                orderAttempts--;
            }

            if (order == null)
            {
                order = new Order(new Point(0, 0));
            }
        }

        [Benchmark]
        public List<Driver> BruteForce() => bruteForceAlg.FindNearestDrivers(mapService, order.Position, 5);

        [Benchmark]
        public List<Driver> SpiralSearch() => spiralSearchAlg.FindNearestDrivers(mapService, order.Position, 5);

        [Benchmark]
        public List<Driver> ExpandingSquare() => expandingSquareAlg.FindNearestDrivers(mapService, order.Position, 5);
    }
}
