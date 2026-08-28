using System.Runtime.InteropServices;
using System.Security;

namespace Aero.View
{
    /// <summary>
    /// 直接 P/Invoke opengl32.dll 的固定管线函数（compatibility profile）。
    /// 这些函数在所有 Windows OpenGL 驱动上都可用（Intel/NVIDIA/AMD）。
    /// 比 OpenTK 4.x 的 GL 绑定更简单稳定，不需要 compat profile 包。
    /// </summary>
    [SuppressUnmanagedCodeSecurity]
    internal static class Gl
    {
        // 矩阵模式
        [DllImport("opengl32.dll")] public static extern void glMatrixMode(uint mode);
        [DllImport("opengl32.dll")] public static extern void glLoadIdentity();
        [DllImport("opengl32.dll")] public static extern void glLoadMatrixf(ref float m);
        [DllImport("opengl32.dll")] public static extern void glMultMatrixf(ref float m);
        [DllImport("opengl32.dll")] public static extern void glPushMatrix();
        [DllImport("opengl32.dll")] public static extern void glPopMatrix();
        [DllImport("opengl32.dll")] public static extern void glTranslatef(float x, float y, float z);
        [DllImport("opengl32.dll")] public static extern void glRotatef(float angle, float x, float y, float z);
        [DllImport("opengl32.dll")] public static extern void glScalef(float x, float y, float z);
        [DllImport("opengl32.dll")] public static extern void glOrtho(double l, double r, double b, double t, double n, double f);

        // 状态
        [DllImport("opengl32.dll")] public static extern void glEnable(uint cap);
        [DllImport("opengl32.dll")] public static extern void glDisable(uint cap);
        [DllImport("opengl32.dll")] public static extern void glBlendFunc(uint sfactor, uint dfactor);
        [DllImport("opengl32.dll")] public static extern void glClearColor(float r, float g, float b, float a);
        [DllImport("opengl32.dll")] public static extern void glClear(uint mask);
        [DllImport("opengl32.dll")] public static extern void glViewport(int x, int y, int w, int h);
        [DllImport("opengl32.dll")] public static extern void glLineWidth(float w);

        // 绘制
        [DllImport("opengl32.dll")] public static extern void glBegin(uint mode);
        [DllImport("opengl32.dll")] public static extern void glEnd();
        [DllImport("opengl32.dll")] public static extern void glColor3f(float r, float g, float b);
        [DllImport("opengl32.dll")] public static extern void glColor4f(float r, float g, float b, float a);
        [DllImport("opengl32.dll")] public static extern void glVertex3f(float x, float y, float z);
        [DllImport("opengl32.dll")] public static extern void glVertex2f(float x, float y);
        [DllImport("opengl32.dll")] public static extern void glTexCoord2f(float u, float v);
        [DllImport("opengl32.dll")] public static extern void glPointSize(float size);

        // 纹理
        [DllImport("opengl32.dll")] public static extern void glGenTextures(int n, ref int textures);
        [DllImport("opengl32.dll")] public static extern void glBindTexture(uint target, int texture);
        [DllImport("opengl32.dll")] public static extern void glTexParameteri(uint target, uint pname, int param);
        [DllImport("opengl32.dll")] public static extern void glTexImage2D(uint target, int level, int internalFormat,
            int w, int h, int border, uint format, uint type, System.IntPtr pixels);

        // 字符串查询
        [DllImport("opengl32.dll", EntryPoint = "glGetString", CharSet = CharSet.Ansi)]
        public static extern System.IntPtr glGetString(uint name);

        // 常量
        public const uint GL_PROJECTION = 0x1701;
        public const uint GL_MODELVIEW = 0x1700;
        public const uint GL_TEXTURE = 0x1702;

        public const uint GL_POINTS = 0x0000;
        public const uint GL_LINES = 0x0001;
        public const uint GL_LINE_STRIP = 0x0003;
        public const uint GL_LINE_LOOP = 0x0002;
        public const uint GL_LINE_SMOOTH = 0x0B20;
        public const uint GL_TRIANGLES = 0x0004;
        public const uint GL_TRIANGLE_STRIP = 0x0005;
        public const uint GL_TRIANGLE_FAN = 0x0006;
        public const uint GL_QUADS = 0x0007;
        public const uint GL_QUAD_STRIP = 0x0008;
        public const uint GL_POLYGON = 0x0009;

        public const uint GL_DEPTH_TEST = 0x0B71;
        public const uint GL_LIGHTING = 0x0B50;
        public const uint GL_BLEND = 0x0BE2;
        public const uint GL_TEXTURE_2D = 0x0DE1;
        public const uint GL_SRC_ALPHA = 0x0302;
        public const uint GL_ONE_MINUS_SRC_ALPHA = 0x0303;
        public const uint GL_ONE = 0x0001;
        public const uint GL_ZERO = 0x0000;

        public const uint GL_TEXTURE_MIN_FILTER = 0x2801;
        public const uint GL_TEXTURE_MAG_FILTER = 0x2800;
        public const uint GL_TEXTURE_WRAP_S = 0x2802;
        public const uint GL_TEXTURE_WRAP_T = 0x2803;
        public const int GL_LINEAR = 0x2601;
        public const int GL_CLAMP_TO_EDGE = 0x812F;

        public const uint GL_RGB = 0x1907;
        public const uint GL_RGBA = 0x1908;
        public const uint GL_BGRA = 0x80E1;
        public const uint GL_UNSIGNED_BYTE = 0x1401;

        public const uint GL_COLOR_BUFFER_BIT = 0x4000;
        public const uint GL_DEPTH_BUFFER_BIT = 0x0100;

        public const uint GL_VERSION = 0x1F02;
        public const uint GL_RENDERER = 0x1F01;

        public static void Enable(uint c) => glEnable(c);
        public static void Disable(uint c) => glDisable(c);
        public static void ClearColor(float r, float g, float b, float a) => glClearColor(r, g, b, a);
        public static void Clear(uint m) => glClear(m);
        public static void Viewport(int x, int y, int w, int h) => glViewport(x, y, w, h);

        public static string GetString(uint name)
        {
            System.IntPtr p = glGetString(name);
            return p == System.IntPtr.Zero ? "" : Marshal.PtrToStringAnsi(p);
        }
    }
}
