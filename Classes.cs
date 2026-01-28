using DotSpatial.Projections;

namespace BusStopWebJob
{

    public class StopPoint
    {
        public string AtcoCode { get; set; }

        public string? CommonName { get; set; }
        public Location Location { get; set; }

    }

    public class Location
    {
        public string GridType { get; set; }
        public string Easting { get; set; }
        public string Northing { get; set; }
        public float? Longitude { get; set; }
        public float? Latitude { get; set; }

        public void EnsureLatLong()
        {
            if (Latitude.HasValue && Longitude.HasValue)
            {
                return; // Already provided, no conversion needed
            }

            if (GridType != "UKOS" || string.IsNullOrEmpty(Easting) || string.IsNullOrEmpty(Northing))
            {
                return; // Incompatible or insufficient data for conversion
            }

            var convertedData = ConvertUKOSToWGS84(double.Parse(Easting), double.Parse(Northing));

            Latitude = (float)convertedData[0];
            Longitude = (float)convertedData[1];
        }

        private double[] ConvertUKOSToWGS84(double easting, double northing)
        {

            // Define source projection (OSGB36 - British National Grid)
            ProjectionInfo osgb36 = KnownCoordinateSystems.Projected.NationalGrids.BritishNationalGridOSGB36;

            // Define target projection (WGS84)
            ProjectionInfo wgs84 = KnownCoordinateSystems.Geographic.World.WGS1984;

            // Example British National Grid Coordinates (Easting/Northing for London)
            double[] xy = { easting, northing };
            double[] z = { 0 };

            // Transform to Lat/Lng
            Reproject.ReprojectPoints(xy, z, osgb36, wgs84, 0, 1);

            return xy;
        }

    }
}

