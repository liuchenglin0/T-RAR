using System;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;

namespace JackyLau.Compressor
{
    public static class ImageCompressor
    {
        public static long Compress(string input, string output, int quality, int maxEdge, bool onlySmaller)
        {
            long original = new FileInfo(input).Length;
            string ext = Path.GetExtension(input).ToLowerInvariant();
            ImageFormat format = ext == ".png" ? ImageFormat.Png : (ext == ".bmp" ? ImageFormat.Bmp : ImageFormat.Jpeg);

            using (Image source = Image.FromFile(input))
            {
                int width = source.Width;
                int height = source.Height;
                if (maxEdge > 0 && Math.Max(width, height) > maxEdge)
                {
                    double scale = (double)maxEdge / Math.Max(width, height);
                    width = Math.Max(1, (int)Math.Round(width * scale));
                    height = Math.Max(1, (int)Math.Round(height * scale));
                }

                using (Bitmap target = new Bitmap(width, height, PixelFormat.Format32bppArgb))
                {
                    using (Graphics g = Graphics.FromImage(target))
                    {
                        g.SmoothingMode = SmoothingMode.HighQuality;
                        g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                        g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                        g.DrawImage(source, 0, 0, width, height);
                    }

                    string temp = output + ".tmp";
                    try
                    {
                        if (format == ImageFormat.Jpeg)
                        {
                            ImageCodecInfo jpeg = null;
                            foreach (ImageCodecInfo codec in ImageCodecInfo.GetImageEncoders())
                            {
                                if (codec.FormatID == ImageFormat.Jpeg.Guid) { jpeg = codec; break; }
                            }
                            using (EncoderParameters ep = new EncoderParameters(1))
                            {
                                ep.Param[0] = new EncoderParameter(Encoder.Quality, (long)quality);
                                if (jpeg != null) target.Save(temp, jpeg, ep);
                                else target.Save(temp, ImageFormat.Jpeg);
                            }
                        }
                        else
                        {
                            target.Save(temp, format);
                        }
                    }
                    catch
                    {
                        TryDelete(temp);
                        throw;
                    }

                    long compressed = new FileInfo(temp).Length;
                    if (onlySmaller && compressed >= original)
                    {
                        TryDelete(temp);
                        return -1;
                    }
                    TryDelete(output);
                    File.Move(temp, output);
                    return compressed;
                }
            }
        }

        private static void TryDelete(string path)
        {
            try { if (File.Exists(path)) File.Delete(path); } catch { }
        }
    }
}
