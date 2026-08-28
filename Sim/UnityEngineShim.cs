using System;

namespace UnityEngine
{
    public struct Vector3
    {
        public float x, y, z;
        public Vector3(float x, float y, float z) { this.x = x; this.y = y; this.z = z; }
        
        public static Vector3 zero => new Vector3(0f, 0f, 0f);
        public static Vector3 up => new Vector3(0f, 1f, 0f);
        public static Vector3 forward => new Vector3(0f, 0f, 1f);
        public static Vector3 right => new Vector3(1f, 0f, 0f);
        public static Vector3 one => new Vector3(1f, 1f, 1f);
        
        public float sqrMagnitude => x * x + y * y + z * z;
        public float magnitude => MathF.Sqrt(sqrMagnitude);
        
        public Vector3 normalized
        {
            get
            {
                float m = magnitude;
                if (m < 1e-6f) return zero;
                return new Vector3(x / m, y / m, z / m);
            }
        }
        
        public static Vector3 operator +(Vector3 a, Vector3 b) => new Vector3(a.x + b.x, a.y + b.y, a.z + b.z);
        public static Vector3 operator -(Vector3 a, Vector3 b) => new Vector3(a.x - b.x, a.y - b.y, a.z - b.z);
        public static Vector3 operator -(Vector3 a) => new Vector3(-a.x, -a.y, -a.z);
        public static Vector3 operator *(Vector3 a, float s) => new Vector3(a.x * s, a.y * s, a.z * s);
        public static Vector3 operator *(float s, Vector3 a) => a * s;
        public static Vector3 operator /(Vector3 a, float s) => new Vector3(a.x / s, a.y / s, a.z / s);
        
        public static float Dot(Vector3 a, Vector3 b) => a.x * b.x + a.y * b.y + a.z * b.z;
        public static float Distance(Vector3 a, Vector3 b) => (a - b).magnitude;
        public static Vector3 Lerp(Vector3 a, Vector3 b, float t)
        {
            t = Math.Clamp(t, 0f, 1f);
            return new Vector3(a.x + (b.x - a.x) * t, a.y + (b.y - a.y) * t, a.z + (b.z - a.z) * t);
        }
        public static Vector3 Cross(Vector3 a, Vector3 b)
            => new Vector3(a.y * b.z - a.z * b.y, a.z * b.x - a.x * b.z, a.x * b.y - a.y * b.x);
        
        public override string ToString() => "(" + x.ToString("F3") + "," + y.ToString("F3") + "," + z.ToString("F3") + ")";
    }
    
    public struct Vector4
    {
        public float x, y, z, w;
        public Vector4(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Vector4 zero => new Vector4(0f, 0f, 0f, 0f);
    }
    
    public struct Quaternion
    {
        public float x, y, z, w;
        public Quaternion(float x, float y, float z, float w) { this.x = x; this.y = y; this.z = z; this.w = w; }
        public static Quaternion identity => new Quaternion(0f, 0f, 0f, 1f);
        public static Quaternion Identity => identity;
        
        public Vector3 eulerAngles
        {
            get
            {
                float sinr_cosp = 2f * (w * x + y * z);
                float cosr_cosp = 1f - 2f * (x * x + y * y);
                float roll = MathF.Atan2(sinr_cosp, cosr_cosp);
                float sinp = 2f * (w * y - z * x);
                float pitch = MathF.Abs(sinp) >= 1f ? MathF.CopySign(MathF.PI / 2f, sinp) : MathF.Asin(sinp);
                float siny_cosp = 2f * (w * z + x * y);
                float cosy_cosp = 1f - 2f * (y * y + z * z);
                float yaw = MathF.Atan2(siny_cosp, cosy_cosp);
                return new Vector3(pitch * Mathf.Rad2Deg, yaw * Mathf.Rad2Deg, roll * Mathf.Rad2Deg);
            }
        }
        
        public static Quaternion Euler(float xDeg, float yDeg, float zDeg)
        {
            float xRad = xDeg * 0.5f * Mathf.Deg2Rad;
            float yRad = yDeg * 0.5f * Mathf.Deg2Rad;
            float zRad = zDeg * 0.5f * Mathf.Deg2Rad;
            float cx = MathF.Cos(xRad), sx = MathF.Sin(xRad);
            float cy = MathF.Cos(yRad), sy = MathF.Sin(yRad);
            float cz = MathF.Cos(zRad), sz = MathF.Sin(zRad);
            return new Quaternion(
                sx * cy * cz - cx * sy * sz,
                cx * sy * cz + sx * cy * sz,
                cx * cy * sz - sx * sy * cz,
                cx * cy * cz + sx * sy * sz);
        }
        
        public static Quaternion operator *(Quaternion a, Quaternion b)
        {
            return new Quaternion(
                a.w * b.x + a.x * b.w + a.y * b.z - a.z * b.y,
                a.w * b.y - a.x * b.z + a.y * b.w + a.z * b.x,
                a.w * b.z + a.x * b.y - a.y * b.x + a.z * b.w,
                a.w * b.w - a.x * b.x - a.y * b.y - a.z * b.z);
        }
        
        public static Quaternion Inverse(Quaternion q)
        {
            float mag2 = q.x * q.x + q.y * q.y + q.z * q.z + q.w * q.w;
            if (mag2 < 1e-12f) return identity;
            float inv = 1f / mag2;
            return new Quaternion(-q.x * inv, -q.y * inv, -q.z * inv, q.w * inv);
        }
        
        public static Vector3 operator *(Quaternion q, Vector3 v)
        {
            float x = q.x, y = q.y, z = q.z, w = q.w;
            float cx = y * v.z - z * v.y;
            float cy = z * v.x - x * v.z;
            float cz = x * v.y - y * v.x;
            float ccx = y * cz - z * cy;
            float ccy = z * cx - x * cz;
            float ccz = x * cy - y * cx;
            return new Vector3(
                v.x + 2f * w * cx + 2f * ccx,
                v.y + 2f * w * cy + 2f * ccy,
                v.z + 2f * w * cz + 2f * ccz);
        }
    }
    
    public static class Mathf
    {
        public const float PI = 3.14159265358979f;
        public const float Deg2Rad = PI / 180f;
        public const float Rad2Deg = 180f / PI;
        
        public static float Sin(float f) => MathF.Sin(f);
        public static float Cos(float f) => MathF.Cos(f);
        public static float Tan(float f) => MathF.Tan(f);
        public static float Asin(float f) => MathF.Asin(f);
        public static float Acos(float f) => MathF.Acos(f);
        public static float Atan2(float y, float x) => MathF.Atan2(y, x);
        public static float Sqrt(float f) => MathF.Sqrt(f);
        public static float Abs(float f) => MathF.Abs(f);
        public static float Min(float a, float b) => MathF.Min(a, b);
        public static float Max(float a, float b) => MathF.Max(a, b);
        public static float Clamp(float v, float min, float max) => Math.Clamp(v, min, max);
        public static float Sign(float f) => MathF.Sign(f);
        public static float Pow(float x, float y) => MathF.Pow(x, y);
        public static float Exp(float f) => MathF.Exp(f);
        public static float Log10(float f) => MathF.Log10(f);
        public static float Log(float f) => MathF.Log(f);
        public static float Lerp(float a, float b, float t) => a + (b - a) * Math.Clamp(t, 0f, 1f);
        public static float MoveTowards(float current, float target, float maxDelta)
        {
            float diff = target - current;
            if (Math.Abs(diff) <= maxDelta) return target;
            return current + Math.Sign(diff) * maxDelta;
        }
        public static float DeltaAngle(float current, float target)
        {
            float delta = MathF.IEEERemainder(target - current, 360f);
            if (delta > 180f) delta -= 360f;
            if (delta < -180f) delta += 360f;
            return delta;
        }
    }
}