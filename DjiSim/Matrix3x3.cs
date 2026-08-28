using System;
using UnityEngine;

namespace Aero.DjiSim
{
    /// <summary>
    /// 3x3 matrix for inertia tensor
    /// </summary>
    public struct Matrix3x3
    {
        public float m00, m01, m02;
        public float m10, m11, m12;
        public float m20, m21, m22;
        
        public Matrix3x3(float a00, float a01, float a02,
                          float a10, float a11, float a12,
                          float a20, float a21, float a22)
        {
            m00 = a00; m01 = a01; m02 = a02;
            m10 = a10; m11 = a11; m12 = a12;
            m20 = a20; m21 = a21; m22 = a22;
        }
        
        public static Matrix3x3 Diagonal(float xx, float yy, float zz)
            => new Matrix3x3(xx, 0, 0, 0, yy, 0, 0, 0, zz);
        
        public static Vector3 operator *(Matrix3x3 m, Vector3 v)
            => new Vector3(
                m.m00 * v.x + m.m01 * v.y + m.m02 * v.z,
                m.m10 * v.x + m.m11 * v.y + m.m12 * v.z,
                m.m20 * v.x + m.m21 * v.y + m.m22 * v.z);
        
        public Matrix3x3 Inverse()
        {
            float det = 
                m00 * (m11 * m22 - m12 * m21) -
                m01 * (m10 * m22 - m12 * m20) +
                m02 * (m10 * m21 - m11 * m20);
            
            if (MathF.Abs(det) < 1e-10f) return Diagonal(1f, 1f, 1f);
            
            float invDet = 1f / det;
            
            return new Matrix3x3(
                (m11 * m22 - m12 * m21) * invDet,
                (m02 * m21 - m01 * m22) * invDet,
                (m01 * m12 - m02 * m11) * invDet,
                (m12 * m20 - m10 * m22) * invDet,
                (m00 * m22 - m02 * m20) * invDet,
                (m02 * m10 - m00 * m12) * invDet,
                (m10 * m21 - m11 * m20) * invDet,
                (m01 * m20 - m00 * m21) * invDet,
                (m00 * m11 - m01 * m10) * invDet);
        }
    }
}
