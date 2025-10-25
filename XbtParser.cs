using System;
using System.Drawing;
using System.Drawing.Imaging;
using System.IO;
using System.Runtime.InteropServices;

namespace XbtThumbnailProvider
{
    /// <summary>
    /// Parser for XBMC/Kodi XBT texture files (which contain DDS data)
    /// </summary>
    public class XbtParser
    {
        private const uint DDS_MAGIC = 0x20534444; // "DDS " in little-endian

        public static Bitmap ExtractThumbnail(string xbtFilePath, int maxSize = 256)
        {
            try
            {
                using (FileStream fs = new FileStream(xbtFilePath, FileMode.Open, FileAccess.Read))
                using (BinaryReader reader = new BinaryReader(fs))
                {
                    // Read entire file into memory for searching
                    byte[] fileData = reader.ReadBytes((int)fs.Length);
                    
                    // Search for DDS magic bytes "DDS " (0x44 0x44 0x53 0x20)
                    int ddsOffset = FindDDSOffset(fileData);
                    
                    if (ddsOffset < 0)
                    {
                        System.Diagnostics.Debug.WriteLine("DDS magic not found in XBT file");
                        return null;
                    }

                    System.Diagnostics.Debug.WriteLine($"Found DDS at offset: {ddsOffset}");

                    // Extract DDS data from offset to end of file
                    int ddsLength = fileData.Length - ddsOffset;
                    byte[] ddsData = new byte[ddsLength];
                    Array.Copy(fileData, ddsOffset, ddsData, 0, ddsLength);

                    // Decode the DDS data
                    return DecodeDDSData(ddsData, maxSize);
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"XBT Parse Error: {ex.Message}");
                return null;
            }
        }

        private static int FindDDSOffset(byte[] data)
        {
            // Search for "DDS " magic bytes (0x44 0x44 0x53 0x20)
            for (int i = 0; i < data.Length - 4; i++)
            {
                if (data[i] == 0x44 &&      // 'D'
                    data[i + 1] == 0x44 &&  // 'D'
                    data[i + 2] == 0x53 &&  // 'S'
                    data[i + 3] == 0x20)    // ' '
                {
                    return i;
                }
            }
            
            return -1; // Not found
        }

        private static Bitmap DecodeDDSData(byte[] ddsData, int maxSize)
        {
            try
            {
                // Save DDS to a temporary file and load it
                string tempDdsPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".dds");
                
                try
                {
                    File.WriteAllBytes(tempDdsPath, ddsData);
                    
                    // Try to load DDS using various methods
                    Bitmap result = null;
                    
                    // Method 1: Try using Pfim library approach (manual DDS parsing)
                    result = LoadDDSManually(ddsData);
                    
                    if (result != null)
                    {
                        if (result.Width > maxSize || result.Height > maxSize)
                        {
                            return ResizeBitmap(result, maxSize);
                        }
                        return result;
                    }
                    
                    return null;
                }
                finally
                {
                    try
                    {
                        if (File.Exists(tempDdsPath))
                        {
                            File.Delete(tempDdsPath);
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DDS Decode Error: {ex.Message}");
                return null;
            }
        }

        private static Bitmap LoadDDSManually(byte[] ddsData)
        {
            try
            {
                using (MemoryStream ms = new MemoryStream(ddsData))
                using (BinaryReader reader = new BinaryReader(ms))
                {
                    // Read DDS header
                    uint magic = reader.ReadUInt32();
                    if (magic != DDS_MAGIC)
                        return null;

                    // DDS_HEADER structure
                    uint size = reader.ReadUInt32(); // Should be 124
                    uint flags = reader.ReadUInt32();
                    uint height = reader.ReadUInt32();
                    uint width = reader.ReadUInt32();
                    uint pitchOrLinearSize = reader.ReadUInt32();
                    uint depth = reader.ReadUInt32();
                    uint mipMapCount = reader.ReadUInt32();
                    
                    // Skip reserved
                    reader.ReadBytes(11 * 4);

                    // DDS_PIXELFORMAT structure
                    uint pfSize = reader.ReadUInt32();
                    uint pfFlags = reader.ReadUInt32();
                    uint fourCC = reader.ReadUInt32();
                    uint rgbBitCount = reader.ReadUInt32();
                    uint rBitMask = reader.ReadUInt32();
                    uint gBitMask = reader.ReadUInt32();
                    uint bBitMask = reader.ReadUInt32();
                    uint aBitMask = reader.ReadUInt32();

                    // Skip caps and reserved
                    reader.ReadBytes(5 * 4);

                    // Now at pixel data
                    // Check format
                    if (rgbBitCount == 32 && (pfFlags & 0x41) != 0) // DDPF_RGB | DDPF_ALPHAPIXELS
                    {
                        // Uncompressed ARGB
                        return LoadUncompressedDDS(reader, (int)width, (int)height);
                    }
                    else if ((pfFlags & 0x04) != 0) // DDPF_FOURCC (compressed)
                    {
                        // Compressed format (DXT1, DXT3, DXT5, etc.)
                        return LoadCompressedDDS(reader, (int)width, (int)height, fourCC);
                    }

                    return null;
                }
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"Manual DDS Load Error: {ex.Message}");
                return null;
            }
        }

        private static Bitmap LoadUncompressedDDS(BinaryReader reader, int width, int height)
        {
            try
            {
                Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
                BitmapData bmpData = bitmap.LockBits(new Rectangle(0, 0, width, height),
                    ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

                int bytesPerPixel = 4;
                int stride = bmpData.Stride;
                byte[] pixels = new byte[stride * height];

                for (int y = 0; y < height; y++)
                {
                    for (int x = 0; x < width; x++)
                    {
                        byte b = reader.ReadByte();
                        byte g = reader.ReadByte();
                        byte r = reader.ReadByte();
                        byte a = reader.ReadByte();

                        int offset = y * stride + x * bytesPerPixel;
                        pixels[offset] = b;
                        pixels[offset + 1] = g;
                        pixels[offset + 2] = r;
                        pixels[offset + 3] = a;
                    }
                }

                Marshal.Copy(pixels, 0, bmpData.Scan0, pixels.Length);
                bitmap.UnlockBits(bmpData);

                return bitmap;
            }
            catch
            {
                return null;
            }
        }

        private static Bitmap LoadCompressedDDS(BinaryReader reader, int width, int height, uint fourCC)
        {
            try
            {
                string format = GetFourCCString(fourCC);
                
                if (format == "DXT1")
                {
                    return DecompressDXT1(reader, width, height);
                }
                else if (format == "DXT5" || format == "DXT3")
                {
                    return DecompressDXT5(reader, width, height);
                }
                
                // Unsupported format - create placeholder
                Bitmap bitmap = new Bitmap(width, height);
                using (Graphics g = Graphics.FromImage(bitmap))
                {
                    g.Clear(Color.DarkGray);
                    using (Font font = new Font("Arial", Math.Min(width, height) / 10))
                    using (StringFormat sf = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                    {
                        g.DrawString($"{format}\n{width}x{height}", font, Brushes.White, 
                            new RectangleF(0, 0, width, height), sf);
                    }
                }
                return bitmap;
            }
            catch (Exception ex)
            {
                System.Diagnostics.Debug.WriteLine($"DXT Decompression Error: {ex.Message}");
                return null;
            }
        }

        private static Bitmap DecompressDXT1(BinaryReader reader, int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            
            int blockCountX = (width + 3) / 4;
            int blockCountY = (height + 3) / 4;

            for (int by = 0; by < blockCountY; by++)
            {
                for (int bx = 0; bx < blockCountX; bx++)
                {
                    // Read DXT1 block (8 bytes)
                    ushort color0 = reader.ReadUInt16();
                    ushort color1 = reader.ReadUInt16();
                    uint indices = reader.ReadUInt32();

                    // Decode colors
                    Color[] colors = new Color[4];
                    colors[0] = RGB565ToColor(color0);
                    colors[1] = RGB565ToColor(color1);

                    if (color0 > color1)
                    {
                        colors[2] = BlendColors(colors[0], colors[1], 2.0f / 3.0f);
                        colors[3] = BlendColors(colors[0], colors[1], 1.0f / 3.0f);
                    }
                    else
                    {
                        colors[2] = BlendColors(colors[0], colors[1], 0.5f);
                        colors[3] = Color.Transparent;
                    }

                    // Decode pixels in this block
                    for (int py = 0; py < 4; py++)
                    {
                        for (int px = 0; px < 4; px++)
                        {
                            int x = bx * 4 + px;
                            int y = by * 4 + py;

                            if (x < width && y < height)
                            {
                                int index = (int)((indices >> ((py * 4 + px) * 2)) & 0x3);
                                bitmap.SetPixel(x, y, colors[index]);
                            }
                        }
                    }
                }
            }

            return bitmap;
        }

        private static Bitmap DecompressDXT5(BinaryReader reader, int width, int height)
        {
            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            
            int blockCountX = (width + 3) / 4;
            int blockCountY = (height + 3) / 4;

            for (int by = 0; by < blockCountY; by++)
            {
                for (int bx = 0; bx < blockCountX; bx++)
                {
                    // Read DXT5 block (16 bytes)
                    // Alpha block (8 bytes)
                    byte alpha0 = reader.ReadByte();
                    byte alpha1 = reader.ReadByte();
                    
                    byte[] alphaIndices = new byte[6];
                    for (int i = 0; i < 6; i++)
                    {
                        alphaIndices[i] = reader.ReadByte();
                    }

                    // Color block (8 bytes)
                    ushort color0 = reader.ReadUInt16();
                    ushort color1 = reader.ReadUInt16();
                    uint indices = reader.ReadUInt32();

                    // Decode alpha palette
                    byte[] alphaPalette = new byte[8];
                    alphaPalette[0] = alpha0;
                    alphaPalette[1] = alpha1;
                    
                    if (alpha0 > alpha1)
                    {
                        for (int i = 0; i < 6; i++)
                        {
                            alphaPalette[2 + i] = (byte)(((6 - i) * alpha0 + (i + 1) * alpha1) / 7);
                        }
                    }
                    else
                    {
                        for (int i = 0; i < 4; i++)
                        {
                            alphaPalette[2 + i] = (byte)(((4 - i) * alpha0 + (i + 1) * alpha1) / 5);
                        }
                        alphaPalette[6] = 0;
                        alphaPalette[7] = 255;
                    }

                    // Decode colors
                    Color[] colors = new Color[4];
                    colors[0] = RGB565ToColor(color0);
                    colors[1] = RGB565ToColor(color1);
                    colors[2] = BlendColors(colors[0], colors[1], 2.0f / 3.0f);
                    colors[3] = BlendColors(colors[0], colors[1], 1.0f / 3.0f);

                    // Decode pixels in this block
                    ulong alphaData = ((ulong)alphaIndices[5] << 40) | 
                                     ((ulong)alphaIndices[4] << 32) | 
                                     ((ulong)alphaIndices[3] << 24) | 
                                     ((ulong)alphaIndices[2] << 16) | 
                                     ((ulong)alphaIndices[1] << 8) | 
                                     alphaIndices[0];

                    for (int py = 0; py < 4; py++)
                    {
                        for (int px = 0; px < 4; px++)
                        {
                            int x = bx * 4 + px;
                            int y = by * 4 + py;

                            if (x < width && y < height)
                            {
                                int colorIndex = (int)((indices >> ((py * 4 + px) * 2)) & 0x3);
                                int alphaIndex = (int)((alphaData >> ((py * 4 + px) * 3)) & 0x7);
                                
                                Color baseColor = colors[colorIndex];
                                byte alpha = alphaPalette[alphaIndex];
                                
                                bitmap.SetPixel(x, y, Color.FromArgb(alpha, baseColor.R, baseColor.G, baseColor.B));
                            }
                        }
                    }
                }
            }

            return bitmap;
        }

        private static Color RGB565ToColor(ushort rgb565)
        {
            int r = ((rgb565 >> 11) & 0x1F) << 3;
            int g = ((rgb565 >> 5) & 0x3F) << 2;
            int b = (rgb565 & 0x1F) << 3;
            
            // Expand to full 8-bit range
            r |= r >> 5;
            g |= g >> 6;
            b |= b >> 5;
            
            return Color.FromArgb(255, r, g, b);
        }

        private static Color BlendColors(Color c0, Color c1, float factor)
        {
            int r = (int)(c0.R * factor + c1.R * (1 - factor));
            int g = (int)(c0.G * factor + c1.G * (1 - factor));
            int b = (int)(c0.B * factor + c1.B * (1 - factor));
            
            return Color.FromArgb(255, r, g, b);
        }

        private static string GetFourCCString(uint fourCC)
        {
            byte[] bytes = BitConverter.GetBytes(fourCC);
            return System.Text.Encoding.ASCII.GetString(bytes);
        }

        private static Bitmap DecodeImageData(byte[] data, int width, int height, uint format)
        {
            try
            {
                switch (format)
                {
                    case 0: // A8R8G8B8 (32-bit ARGB)
                        return DecodeARGB(data, width, height);
                    
                    case 1: // A8 (8-bit alpha)
                        return DecodeA8(data, width, height);
                    
                    default:
                        return DecodeARGB(data, width, height);
                }
            }
            catch
            {
                return null;
            }
        }

        private static Bitmap DecodeARGB(byte[] data, int width, int height)
        {
            int expectedSize = width * height * 4;
            if (data.Length < expectedSize)
                return null;

            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            BitmapData bmpData = bitmap.LockBits(new Rectangle(0, 0, width, height),
                ImageLockMode.WriteOnly, PixelFormat.Format32bppArgb);

            Marshal.Copy(data, 0, bmpData.Scan0, Math.Min(data.Length, expectedSize));
            bitmap.UnlockBits(bmpData);

            return bitmap;
        }

        private static Bitmap DecodeA8(byte[] data, int width, int height)
        {
            int expectedSize = width * height;
            if (data.Length < expectedSize)
                return null;

            Bitmap bitmap = new Bitmap(width, height, PixelFormat.Format32bppArgb);
            
            for (int y = 0; y < height; y++)
            {
                for (int x = 0; x < width; x++)
                {
                    byte alpha = data[y * width + x];
                    bitmap.SetPixel(x, y, Color.FromArgb(alpha, 255, 255, 255));
                }
            }

            return bitmap;
        }

        private static Bitmap ResizeBitmap(Bitmap source, int maxSize)
        {
            float ratio = Math.Min((float)maxSize / source.Width, (float)maxSize / source.Height);
            int newWidth = (int)(source.Width * ratio);
            int newHeight = (int)(source.Height * ratio);

            Bitmap resized = new Bitmap(newWidth, newHeight);
            using (Graphics g = Graphics.FromImage(resized))
            {
                g.InterpolationMode = System.Drawing.Drawing2D.InterpolationMode.HighQualityBicubic;
                g.DrawImage(source, 0, 0, newWidth, newHeight);
            }

            source.Dispose();
            return resized;
        }
    }
}