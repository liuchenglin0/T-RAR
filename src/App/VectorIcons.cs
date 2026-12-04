using System;
using System.Drawing;
using System.Drawing.Drawing2D;

namespace JackyLau.Compressor
{
    public static class VectorIcons
    {
        public static void Draw(Graphics g, string kind, Rectangle rect, Color color, float width)
        {
            if (rect.Width <= 0 || rect.Height <= 0) return;
            GraphicsState state = g.Save();
            g.SmoothingMode = SmoothingMode.AntiAlias;
            g.TranslateTransform(rect.X, rect.Y);
            float scale = Math.Min(rect.Width, rect.Height) / 24f;
            g.ScaleTransform(scale, scale);
            using (Pen pen = new Pen(color, width))
            {
                pen.StartCap = LineCap.Round;
                pen.EndCap = LineCap.Round;
                pen.LineJoin = LineJoin.Round;
                DrawPath(g, pen, kind, color);
            }
            g.Restore(state);
        }

        private static void DrawPath(Graphics g, Pen pen, string kind, Color color)
        {
            switch (kind)
            {
                case "archive":
                    g.DrawRectangle(pen, 4.5f, 5, 15, 15);
                    g.DrawLine(pen, 4.5f, 9, 19.5f, 9);
                    g.DrawLine(pen, 12, 9, 12, 17);
                    g.DrawLine(pen, 12, 12, 10, 12);
                    g.DrawLine(pen, 12, 14, 10, 14);
                    break;
                case "extract":
                    g.DrawRectangle(pen, 4.5f, 4.5f, 15, 10);
                    g.DrawLine(pen, 4.5f, 10, 19.5f, 10);
                    g.DrawLine(pen, 12, 13, 12, 20);
                    g.DrawLine(pen, 9, 17, 12, 20);
                    g.DrawLine(pen, 15, 17, 12, 20);
                    break;
                case "oneclick":
                    g.DrawRectangle(pen, 4.5f, 6, 12, 13);
                    g.DrawLine(pen, 4.5f, 10, 16.5f, 10);
                    g.DrawLine(pen, 15, 3, 18, 6);
                    g.DrawLine(pen, 21, 9, 18, 6);
                    g.DrawLine(pen, 18, 6, 18, 12);
                    g.DrawLine(pen, 18, 12, 20, 13);
                    break;
                case "add":
                    g.DrawRectangle(pen, 4.5f, 5, 15, 15);
                    g.DrawLine(pen, 4.5f, 9, 19.5f, 9);
                    g.DrawLine(pen, 12, 12, 12, 17.5f);
                    g.DrawLine(pen, 9.25f, 14.75f, 14.75f, 14.75f);
                    break;
                case "new":
                    g.DrawRectangle(pen, 4.5f, 5, 12.5f, 15);
                    g.DrawLine(pen, 4.5f, 9, 17, 9);
                    g.DrawLine(pen, 17, 13, 21, 13);
                    g.DrawLine(pen, 19, 11, 19, 15);
                    break;
                case "trash":
                    g.DrawLine(pen, 4.5f, 7, 19.5f, 7);
                    g.DrawLine(pen, 9, 4.5f, 15, 4.5f);
                    g.DrawLine(pen, 6.5f, 7, 7.5f, 20);
                    g.DrawLine(pen, 17.5f, 7, 16.5f, 20);
                    g.DrawLine(pen, 7.5f, 20, 16.5f, 20);
                    g.DrawLine(pen, 10.5f, 10, 10.5f, 17);
                    g.DrawLine(pen, 13.5f, 10, 13.5f, 17);
                    break;
                case "test":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(4, 4, 16, 16);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 8, 12.2f, 11, 15.2f);
                    g.DrawLine(pen, 11, 15.2f, 16.5f, 9);
                    break;
                case "repair":
                    g.DrawLine(pen, 14.5f, 4.5f, 18.5f, 8.5f);
                    g.DrawLine(pen, 18.5f, 8.5f, 16.5f, 10.5f);
                    g.DrawLine(pen, 16.5f, 10.5f, 12, 6);
                    g.DrawLine(pen, 12, 6, 14.5f, 4.5f);
                    g.DrawLine(pen, 11.5f, 6.5f, 5, 13);
                    g.DrawLine(pen, 5, 13, 4, 20);
                    g.DrawLine(pen, 4, 20, 11, 19);
                    g.DrawLine(pen, 11, 19, 17.5f, 12.5f);
                    break;
                case "more":
                    using (SolidBrush b = new SolidBrush(color))
                    {
                        g.FillEllipse(b, 5, 11, 2.6f, 2.6f);
                        g.FillEllipse(b, 10.7f, 11, 2.6f, 2.6f);
                        g.FillEllipse(b, 16.4f, 11, 2.6f, 2.6f);
                    }
                    break;
                case "folder":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddLine(3.5f, 7, 9.5f, 7);
                        p.AddLine(9.5f, 7, 11, 9);
                        p.AddLine(11, 9, 20.5f, 9);
                        p.AddLine(20.5f, 9, 20.5f, 18.5f);
                        p.AddLine(20.5f, 18.5f, 3.5f, 18.5f);
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 3.5f, 10, 20.5f, 10);
                    break;
                case "clock":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(4, 4, 16, 16);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 12, 7.5f, 12, 12);
                    g.DrawLine(pen, 12, 12, 15.5f, 14);
                    break;
                case "settings":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(8.5f, 8.5f, 7, 7);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 12, 3, 12, 6);
                    g.DrawLine(pen, 12, 18, 12, 21);
                    g.DrawLine(pen, 3, 12, 6, 12);
                    g.DrawLine(pen, 18, 12, 21, 12);
                    g.DrawLine(pen, 5.6f, 5.6f, 7.7f, 7.7f);
                    g.DrawLine(pen, 16.3f, 16.3f, 18.4f, 18.4f);
                    g.DrawLine(pen, 18.4f, 5.6f, 16.3f, 7.7f);
                    g.DrawLine(pen, 7.7f, 16.3f, 5.6f, 18.4f);
                    break;
                case "help":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(3.5f, 3.5f, 17, 17);
                        g.DrawPath(pen, p);
                    }
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddArc(8.5f, 7, 7, 6, 200, 220);
                        p.AddLine(12, 13, 12, 14.5f);
                        g.DrawPath(pen, p);
                    }
                    using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, 11.1f, 16.6f, 1.9f, 1.9f);
                    break;
                case "close":
                    g.DrawLine(pen, 7, 7, 17, 17);
                    g.DrawLine(pen, 17, 7, 7, 17);
                    break;
                case "minimize":
                    g.DrawLine(pen, 6, 12, 18, 12);
                    break;
                case "maximize":
                    g.DrawRectangle(pen, 6.5f, 6.5f, 11, 11);
                    break;
                case "restore":
                    g.DrawRectangle(pen, 5.5f, 8.5f, 9.5f, 9.5f);
                    g.DrawLine(pen, 8.5f, 8.5f, 8.5f, 5.5f);
                    g.DrawLine(pen, 8.5f, 5.5f, 18, 5.5f);
                    g.DrawLine(pen, 18, 5.5f, 18, 15);
                    break;
                case "back":
                    g.DrawLine(pen, 14, 5, 7, 12);
                    g.DrawLine(pen, 7, 12, 14, 19);
                    break;
                case "up":
                    g.DrawLine(pen, 5, 14, 12, 7);
                    g.DrawLine(pen, 12, 7, 19, 14);
                    break;
                case "refresh":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddArc(4.5f, 4.5f, 15, 15, 40, 280);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 17.5f, 4, 19.3f, 8.4f);
                    g.DrawLine(pen, 19.3f, 8.4f, 14.8f, 8.2f);
                    break;
                case "search":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(4, 4, 12, 12);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 14.5f, 14.5f, 20, 20);
                    break;
                case "open":
                    g.DrawLine(pen, 4, 9, 10, 9);
                    g.DrawLine(pen, 10, 9, 12, 11);
                    g.DrawLine(pen, 12, 11, 20, 11);
                    g.DrawLine(pen, 20, 11, 20, 19);
                    g.DrawLine(pen, 20, 19, 4, 19);
                    g.DrawLine(pen, 4, 19, 4, 9);
                    break;
                case "layers":
                    g.DrawLine(pen, 12, 3.5f, 20, 8);
                    g.DrawLine(pen, 20, 8, 12, 12.5f);
                    g.DrawLine(pen, 12, 12.5f, 4, 8);
                    g.DrawLine(pen, 4, 8, 12, 3.5f);
                    g.DrawLine(pen, 4, 12, 12, 16.5f);
                    g.DrawLine(pen, 12, 16.5f, 20, 12);
                    g.DrawLine(pen, 4, 16, 12, 20.5f);
                    g.DrawLine(pen, 12, 20.5f, 20, 16);
                    break;
                case "convert":
                    g.DrawLine(pen, 4, 8, 18, 8);
                    g.DrawLine(pen, 15, 5, 18, 8);
                    g.DrawLine(pen, 15, 11, 18, 8);
                    g.DrawLine(pen, 20, 16, 6, 16);
                    g.DrawLine(pen, 9, 13, 6, 16);
                    g.DrawLine(pen, 9, 19, 6, 16);
                    break;
                case "chevron-right":
                    g.DrawLine(pen, 9, 5, 16, 12);
                    g.DrawLine(pen, 16, 12, 9, 19);
                    break;
                case "chevron-down":
                    g.DrawLine(pen, 5, 9, 12, 16);
                    g.DrawLine(pen, 12, 16, 19, 9);
                    break;
                case "shield":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddLine(12, 3, 20, 6);
                        p.AddLine(20, 6, 19, 14);
                        p.AddLine(19, 14, 12, 21);
                        p.AddLine(12, 21, 5, 14);
                        p.AddLine(5, 14, 4, 6);
                        p.CloseFigure();
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 8.5f, 12, 11, 14.5f);
                    g.DrawLine(pen, 11, 14.5f, 15.5f, 9.5f);
                    break;
                case "info":
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddEllipse(3.5f, 3.5f, 17, 17);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 12, 10.5f, 12, 17);
                    using (SolidBrush b = new SolidBrush(color)) g.FillEllipse(b, 11.1f, 6.6f, 1.9f, 1.9f);
                    break;
                case "lock":
                    g.DrawRectangle(pen, 5, 10.5f, 14, 10);
                    using (GraphicsPath p = new GraphicsPath())
                    {
                        p.AddArc(8, 4, 8, 9, 180, 180);
                        g.DrawPath(pen, p);
                    }
                    g.DrawLine(pen, 8, 10.5f, 8, 9);
                    g.DrawLine(pen, 16, 10.5f, 16, 9);
                    break;
                case "download":
                    g.DrawLine(pen, 12, 3.5f, 12, 15);
                    g.DrawLine(pen, 7, 10, 12, 15);
                    g.DrawLine(pen, 17, 10, 12, 15);
                    g.DrawLine(pen, 4.5f, 19.5f, 19.5f, 19.5f);
                    break;
                case "plus":
                    g.DrawLine(pen, 12, 5, 12, 19);
                    g.DrawLine(pen, 5, 12, 19, 12);
                    break;
            }
        }
    }
}
