using System;
using System.Collections.Generic;

namespace AeroCombat.Core.Domain
{
    public class AircraftAggregate
    {
        public string AircraftId { get; set; }
        public string Model { get; set; }
        public AerodynamicModel Aero { get; set; }
        public PropulsionModel Propulsion { get; set; }
        public StructuralModel Structure { get; set; }
        public AircraftParameters Params { get; set; }
    }
    
    public class AircraftParameters
    {
        public string Model { get; set; }
        public double Mass { get; set; }
        public double WingArea { get; set; }
        public double WingSpan { get; set; }
        public double MaxG { get; set; }
        public double MaxSpeed { get; set; }
        public double ServiceCeiling { get; set; }
    }
    
    public class MissionAggregate
    {
        public string MissionId { get; set; }
        public MissionType Type { get; set; }
        public List<MissionWaypoint> Waypoints { get; set; }
        public MissionConstraints Constraints { get; set; }
        public MissionEvaluation Evaluation { get; set; }
    }
    
    public enum MissionType
    {
        Reconnaissance,
        Patrol,
        Intercept,
        Strike,
        Training
    }
    
    public class MissionWaypoint
    {
        public double X, Y, Z;
        public double RequiredSpeed;
        public double RequiredAltitude;
    }
    
    public class MissionConstraints
    {
        public double TimeLimit;
        public double FuelLimit;
        public double MaxG;
        public double NoFlyZoneRadius;
    }
    
    public class MissionEvaluation
    {
        public double Score;
        public bool Success;
        public string FailureReason;
    }
    
    public class SimulationScenario
    {
        public string ScenarioId { get; set; }
        public string Description { get; set; }
        public AircraftParameters Aircraft { get; set; }
        public MissionAggregate Mission { get; set; }
        public WeatherCondition Weather { get; set; }
        public TerrainConfig Terrain { get; set; }
        public ScenarioResult Result { get; set; }
    }
    
    public class WeatherCondition
    {
        public double WindSpeed;
        public double WindDirection;
        public double Turbulence;
        public double Visibility;
    }
    
    public class TerrainConfig
    {
        public double MapSize;
        public List<Obstacle> Obstacles;
    }
    
    public class Obstacle
    {
        public double X, Z, Radius, Height;
    }
    
    public class ScenarioResult
    {
        public bool MissionSuccess;
        public double CompletionTime;
        public double FuelUsed;
        public double MaxGExperienced;
        public double StructuralDamage;
        public string Summary;
    }
    
    public class AircraftSelectionService
    {
        public SelectionReport CompareAircrafts(MissionAggregate mission, List<AircraftParameters> candidates)
        {
            var report = new SelectionReport();
            foreach (var aircraft in candidates)
            {
                var scenario = new SimulationScenario
                {
                    Aircraft = aircraft,
                    Mission = mission,
                    Weather = new WeatherCondition(),
                    Terrain = new TerrainConfig()
                };
                var sim = new ScenarioSimulator(scenario);
                scenario.Result = sim.Execute();
                report.Results.Add(aircraft.Model, scenario.Result);
            }
            return report;
        }
    }
    
    public class SelectionReport
    {
        public Dictionary<string, ScenarioResult> Results = new();
    }
    
    public class ScenarioSimulator
    {
        private SimulationScenario _scenario;
        
        public ScenarioSimulator(SimulationScenario scenario)
        {
            _scenario = scenario;
        }
        
        public ScenarioResult Execute()
        {
            var result = new ScenarioResult();
            var a = _scenario.Aircraft;
            var m = _scenario.Mission;
            
            bool speedOk = a.MaxSpeed >= GetRequiredSpeed(m.Type);
            bool altitudeOk = a.ServiceCeiling >= GetRequiredAltitude(m.Type);
            bool gOk = a.MaxG >= GetRequiredG(m.Type);
            
            result.MissionSuccess = speedOk && altitudeOk && gOk;
            result.CompletionTime = 50000 / a.MaxSpeed;
            result.MaxGExperienced = GetRequiredG(m.Type);
            result.FuelUsed = a.Mass * 0.1;
            result.Summary = result.MissionSuccess ? $"{a.Model}满足{m.Type}任务" : $"{a.Model}不满足{m.Type}任务";
            
            return result;
        }
        
        private double GetRequiredSpeed(MissionType type) => type switch
        {
            MissionType.Intercept => 400,
            MissionType.Reconnaissance => 80,
            MissionType.Patrol => 150,
            _ => 100
        };
        
        private double GetRequiredAltitude(MissionType type) => type switch
        {
            MissionType.Reconnaissance => 3000,
            MissionType.Intercept => 8000,
            _ => 2000
        };
        
        private double GetRequiredG(MissionType type) => type switch
        {
            MissionType.Intercept => 5,
            _ => 2
        };
    }
}
