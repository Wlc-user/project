using System;
using System.Collections.Generic;
using AeroCombat.Core.Weapons;
using AeroCombat.Core.Sensors;
using AeroCombat.Core.Combat;

namespace AeroCombat.Core.Aircraft
{
    public class AircraftFactory
    {
        private int _nextAircraftId;
        private int _nextWeaponId;
        private int _nextSensorId;
        
        public AircraftFactory()
        {
            _nextAircraftId = 1;
            _nextWeaponId = 1;
            _nextSensorId = 1;
        }
        
        public AircraftBase CreateAircraft(AircraftConfig config)
        {
            var aircraft = new AircraftBase();
            aircraft.Initialize(config);
            aircraft.AircraftId = _nextAircraftId++;
            
            // 创建武器系统
            aircraft.WeaponSystem = CreateWeaponSystem(config);
            
            // 创建传感器系统
            aircraft.SensorSystem = CreateSensorSystem(config);
            
            return aircraft;
        }
        
        private WeaponManager CreateWeaponSystem(AircraftConfig config)
        {
            var weaponManager = new WeaponManager();
            
            // 根据配置创建武器
            if (config.MaxMissiles > 0)
            {
                var missile = new MissileSystem
                {
                    WeaponId = _nextWeaponId++,
                    WeaponName = "标准导弹",
                    Damage = config.WeaponDamage,
                    Range = config.SensorRange * 0.8f,
                    FireRate = 2f,
                    ReloadTime = 5f,
                    Accuracy = 0.85f,
                    ProjectileSpeed = 1000f,
                    MaxAmmo = config.MaxMissiles,
                    CurrentAmmo = config.MaxMissiles
                };
                missile.Initialize(missile.WeaponId, config.AircraftId);
                weaponManager.RegisterWeapon(config.AircraftId, missile);
            }
            
            if (config.MaxGunAmmo > 0)
            {
                var gun = new GunSystem
                {
                    WeaponId = _nextWeaponId++,
                    WeaponName = "标准机炮",
                    Damage = config.WeaponDamage * 0.5f,
                    Range = 2000f,
                    FireRate = 0.1f,
                    ReloadTime = 3f,
                    Accuracy = 0.75f,
                    ProjectileSpeed = 3000f,
                    MaxAmmo = config.MaxGunAmmo,
                    CurrentAmmo = config.MaxGunAmmo,
                    BurstSize = 10,
                    SpreadAngle = 2f
                };
                gun.Initialize(gun.WeaponId, config.AircraftId);
                weaponManager.RegisterWeapon(config.AircraftId, gun);
            }
            
            return weaponManager;
        }
        
        private SensorManager CreateSensorSystem(AircraftConfig config)
        {
            var sensorManager = new SensorManager();
            
            // 创建雷达
            var radar = new RadarSystem
            {
                SensorId = _nextSensorId++,
                SensorName = "战斗机雷达",
                Range = config.SensorRange,
                Accuracy = 0.9f,
                UpdateRate = 10f,
                BeamWidth = 3f,
                PowerOutput = 100f
            };
            radar.Initialize(radar.SensorId, config.AircraftId);
            sensorManager.RegisterSensor(config.AircraftId, radar);
            
            // 创建红外传感器
            var ir = new IRSystem
            {
                SensorId = _nextSensorId++,
                SensorName = "红外搜索",
                Range = config.SensorRange * 0.6f,
                Accuracy = 0.8f,
                UpdateRate = 20f,
                Sensitivity = 0.8f,
                TemperatureThreshold = 100f
            };
            ir.Initialize(ir.SensorId, config.AircraftId);
            sensorManager.RegisterSensor(config.AircraftId, ir);
            
            // 创建电子战系统
            var ew = new EWSystem
            {
                SensorId = _nextSensorId++,
                SensorName = "电子战系统",
                Range = config.SensorRange * 0.7f,
                Accuracy = 0.7f,
                UpdateRate = 5f,
                JammingPower = 50f,
                DetectionThreshold = 20f
            };
            ew.Initialize(ew.SensorId, config.AircraftId);
            sensorManager.RegisterSensor(config.AircraftId, ew);
            
            return sensorManager;
        }
        
        public AircraftBase CreateDefaultFighter()
        {
            var config = AircraftConfig.CreateFighterConfig(_nextAircraftId);
            return CreateAircraft(config);
        }
        
        public AircraftBase CreateDefaultInterceptor()
        {
            var config = AircraftConfig.CreateInterceptorConfig(_nextAircraftId);
            return CreateAircraft(config);
        }
        
        public AircraftBase CreateDefaultMultirole()
        {
            var config = AircraftConfig.CreateMultiroleConfig(_nextAircraftId);
            return CreateAircraft(config);
        }
    }
}

