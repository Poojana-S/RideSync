using System.Threading.Channels;
using RideSync.Entity;

namespace RideSync.Service
{
    public class LocationPingProducer
    {
        private readonly int _driverId;
        private decimal _latitude;
        private decimal _longitude;
        private readonly decimal _minLatitude;
        private readonly decimal _maxLatitude;
        private readonly decimal _minLongitude;
        private readonly decimal _maxLongitude;

        public int DriverId => _driverId;
        public decimal Latitude => _latitude;
        public decimal Longitude => _longitude;

        public LocationPingProducer(
            int driverId,
            decimal startLatitude,
            decimal startLongitude,
            decimal minLatitude = 10.95m,
            decimal maxLatitude = 11.20m,
            decimal minLongitude = 75.95m,
            decimal maxLongitude = 76.20m)
        {
            if (driverId <= 0)
            {
                throw new ArgumentException("Driver ID must be positive.", nameof(driverId));
            }
            if (startLatitude < -90m || startLatitude > 90m)
            {
                throw new ArgumentException("Start latitude must be between -90 and 90.", nameof(startLatitude));
            }
            if (startLongitude < -180m || startLongitude > 180m)
            {
                throw new ArgumentException("Start longitude must be between -180 and 180.", nameof(startLongitude));
            }

            _driverId = driverId;
            _latitude = startLatitude;
            _longitude = startLongitude;
            _minLatitude = minLatitude;
            _maxLatitude = maxLatitude;
            _minLongitude = minLongitude;
            _maxLongitude = maxLongitude;
        }

        public async Task StartAsync(ChannelWriter<LocationPing> writer, CancellationToken cancellationToken)
        {
            if (writer == null)
            {
                throw new ArgumentNullException(nameof(writer));
            }

            try
            {
                LocationPing initialPing = new LocationPing(0, _driverId, _latitude, _longitude, DateTime.UtcNow);
                await writer.WriteAsync(initialPing, cancellationToken);

                while (!cancellationToken.IsCancellationRequested)
                {
                    int delayMs = Random.Shared.Next(2000, 3001);
                    await Task.Delay(delayMs, cancellationToken);

                    AdvanceAlongRandomizedRoute();

                    LocationPing ping = new LocationPing(
                        0,
                        _driverId,
                        _latitude,
                        _longitude,
                        DateTime.UtcNow);

                    await writer.WriteAsync(ping, cancellationToken);
                }
            }
            catch (OperationCanceledException)
            {
                // Graceful shutdown
            }
            catch (ChannelClosedException)
            {
                // Channel closed on shutdown
            }
        }

        private void AdvanceAlongRandomizedRoute()
        {
            decimal latDelta = (decimal)((Random.Shared.NextDouble() - 0.5) * 0.002);
            decimal lngDelta = (decimal)((Random.Shared.NextDouble() - 0.5) * 0.002);

            decimal nextLat = Math.Clamp(_latitude + latDelta, _minLatitude, _maxLatitude);
            decimal nextLng = Math.Clamp(_longitude + lngDelta, _minLongitude, _maxLongitude);

            _latitude = Math.Round(nextLat, 6);
            _longitude = Math.Round(nextLng, 6);
        }
    }
}
