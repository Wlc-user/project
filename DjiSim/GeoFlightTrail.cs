using System;
using System.Collections.Generic;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// Real-time flight trail with geographic tracking
    /// </summary>
    public class GeoFlightTrail
    {
        private Queue<(double lat, double lon, float alt)> trailPoints;
        private const int MaxTrailPoints = 2000;
        
        public int PointCount => trailPoints.Count;
        public double TotalDistance { get; private set; }
        
        public GeoFlightTrail()
        {
            trailPoints = new Queue<(double, double, float)>();
            TotalDistance = 0;
        }
        
        public void AddPoint(double lat, double lon, float alt)
        {
            if (trailPoints.Count > 0)
            {
                var last = trailPoints.Peek();
                TotalDistance += EarthCoordinates.HaversineDistance(last.lat, last.lon, lat, lon);
            }
            
            trailPoints.Enqueue((lat, lon, alt));
            if (trailPoints.Count > MaxTrailPoints)
                trailPoints.Dequeue();
        }
        
        public (double lat, double lon, float alt)[] GetPoints() => trailPoints.ToArray();
        
        public void Clear()
        {
            trailPoints.Clear();
            TotalDistance = 0;
        }
        
        /// <summary>
        /// Export trail as KML for Google Earth
        /// </summary>
        public string ExportKml()
        {
            var sb = new System.Text.StringBuilder();
            sb.AppendLine("<?xml version=\"1.0\" encoding=\"UTF-8\"?>");
            sb.AppendLine("<kml xmlns=\"http://www.opengis.net/kml/2.2\">");
            sb.AppendLine("  <Document>");
            sb.AppendLine("    <name>Flight Trail</name>");
            sb.AppendLine("    <Placemark>");
            sb.AppendLine("      <LineString>");
            sb.AppendLine("        <coordinates>");
            
            foreach (var point in trailPoints)
            {
                sb.AppendLine($"          {point.lon},{point.lat},{point.alt}");
            }
            
            sb.AppendLine("        </coordinates>");
            sb.AppendLine("      </LineString>");
            sb.AppendLine("    </Placemark>");
            sb.AppendLine("  </Document>");
            sb.AppendLine("</kml>");
            
            return sb.ToString();
        }
    }
}
