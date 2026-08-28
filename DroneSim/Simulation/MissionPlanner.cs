using System;
using System.Collections.Generic;
using UnityEngine;

namespace DroneSim.Simulation
{
    public class TerrainModel
    {
        private float[,] terrainHeights;
        private int gridSize = 100;
        private float gridSpacing = 10f;
        
        public TerrainModel()
        {
            terrainHeights = new float[gridSize, gridSize];
            GenerateTerrain();
        }
        
        private void GenerateTerrain()
        {
            var rng = new System.Random(42);
            for (int x = 0; x < gridSize; x++)
            {
                for (int z = 0; z < gridSize; z++)
                {
                    float height = 0f;
                    height += 50f * Mathf.Exp(-((x - 30) * (x - 30) + (z - 30) * (z - 30)) / 200f);
                    height += 80f * Mathf.Exp(-((x - 70) * (x - 70) + (z - 70) * (z - 70)) / 300f);
                    height += (float)(rng.NextDouble() - 0.5) * 5f;
                    terrainHeights[x, z] = Mathf.Max(height, 0f);
                }
            }
        }
        
        public float GetHeight(float worldX, float worldZ)
        {
            int x = (int)(worldX / gridSpacing);
            int z = (int)(worldZ / gridSpacing);
            if (x < 0 || x >= gridSize || z < 0 || z >= gridSize) return 0f;
            return terrainHeights[x, z];
        }
        
        public float GetSafeAltitude(float worldX, float worldZ, float safetyMargin = 30f)
        {
            return GetHeight(worldX, worldZ) + safetyMargin;
        }
    }
    
    public class RoutePlanner
    {
        private TerrainModel terrain;
        
        public RoutePlanner(TerrainModel terrain)
        {
            this.terrain = terrain;
        }
        
        public List<Vector3> PlanRoute(Vector3 start, Vector3 end)
        {
            var route = new List<Vector3>();
            int steps = 20;
            for (int i = 0; i <= steps; i++)
            {
                float t = i / (float)steps;
                float x = Mathf.Lerp(start.x, end.x, t);
                float z = Mathf.Lerp(start.z, end.z, t);
                float safeAlt = terrain.GetSafeAltitude(x, z, 30f);
                float y = Mathf.Max(Mathf.Lerp(start.y, end.y, t), safeAlt);
                route.Add(new Vector3(x, y, z));
            }
            return route;
        }
        
        public float CalculateRouteDistance(List<Vector3> route)
        {
            float total = 0f;
            for (int i = 1; i < route.Count; i++)
                total += Vector3.Distance(route[i-1], route[i]);
            return total;
        }
    }
    
    public class WeatherModel
    {
        public float windSpeed = 3f;
        public float windDirection = 45f;
        public float temperature = 25f;
        public float precipitation = 0.2f;
        public float visibility = 8000f;
        
        public Vector3 GetWindVector(float altitude)
        {
            float altitudeFactor = Mathf.Pow(Mathf.Max(altitude, 1f) / 50f, 0.2f);
            float speed = windSpeed * altitudeFactor;
            float dirRad = windDirection * Mathf.Deg2Rad;
            return new Vector3(Mathf.Cos(dirRad) * speed, 0f, Mathf.Sin(dirRad) * speed);
        }
    }
}