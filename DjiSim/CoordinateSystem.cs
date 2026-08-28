using System;

namespace Aero.DjiSim
{
    /// <summary>
    /// High-precision geographic coordinate (WGS84)
    /// Uses double precision for ~0.1mm accuracy
    /// </summary>
    public struct GeoCoordinate
    {
        public double latitude;    // degrees (-90 to 90)
        public double longitude;   // degrees (-180 to 180)
        public double altitude;    // meters above ellipsoid
        
        public GeoCoordinate(double lat, double lon, double alt = 0)
        {
            latitude = lat;
            longitude = lon;
            altitude = alt;
        }
        
        public override string ToString()
        {
            return $"{latitude:F8}°N, {longitude:F8}°E, {altitude:F2}m";
        }
    }
    
    /// <summary>
    /// Local ENU (East-North-Up) position in meters
    /// Relative to a reference point, float is sufficient
    /// </summary>
    public struct LocalPosition
    {
        public float east;   // meters east of origin
        public float north;  // meters north of origin  
        public float up;     // meters above origin
        
        public LocalPosition(float e, float n, float u)
        {
            east = e;
            north = n;
            up = u;
        }
        
        public float HorizontalDistance => (float)Math.Sqrt(east * east + north * north);
        
        public override string ToString()
        {
            return $"E:{east:F2}m N:{north:F2}m U:{up:F2}m";
        }
    }
    
    /// <summary>
    /// Coordinate transformer between geographic and local ENU
    /// Uses WGS84 ellipsoid for high accuracy
    /// </summary>
    public class CoordinateTransformer
    {
        // WGS84 parameters
        private const double EarthRadius = 6378137.0;
        private const double Flattening = 1.0 / 298.257223563;
        private const double EccentricitySquared = Flattening * (2 - Flattening);
        
        // Reference point
        public GeoCoordinate ReferencePoint { get; private set; }
        
        // Transformation matrices (computed once)
        private double sinLat, cosLat, sinLon, cosLon;
        
        public CoordinateTransformer(GeoCoordinate reference)
        {
            ReferencePoint = reference;
            
            double lat = reference.latitude * Math.PI / 180.0;
            double lon = reference.longitude * Math.PI / 180.0;
            
            sinLat = Math.Sin(lat);
            cosLat = Math.Cos(lat);
            sinLon = Math.Sin(lon);
            cosLon = Math.Cos(lon);
        }
        
        /// <summary>
        /// Convert geographic to local ENU (meters)
        /// Accurate within ~1mm for distances < 10km
        /// </summary>
        public LocalPosition GeoToLocal(GeoCoordinate geo)
        {
            // Convert both to ECEF
            var refEcef = LlaToEcef(ReferencePoint);
            var geoEcef = LlaToEcef(geo);
            
            // Difference in ECEF
            double dx = geoEcef.x - refEcef.x;
            double dy = geoEcef.y - refEcef.y;
            double dz = geoEcef.z - refEcef.z;
            
            // Rotate to ENU
            double east = -sinLon * dx + cosLon * dy;
            double north = -sinLat * cosLon * dx - sinLat * sinLon * dy + cosLat * dz;
            double up = cosLat * cosLon * dx + cosLat * sinLon * dy + sinLat * dz;
            
            return new LocalPosition((float)east, (float)north, (float)up);
        }
        
        /// <summary>
        /// Convert local ENU to geographic
        /// </summary>
        public GeoCoordinate LocalToGeo(LocalPosition local)
        {
            // Inverse rotation
            double dx = -sinLon * local.east - sinLat * cosLon * local.north + cosLat * cosLon * local.up;
            double dy = cosLon * local.east - sinLat * sinLon * local.north + cosLat * sinLon * local.up;
            double dz = cosLat * local.north + sinLat * local.up;
            
            // Add to reference ECEF
            var refEcef = LlaToEcef(ReferencePoint);
            var geoEcef = new Vector3d(refEcef.x + dx, refEcef.y + dy, refEcef.z + dz);
            
            return EcefToLla(geoEcef);
        }
        
        private Vector3d LlaToEcef(GeoCoordinate geo)
        {
            double lat = geo.latitude * Math.PI / 180.0;
            double lon = geo.longitude * Math.PI / 180.0;
            double alt = geo.altitude;
            
            double N = EarthRadius / Math.Sqrt(1 - EccentricitySquared * Math.Sin(lat) * Math.Sin(lat));
            
            double x = (N + alt) * Math.Cos(lat) * Math.Cos(lon);
            double y = (N + alt) * Math.Cos(lat) * Math.Sin(lon);
            double z = (N * (1 - EccentricitySquared) + alt) * Math.Sin(lat);
            
            return new Vector3d(x, y, z);
        }
        
        private GeoCoordinate EcefToLla(Vector3d ecef)
        {
            double x = ecef.x, y = ecef.y, z = ecef.z;
            
            double lon = Math.Atan2(y, x);
            double p = Math.Sqrt(x * x + y * y);
            double lat = Math.Atan2(z, p * (1 - EccentricitySquared));
            
            // Iterative refinement
            double N;
            for (int i = 0; i < 10; i++)
            {
                N = EarthRadius / Math.Sqrt(1 - EccentricitySquared * Math.Sin(lat) * Math.Sin(lat));
                double alt = p / Math.Cos(lat) - N;
                lat = Math.Atan2(z, p * (1 - EccentricitySquared * N / (N + alt)));
            }
            
            N = EarthRadius / Math.Sqrt(1 - EccentricitySquared * Math.Sin(lat) * Math.Sin(lat));
            double finalAlt = p / Math.Cos(lat) - N;
            
            return new GeoCoordinate(
                lat * 180.0 / Math.PI,
                lon * 180.0 / Math.PI,
                finalAlt
            );
        }
    }
    
    /// <summary>
    /// 3D double-precision vector (for ECEF coordinates)
    /// </summary>
    public struct Vector3d
    {
        public double x, y, z;
        public Vector3d(double x, double y, double z) { this.x = x; this.y = y; this.z = z; }
        public static Vector3d operator +(Vector3d a, Vector3d b) => new Vector3d(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3d operator -(Vector3d a, Vector3d b) => new Vector3d(a.x - b.x, a.y - b.y, a.z - b.z);
    }
}
