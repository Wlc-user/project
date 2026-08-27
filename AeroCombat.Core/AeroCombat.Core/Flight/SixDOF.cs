using System;

namespace AeroCombat.Core.Flight
{
    public struct Quaternion
    {
        public double W, X, Y, Z;
        public Quaternion(double w, double x, double y, double z) { W = w; X = x; Y = y; Z = z; }
        public static Quaternion Identity => new Quaternion(1, 0, 0, 0);
        public static Quaternion FromEuler(double roll, double pitch, double yaw)
        {
            double cr = Math.Cos(roll * 0.5), sr = Math.Sin(roll * 0.5);
            double cp = Math.Cos(pitch * 0.5), sp = Math.Sin(pitch * 0.5);
            double cy = Math.Cos(yaw * 0.5), sy = Math.Sin(yaw * 0.5);
            return new Quaternion(cr*cp*cy + sr*sp*sy, sr*cp*cy - cr*sp*sy, cr*sp*cy + sr*cp*sy, cr*cp*sy - sr*sp*cy);
        }
        public (double roll, double pitch, double yaw) ToEuler()
        {
            return (Math.Atan2(2*(W*X + Y*Z), 1 - 2*(X*X + Y*Y)), Math.Asin(2*(W*Y - Z*X)), Math.Atan2(2*(W*Z + X*Y), 1 - 2*(Y*Y + Z*Z)));
        }
        public static Quaternion operator *(Quaternion a, Quaternion b) => new Quaternion(a.W*b.W - a.X*b.X - a.Y*b.Y - a.Z*b.Z, a.W*b.X + a.X*b.W + a.Y*b.Z - a.Z*b.Y, a.W*b.Y - a.X*b.Z + a.Y*b.W + a.Z*b.X, a.W*b.Z + a.X*b.Y - a.Y*b.X + a.Z*b.W);
        public Quaternion Normalized() { double n = Math.Sqrt(W*W+X*X+Y*Y+Z*Z); return new Quaternion(W/n, X/n, Y/n, Z/n); }
        public Vector3 Rotate(Vector3 v) { Quaternion qv = new Quaternion(0, v.X, v.Y, v.Z); Quaternion conj = new Quaternion(W, -X, -Y, -Z); Quaternion r = this * qv * conj; return new Vector3(r.X, r.Y, r.Z); }
    }

    public struct Vector3
    {
        public double X, Y, Z;
        public Vector3(double x, double y, double z) { X=x; Y=y; Z=z; }
        public static Vector3 Zero => new Vector3(0,0,0);
        public double Length() => Math.Sqrt(X*X+Y*Y+Z*Z);
        public Vector3 Cross(Vector3 v) => new Vector3(Y*v.Z-Z*v.Y, Z*v.X-X*v.Z, X*v.Y-Y*v.X);
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.X+b.X, a.Y+b.Y, a.Z+b.Z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.X-b.X, a.Y-b.Y, a.Z-b.Z);
        public static Vector3 operator *(Vector3 a, double s) => new Vector3(a.X*s, a.Y*s, a.Z*s);
        public static Vector3 operator *(double s, Vector3 a) => a*s;
        public static Vector3 operator /(Vector3 a, double s) => new Vector3(a.X/s, a.Y/s, a.Z/s);
    }

    public struct AircraftState
    {
        public Vector3 Position, Velocity, AngularVelocity;
        public Quaternion Attitude;
        public double Mass;
        public static AircraftState CreateInitial(double x, double y, double z, double roll, double pitch, double yaw, double vx, double vy, double vz, double mass=25000) => new AircraftState { Position=new Vector3(x,y,z), Attitude=Quaternion.FromEuler(roll,pitch,yaw), Velocity=new Vector3(vx,vy,vz), AngularVelocity=Vector3.Zero, Mass=mass };
    }

    public struct ForcesAndMoments { public Vector3 Force, Moment; }

    public struct InertiaTensor
    {
        public double Ixx, Iyy, Izz, Ixz;
        public Vector3 InverseMultiply(Vector3 m) => new Vector3(m.X/Ixx, m.Y/Iyy, m.Z/Izz);
    }

    public class SixDOFDynamics
    {
        public InertiaTensor Inertia;
        public double Gravity = 9.81;
        public SixDOFDynamics(InertiaTensor i) { Inertia = i; }
        
        public (Vector3 posDot, Quaternion attDot, Vector3 velDot, Vector3 angDot) Derivative(AircraftState s, ForcesAndMoments fm)
        {
            var posDot = s.Velocity;
            var omegaQ = new Quaternion(0, s.AngularVelocity.X, s.AngularVelocity.Y, s.AngularVelocity.Z);
            var attDot = s.Attitude * omegaQ;
            attDot = new Quaternion(attDot.W*0.5, attDot.X*0.5, attDot.Y*0.5, attDot.Z*0.5);
            var grav = new Vector3(0, 0, s.Mass * Gravity);
            var velDot = (s.Attitude.Rotate(fm.Force) + grav) / s.Mass;
            var omega = s.AngularVelocity;
            var Iomega = new Vector3(Inertia.Ixx*omega.X + Inertia.Ixz*omega.Z, Inertia.Iyy*omega.Y, Inertia.Ixz*omega.X + Inertia.Izz*omega.Z);
            var angDot = Inertia.InverseMultiply(fm.Moment - omega.Cross(Iomega));
            return (posDot, attDot, velDot, angDot);
        }
    }

    public class RK4Integrator
    {
        private SixDOFDynamics _dyn;
        public RK4Integrator(SixDOFDynamics d) { _dyn = d; }
        
        public AircraftState Step(AircraftState s, ForcesAndMoments fm, double dt)
        {
            var (p1, a1, v1, w1) = _dyn.Derivative(s, fm);
            var s2 = MakeState(s, p1, a1, v1, w1, dt*0.5);
            var (p2, a2, v2, w2) = _dyn.Derivative(s2, fm);
            var s3 = MakeState(s, p2, a2, v2, w2, dt*0.5);
            var (p3, a3, v3, w3) = _dyn.Derivative(s3, fm);
            var s4 = MakeState(s, p3, a3, v3, w3, dt);
            var (p4, a4, v4, w4) = _dyn.Derivative(s4, fm);
            
            var result = new AircraftState
            {
                Position = s.Position + (p1 + p2*2 + p3*2 + p4) * (dt/6.0),
                Attitude = new Quaternion(
                    s.Attitude.W + (a1.W + 2*a2.W + 2*a3.W + a4.W) * (dt/6.0),
                    s.Attitude.X + (a1.X + 2*a2.X + 2*a3.X + a4.X) * (dt/6.0),
                    s.Attitude.Y + (a1.Y + 2*a2.Y + 2*a3.Y + a4.Y) * (dt/6.0),
                    s.Attitude.Z + (a1.Z + 2*a2.Z + 2*a3.Z + a4.Z) * (dt/6.0)).Normalized(),
                Velocity = s.Velocity + (v1 + v2*2 + v3*2 + v4) * (dt/6.0),
                AngularVelocity = s.AngularVelocity + (w1 + w2*2 + w3*2 + w4) * (dt/6.0),
                Mass = s.Mass
            };
            return result;
        }
        
        private AircraftState MakeState(AircraftState s, Vector3 p, Quaternion a, Vector3 v, Vector3 w, double scale)
        {
            return new AircraftState
            {
                Position = s.Position + p * scale,
                Attitude = new Quaternion(s.Attitude.W + a.W*scale, s.Attitude.X + a.X*scale, s.Attitude.Y + a.Y*scale, s.Attitude.Z + a.Z*scale).Normalized(),
                Velocity = s.Velocity + v * scale,
                AngularVelocity = s.AngularVelocity + w * scale,
                Mass = s.Mass
            };
        }
    }

    public class SixDOFAircraft
    {
        public AircraftState State;
        private RK4Integrator _rk4;
        public SixDOFAircraft(AircraftState initial, InertiaTensor inertia)
        {
            State = initial;
            _rk4 = new RK4Integrator(new SixDOFDynamics(inertia));
        }
        public void Update(ForcesAndMoments fm, double dt) { State = _rk4.Step(State, fm, dt); }
    }
}
