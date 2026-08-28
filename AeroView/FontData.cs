using System.Drawing;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Runtime.InteropServices;

namespace Aero.View
{
    /// <summary>
    /// ASCII 字符纹理：用 System.Drawing 把 96 个 ASCII 可见字符渲染到 16x8 网格，
    /// 上传为 OpenGL 纹理。字符 8x12 像素，纹理总大小 128x96。
    /// </summary>
    public sealed class FontData
    {
        public const int CharW = 8;
        public const int CharH = 12;
        public const int Cols = 16;
        public const int Rows = 8;

        /// <summary>
        /// 构造 OpenGL 纹理对象。返回纹理 ID。
        /// </summary>
        public int BuildTexture()
        {
            int texW = CharW * Cols;   // 128
            int texH = CharH * Rows;   // 96

            using var bmp = new Bitmap(texW, texH, PixelFormat.Format32bppArgb);
            using var g = Graphics.FromImage(bmp);
            g.Clear(System.Drawing.Color.Transparent);

            using var font = new Font(new FontFamily("Consolas"), 11f, FontStyle.Regular, GraphicsUnit.Pixel);
            g.TextRenderingHint = TextRenderingHint.AntiAlias;

            var brush = new SolidBrush(System.Drawing.Color.White);

            for (int i = 0; i < 96; i++)
            {
                char c = (char)(32 + i);
                int col = i % Cols;
                int row = i / Cols;
                var sf = new StringFormat(StringFormat.GenericDefault)
                {
                    Alignment = StringAlignment.Center,
                    LineAlignment = StringAlignment.Center
                };
                var rect = new Rectangle(col * CharW, row * CharH, CharW, CharH);
                g.DrawString(c.ToString(), font, brush, rect, sf);
            }

            // 锁定像素数据
            BitmapData data = bmp.LockBits(
                new Rectangle(0, 0, texW, texH),
                ImageLockMode.ReadOnly,
                bmp.PixelFormat);

            int texId = 0;
            Gl.glGenTextures(1, ref texId);
            Gl.glBindTexture(Gl.GL_TEXTURE_2D, texId);
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_MIN_FILTER, Gl.GL_LINEAR);
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_MAG_FILTER, Gl.GL_LINEAR);
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_WRAP_S, Gl.GL_CLAMP_TO_EDGE);
            Gl.glTexParameteri(Gl.GL_TEXTURE_2D, Gl.GL_TEXTURE_WRAP_T, Gl.GL_CLAMP_TO_EDGE);

            Gl.glTexImage2D(
                Gl.GL_TEXTURE_2D, 0, 4,
                texW, texH, 0,
                Gl.GL_BGRA, Gl.GL_UNSIGNED_BYTE,
                data.Scan0);

            bmp.UnlockBits(data);
            return texId;
        }
    }
}
