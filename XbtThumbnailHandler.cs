using System;
using System.Drawing;
using System.Runtime.InteropServices;
using SharpShell.Attributes;
using SharpShell.SharpThumbnailHandler;
using System.IO;

namespace XbtThumbnailProvider
{
    /// <summary>
    /// XBT Thumbnail Handler for Windows Explorer
    /// </summary>
    [ComVisible(true)]
    [COMServerAssociation(AssociationType.ClassOfExtension, ".xbt")]
    public class XbtThumbnailHandler : SharpThumbnailHandler
    {
        /// <summary>
        /// Gets the thumbnail image for the XBT file
        /// </summary>
        /// <param name="width">The width of the thumbnail</param>
        /// <returns>The thumbnail image</returns>
        protected override Bitmap GetThumbnailImage(uint width)
        {
            try
            {
                // SharpShell provides us with a stream to the file
                if (SelectedItemStream == null)
                {
                    return CreateErrorThumbnail((int)width);
                }

                // Copy stream to a temporary file since our parser works with file paths
                string tempPath = Path.Combine(Path.GetTempPath(), Guid.NewGuid().ToString() + ".xbt");
                
                try
                {
                    using (FileStream fileStream = new FileStream(tempPath, FileMode.Create, FileAccess.Write))
                    {
                        SelectedItemStream.CopyTo(fileStream);
                    }
                    
                    // Reset stream position for potential reuse
                    if (SelectedItemStream.CanSeek)
                    {
                        SelectedItemStream.Seek(0, SeekOrigin.Begin);
                    }

                    // Extract thumbnail from the temp XBT file
                    Bitmap thumbnail = XbtParser.ExtractThumbnail(tempPath, (int)width);

                    if (thumbnail == null)
                    {
                        return CreateErrorThumbnail((int)width);
                    }

                    return thumbnail;
                }
                finally
                {
                    // Clean up temp file
                    try
                    {
                        if (File.Exists(tempPath))
                        {
                            File.Delete(tempPath);
                        }
                    }
                    catch { }
                }
            }
            catch (Exception ex)
            {
                // Log the error
                System.Diagnostics.Debug.WriteLine($"XBT Thumbnail Error: {ex.Message}");
                
                return CreateErrorThumbnail((int)width);
            }
        }

        /// <summary>
        /// Creates a simple error/placeholder thumbnail
        /// </summary>
        private Bitmap CreateErrorThumbnail(int size)
        {
            try
            {
                Bitmap errorBitmap = new Bitmap(size, size);
                using (Graphics g = Graphics.FromImage(errorBitmap))
                {
                    // Gray background
                    g.Clear(Color.FromArgb(240, 240, 240));

                    // Draw XBT text
                    using (Font font = new Font("Arial", size / 8, FontStyle.Bold))
                    {
                        string text = "XBT";
                        SizeF textSize = g.MeasureString(text, font);
                        float x = (size - textSize.Width) / 2;
                        float y = (size - textSize.Height) / 2;
                        
                        g.DrawString(text, font, Brushes.DarkGray, x, y);
                    }

                    // Draw border
                    using (Pen pen = new Pen(Color.Gray, 2))
                    {
                        g.DrawRectangle(pen, 1, 1, size - 3, size - 3);
                    }
                }
                return errorBitmap;
            }
            catch
            {
                return null;
            }
        }
    }
}