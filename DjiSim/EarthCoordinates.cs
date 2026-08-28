using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// WGS84 Earth coordinate system
    /// Converts between latitude/longitude/altitude and local Cartesian
    /// </summary>
    public static class EarthCoordinates
    {
        // WGS84 ellipsoid
        private const double EarthRadius = 6378137.0;  // meters (equatorial)
        private const double Eccentricity = 0.0818191908426;
        
        /// <summary>
        /// Convert latitude/longitude/altitude to ECEF (Earth-Centered Earth-Fixed)
        /// </summary>
        public static Vector3d LlaToEcef(double latDeg, double lonDeg, double altM)
        {
            double lat = latDeg * Math.PI / 180.0;
            double lon = lonDeg * Math.PI / 180.0;
            
            double N = EarthRadius / Math.Sqrt(1.0 - Eccentricity * Eccentricity * Math.Sin(lat) * Math.Sin(lat));
            
            double x = (N + altM) * Math.Cos(lat) * Math.Cos(lon);
            double y = (N + altM) * Math.Cos(lat) * Math.Sin(lon);
            double z = (N * (1 - Eccentricity * Eccentricity) + altM) * Math.Sin(lat);
            
            return new Vector3d(x, y, z);
        }
        
        /// <summary>
        /// Convert ECEF to latitude/longitude/altitude
        /// </summary>
        public static (double lat, double lon, double alt) EcefToLla(Vector3d ecef)
        {
            double x = ecef.x, y = ecef.y, z = ecef.z;
            
            double lon = Math.Atan2(y, x);
            double p = Math.Sqrt(x * x + y * y);
            double lat = Math.Atan2(z, p * (1 - Eccentricity * Eccentricity));
            
            // Iterative refinement
            double N;
            for (int i = 0; i < 5; i++)
            {
                N = EarthRadius / Math.Sqrt(1 - Eccentricity * Eccentricity * Math.Sin(lat) * Math.Sin(lat));
                double alt = p / Math.Cos(lat) - N;
                lat = Math.Atan2(z, p * (1 - Eccentricity * Eccentricity * N / (N + alt)));
            }
            
            N = EarthRadius / Math.Sqrt(1 - Eccentricity * Eccentricity * Math.Sin(lat) * Math.Sin(lat));
            double finalAlt = p / Math.Cos(lat) - N;
            
            return (lat * 180.0 / Math.PI, lon * 180.0 / Math.PI, finalAlt);
        }
        
        /// <summary>
        /// Calculate distance between two lat/lon points (Haversine)
        /// </summary>
        public static double HaversineDistance(double lat1, double lon1, double lat2, double lon2)
        {
            double R = EarthRadius;
            double phi1 = lat1 * Math.PI / 180.0;
            double phi2 = lat2 * Math.PI / 180.0;
            double dPhi = (lat2 - lat1) * Math.PI / 180.0;
            double dLambda = (lon2 - lon1) * Math.PI / 180.0;
            
            double a = Math.Sin(dPhi/2) * Math.Sin(dPhi/2) +
                       Math.Cos(phi1) * Math.Cos(phi2) *
                       Math.Sin(dLambda/2) * Math.Sin(dLambda/2);
            double c = 2 * Math.Atan2(Math.Sqrt(a), Math.Sqrt(1-a));
            
            return R * c;
        }
        
        /// <summary>
        /// Calculate bearing between two lat/lon points
        /// </summary>
        public static double Bearing(double lat1, double lon1, double lat2, double lon2)
        {
            double phi1 = lat1 * Math.PI / 180.0;
            double phi2 = lat2 * Math.PI / 180.0;
            double dLambda = (lon2 - lon1) * Math.PI / 180.0;
            
            double y = Math.Sin(dLambda) * Math.Cos(phi2);
            double x = Math.Cos(phi1) * Math.Sin(phi2) -
                       Math.Sin(phi1) * Math.Cos(phi2) * Math.Cos(dLambda);
            double bearing = Math.Atan2(y, x);
            
            return (bearing * 180.0 / Math.PI + 360.0) % 360.0;
        }
        
        /// <summary>
        /// Create local tangent plane (ENU - East, North, Up) at reference point
        /// </summary>
        public struct LocalTangentPlane
        {
            public Vector3d originEcef;
            public double refLat, refLon, refAlt;
            
            public LocalTangentPlane(double lat, double lon, double alt)
            {
                refLat = lat; refLon = lon; refAlt = alt;
                originEcef = LlaToEcef(lat, lon, alt);
            }
            
            /// <summary>
            /// Convert lat/lon/alt to local ENU coordinates (meters)
            /// </summary>
            public Vector3d LlaToEnu(double lat, double lon, double alt)
            {
                Vector3d ecef = LlaToEcef(lat, lon, alt);
                Vector3d diff = ecef - originEcef;
                
                double sinLat = Math.Sin(refLat * Math.PI / 180.0);
                double cosLat = Math.Cos(refLat * Math.PI / 180.0);
                double sinLon = Math.Sin(refLon * Math.PI / 180.0);
                double cosLon = Math.Cos(refLon * Math.PI / 180.0);
                
                // ENU transformation
                double east = -sinLon * diff.x + cosLon * diff.y;
                double north = -sinLat * cosLon * diff.x - sinLat * sinLon * diff.y + cosLat * diff.z;
                double up = cosLat * cosLon * diff.x + cosLat * sinLon * diff.y + sinLat * diff.z;
                
                return new Vector3d(east, north, up);
            }
            
            /// <summary>
            /// Convert local ENU (meters) back to lat/lon/alt
            /// </summary>
            public (double lat, double lon, double alt) EnuToLla(Vector3d enu)
            {
                double sinLat = Math.Sin(refLat * Math.PI / 180.0);
                double cosLat = Math.Cos(refLat * Math.PI / 180.0);
                double sinLon = Math.Sin(refLon * Math.PI / 180.0);
                double cosLon = Math.Cos(refLon * Math.PI / 180.0);
                
                // Inverse ENU transformation
                double dx = -sinLon * enu.x - sinLat * cosLon * enu.y + cosLat * cosLon * enu.z;
                double dy = cosLon * enu.x - sinLat * sinLon * enu.y + cosLat * sinLon * enu.z;
                double dz = cosLat * enu.y + sinLat * enu.z;
                
                Vector3d ecef = originEcef + new Vector3d(dx, dy, dz);
                return EcefToLla(ecef);
            }
        }
    }

    /// <summary>
    /// DJI-style waypoint in geographic coordinates
    /// </summary>
    public struct GeoWaypoint
    {
        public double latitude;   // degrees
        public double longitude;  // degrees
        public float altitude;    // meters above sea level
        public float speed;       // m/s
        public float hoverTime;   // seconds
        
        public GeoWaypoint(double lat, double lon, float alt, float spd = 5f, float hover = 0f)
        {
            latitude = lat;
            longitude = lon;
            altitude = alt;
            speed = spd;
            hoverTime = hover;
        }
    }

    /// <summary>
    /// Flight route in geographic coordinates
    /// </summary>
    public class GeoFlightRoute
    {
        public List<GeoWaypoint> waypoints = new List<GeoWaypoint>();
        public string name = "Route";
        public bool isLoop = false;
        
        public double TotalDistance
        {
            get
            {
                double total = 0;
                for (int i = 1; i < waypoints.Count; i++)
                {
                    total += EarthCoordinates.HaversineDistance(
                        waypoints[i-1].latitude, waypoints[i-1].longitude,
                        waypoints[i].latitude, waypoints[i].longitude);
                }
                if (isLoop && waypoints.Count > 2)
                {
                    total += EarthCoordinates.HaversineDistance(
                        waypoints[waypoints.Count-1].latitude, waypoints[waypoints.Count-1].longitude,
                        waypoints[0].latitude, waypoints[0].longitude);
                }
                return total;
            }
        }
        
        /// <summary>
        /// Create a rectangular survey route around a center point
        /// </summary>
        public static GeoFlightRoute CreateSurveyRoute(double centerLat, double centerLon, float altitude, float sizeMeters)
        {
            var route = new GeoFlightRoute();
            route.name = "Survey Grid";
            
            // Convert size to degrees (approximate)
            double latDelta = sizeMeters / 111320.0;
            double lonDelta = sizeMeters / (111320.0 * Math.Cos(centerLat * Math.PI / 180.0));
            
            route.waypoints.Add(new GeoWaypoint(centerLat - latDelta, centerLon - lonDelta, altitude, 5f));
            route.waypoints.Add(new GeoWaypoint(centerLat - latDelta, centerLon + lonDelta, altitude, 5f));
            route.waypoints.Add(new GeoWaypoint(centerLat + latDelta, centerLon + lonDelta, altitude, 5f));
            route.waypoints.Add(new GeoWaypoint(centerLat + latDelta, centerLon - lonDelta, altitude, 5f));
            route.isLoop = true;
            
            return route;
        }
    }
}
