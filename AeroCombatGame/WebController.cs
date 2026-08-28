using System;
using System.Net;
using System.Text;
using System.Threading;
using System.Threading.Tasks;
using AeroCombat.Core.Flight;
using AeroCombat.Core.Aerodynamics;

namespace AeroCombatGame
{
    public class WebController
    {
        private SixDOFAircraft _aircraft;
        private DatcomStyleAeroModel _aero;
        private AircraftState _state;
        private HttpListener _listener;
        
        private float _throttle = 0.7f;
        private float _elevator = 0;
        private float _aileron = 0;
        
        public async Task Run()
        {
            Initialize();
            
            _listener = new HttpListener();
            _listener.Prefixes.Add("http://localhost:8081/");
            _listener.Start();
            Console.WriteLine("C# HTTP server on :8081");
            
            // 主循环
            double dt = 0.016;
            
            while (true)
            {
                Update(dt);
                
                // 处理HTTP请求（非阻塞）
                if (_listener.Prefixes.Count > 0)
                {
                    var context = await _listener.GetContextAsync();
                    ProcessRequest(context);
                }
                
                await Task.Delay(16);
            }
        }
        
        private void Initialize()
        {
            _state = AircraftState.CreateInitial(0, -1000, 0, 0, 0, 0, 200, 0, 0, 25000);
            var inertia = new InertiaTensor { Ixx=50000, Iyy=80000, Izz=120000, Ixz=2000 };
            _aircraft = new SixDOFAircraft(_state, inertia);
            _aero = new DatcomStyleAeroModel(DatcomStyleAeroModel.Geometry.F22);
        }
        
        private void ProcessRequest(HttpListenerContext context)
        {
            var request = context.Request;
            var response = context.Response;
            
            if (request.HttpMethod == "POST")
            {
                // 读取控制输入
                using var reader = new StreamReader(request.InputStream);
                string body = reader.ReadToEnd();
                
                // 格式: "throttle=0.8&elevator=-5&aileron=10"
                foreach (var pair in body.Split('&'))
                {
                    var kv = pair.Split('=');
                    if (kv.Length == 2)
                    {
                        switch (kv[0])
                        {
                            case "throttle": _throttle = float.Parse(kv[1]); break;
                            case "elevator": _elevator = float.Parse(kv[1]); break;
                            case "aileron": _aileron = float.Parse(kv[1]); break;
                        }
                    }
                }
                
                response.StatusCode = 200;
                var buffer = Encoding.UTF8.GetBytes("OK");
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            else if (request.HttpMethod == "GET")
            {
                // 返回状态JSON
                var (roll, pitch, yaw) = _state.Attitude.ToEuler();
                double speed = _state.Velocity.Length();
                
                string json = $"{{\"x\":{_state.Position.X:F2}," +
                              $"\"altitude\":{-_state.Position.Y:F2}," +
                              $"\"z\":{_state.Position.Z:F2}," +
                              $"\"qw\":{_state.Attitude.W:F6}," +
                              $"\"qx\":{_state.Attitude.X:F6}," +
                              $"\"qy\":{_state.Attitude.Y:F6}," +
                              $"\"qz\":{_state.Attitude.Z:F6}," +
                              $"\"speed\":{speed:F2}," +
                              $"\"pitch\":{pitch*180/Math.PI:F2}," +
                              $"\"roll\":{roll*180/Math.PI:F2}," +
                              $"\"yaw\":{yaw*180/Math.PI:F2}," +
                              $"\"throttle\":{_throttle:F2}}}";
                
                var buffer = Encoding.UTF8.GetBytes(json);
                response.ContentType = "application/json";
                response.OutputStream.Write(buffer, 0, buffer.Length);
            }
            
            response.Close();
        }
        
        private void Update(double dt)
        {
            var (roll, pitch, yaw) = _state.Attitude.ToEuler();
            double airspeed = _state.Velocity.Length();
            double mach = airspeed / 340.0;
            double alpha = pitch * 0.5;
            
            double CL = _aero.CalculateCL(alpha, mach, _elevator, -_state.Position.Y);
            double CD = _aero.CalculateCD(alpha, mach, CL);
            double rho = GetDensity(-_state.Position.Y);
            double Q = 0.5 * rho * airspeed * airspeed;
            double S = 78.04;
            
            double lift = Q * S * CL;
            double drag = Q * S * CD;
            double thrust = 156000 * _throttle * (rho / 1.225);
            
            var force = new Vector3(thrust - drag*Math.Cos(alpha), 0, -lift - drag*Math.Sin(alpha));
            double pitchMoment = Q * S * 5.75 * _aero.CalculateCm(alpha, _elevator, CL);
            double rollMoment = Q * S * 13.56 * (_aileron * 0.01);
            
            _aircraft.Update(new ForcesAndMoments { Force=force, Moment=new Vector3(rollMoment, pitchMoment, 0) }, dt);
            _state = _aircraft.State;
        }
        
        private double GetDensity(double h) => h <= 11000 ? 1.225*Math.Pow(1-0.0065*h/288.15, 4.256) : 0.364*Math.Exp(-(h-11000)/6342);
    }
}
