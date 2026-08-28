using UnityEngine;
using AeroCombat.Core.Flight;

public class SixDOFUnityBridge : MonoBehaviour
{
    private SixDOFAircraft _aircraft;
    private AircraftState _state;
    private DatcomStyleAeroModel _aero;
    
    // 控制输入
    private float _throttle = 0.7f;
    private float _elevator = 0f;
    private float _aileron = 0f;
    
    // 初始条件
    public Vector3 initialPosition = new Vector3(0, 3000, 0);
    public Vector3 initialEuler = Vector3.zero;
    public float initialSpeed = 250f;
    public float mass = 25000f;
    
    void Start()
    {
        // 初始化物理引擎
        _state = AircraftState.CreateInitial(
            initialPosition.x, -initialPosition.y, initialPosition.z,
            initialEuler.x * Mathf.Deg2Rad, 
            initialEuler.y * Mathf.Deg2Rad, 
            initialEuler.z * Mathf.Deg2Rad,
            initialSpeed, 0, 0, mass
        );
        
        var inertia = new InertiaTensor { Ixx=50000, Iyy=80000, Izz=120000, Ixz=2000 };
        _aircraft = new SixDOFAircraft(_state, inertia);
        _aero = new DatcomStyleAeroModel(DatcomStyleAeroModel.Geometry.F22);
    }
    
    void Update()
    {
        float dt = Time.deltaTime;
        
        // 输入
        _throttle = Mathf.Clamp(_throttle + Input.GetAxis("Vertical") * 0.3f * dt, 0, 1);
        _elevator = Input.GetKey(KeyCode.W) ? -15f : Input.GetKey(KeyCode.S) ? 15f : 0;
        _aileron = Input.GetKey(KeyCode.A) ? -20f : Input.GetKey(KeyCode.D) ? 20f : 0;
        
        // 气动计算
        var (roll, pitch, yaw) = _state.Attitude.ToEuler();
        double speed = _state.Velocity.Length();
        double alpha = pitch * 0.5;
        double mach = speed / 340.0;
        double altitude = -_state.Position.Y;
        
        double CL = _aero.CalculateCL(alpha, mach, _elevator, altitude);
        double CD = _aero.CalculateCD(alpha, mach, CL);
        double rho = GetDensity(altitude);
        double Q = 0.5 * rho * speed * speed;
        double S = 78.04;
        
        double lift = Q * S * CL;
        double drag = Q * S * CD;
        double thrust = 156000 * _throttle * (rho / 1.225);
        
        var force = new AeroCombat.Core.Flight.Vector3(
            thrust - drag * System.Math.Cos(alpha), 0, -lift - drag * System.Math.Sin(alpha));
        var moment = new AeroCombat.Core.Flight.Vector3(
            _aileron * 1000, 
            _elevator * 2000 + Q * S * 5.75 * _aero.CalculateCm(alpha, _elevator, CL),
            0);
        
        // 6-DOF更新
        _aircraft.Update(new ForcesAndMoments { Force=force, Moment=moment }, dt);
        _state = _aircraft.State;
        
        // 同步到Unity Transform
        transform.position = new Vector3(
            (float)_state.Position.X,
            (float)-_state.Position.Y,  // NED→Unity Y-up
            (float)_state.Position.Z
        );
        
        // 四元数→Unity旋转
        var q = _state.Attitude;
        transform.rotation = new Quaternion(
            (float)q.X, (float)-q.Y, (float)q.Z, (float)q.W
        );
        
        // HUD信息
        Debug.Log($"速度:{speed*3.6:F0}km/h 高度:{altitude:F0}m 攻角:{alpha*180/Mathf.PI:F1}°");
    }
    
    double GetDensity(double h) => h <= 11000 ? 
        1.225*System.Math.Pow(1-0.0065*h/288.15, 4.256) : 
        0.364*System.Math.Exp(-(h-11000)/6342);
    
    void OnDrawGizmos()
    {
        // 可视化气动力
        if (_state.Position.X != 0 || _state.Position.Z != 0)
        {
            Gizmos.color = Color.green;
            Gizmos.DrawRay(transform.position, transform.forward * 50);
            Gizmos.color = Color.red;
            Gizmos.DrawRay(transform.position, -transform.up * _throttle * 30);
        }
    }
}
