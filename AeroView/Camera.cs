using System;
using OpenTK.Mathematics;

namespace Aero.View
{
    /// <summary>
    /// 相机：跟随飞机，定位到机身后上方，并看向机头前方略下方。
    /// 用平滑插值避免抖动，跟随参数与 Unity FollowCamera 一致。
    /// </summary>
    public sealed class Camera
    {
        public float BackDistance = 25f;
        public float UpDistance = 10f;
        public float PositionSmoothing = 0.15f;
        public float RotationSmoothing = 0.2f;
        public float FovDeg = 60f;
        public float NearClip = 0.5f;
        public float FarClip = 5000f;

        private Vector3 pos = new Vector3(0, 100, -50);
        private Quaternion rot = Quaternion.Identity;
        private bool firstFrame = true;

        public void Update(Vector3 aircraftPos, Quaternion aircraftQuat, int viewportW, int viewportH,
                           Vector3 shakeOffset = default, float overrideFov = 0f)
        {
            // AeroSim 约定 quat 把 (0,0,1) 旋转到机头方向
            Vector3 forward = aircraftQuat * Vector3.UnitZ;
            Vector3 up = aircraftQuat * Vector3.UnitY;

            Vector3 desiredPos = aircraftPos - forward * BackDistance + up * UpDistance;
            Vector3 lookAt = aircraftPos + forward * 30f - up * 5f;
            Quaternion desiredRot = QuaternionLookAt(desiredPos, lookAt, Vector3.UnitY);

            if (firstFrame)
            {
                pos = desiredPos;
                rot = desiredRot;
                firstFrame = false;
            }
            else
            {
                float posT = 1f - Math.Clamp(PositionSmoothing, 0f, 0.95f);
                float rotT = 1f - Math.Clamp(RotationSmoothing, 0f, 0.95f);
                pos = Vector3.Lerp(pos, desiredPos, posT);
                rot = Quaternion.Slerp(rot, desiredRot, rotT);
            }

            // 叠加震动偏移
            Vector3 finalPos = pos + shakeOffset;
            float fov = overrideFov > 0f ? overrideFov : FovDeg;

            // 设置投影矩阵
            float aspect = viewportW > 0 && viewportH > 0
                ? viewportW / (float)viewportH : 1f;

            Gl.glMatrixMode(Gl.GL_PROJECTION);
            Gl.glLoadIdentity();
            Matrix4 proj = Matrix4.CreatePerspectiveFieldOfView(
                fov * MathHelper.Pi / 180f, aspect, NearClip, FarClip);
            LoadMatrix(proj);

            // 设置视图矩阵 = 平移(-pos) * 旋转(rot.Inverted)
            Gl.glMatrixMode(Gl.GL_MODELVIEW);
            Gl.glLoadIdentity();
            Matrix4 view = Matrix4.CreateTranslation(-finalPos) * Matrix4.CreateFromQuaternion(rot.Inverted());
            LoadMatrix(view);
        }

        // OpenTK 4.x Matrix4 是行主序，OpenGL glLoadMatrixf 期望列主序，需转置
        private static void LoadMatrix(Matrix4 m)
        {
            float[] col = new float[16]
            {
                m.Row0.X, m.Row1.X, m.Row2.X, m.Row3.X,  // 第 1 列
                m.Row0.Y, m.Row1.Y, m.Row2.Y, m.Row3.Y,
                m.Row0.Z, m.Row1.Z, m.Row2.Z, m.Row3.Z,
                m.Row0.W, m.Row1.W, m.Row2.W, m.Row3.W,
            };
            Gl.glLoadMatrixf(ref col[0]);
        }

        private static Quaternion QuaternionLookAt(Vector3 eye, Vector3 target, Vector3 up)
        {
            Vector3 forward = (target - eye).Normalized();
            Vector3 right = Vector3.Cross(forward, up).Normalized();
            Vector3 realUp = Vector3.Cross(right, forward).Normalized();

            // 构造旋转矩阵（OpenTK 矩阵是行主序）
            Matrix3 m = new Matrix3(
                right.X, right.Y, right.Z,
                realUp.X, realUp.Y, realUp.Z,
                -forward.X, -forward.Y, -forward.Z
            );
            return Quaternion.FromMatrix(m);
        }
    }
}
