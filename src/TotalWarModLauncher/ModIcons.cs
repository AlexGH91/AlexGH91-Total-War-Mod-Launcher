using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.IO;
using System.Linq;
using System.Threading;
using System.Threading.Tasks;

namespace TotalWarModLauncher
{
    /// <summary>
    /// Mod pictures. Total War mods keep a picture next to the pack with the same name, "my_mod.pack" -> "my_mod.png",
    /// both in /data and in the Workshop folders.
    ///
    /// Loaded in the background, scaled down once and cached. <see cref="Loaded"/> fires when one is ready
    /// (careful: from a worker thread).
    /// </summary>
    public sealed class ModIcons : IDisposable
    {
        public const int ThumbnailSize = 96;
        public const int PreviewSize = 320;

        private readonly object sync = new object();
        private readonly Dictionary<string, Entry> cache = new Dictionary<string, Entry>(StringComparer.OrdinalIgnoreCase);
        private readonly SemaphoreSlim loading = new SemaphoreSlim(4);

        /// <summary>
        /// Plan B when there's no picture next to the pack, e.g. the one we downloaded from the Workshop.
        /// Gets the pack path, returns an image path or null.
        /// </summary>
        public Func<string, string> FallbackPath { get; set; }

        /// <summary>An image is ready (pack path as argument). Fires on a worker thread!</summary>
        public event Action<string> Loaded;

        /// <summary>The .png/.jpg next to the pack, if there is one.</summary>
        public static string ImagePath(string packPath)
        {
            foreach (string extension in new[] { ".png", ".jpg" })
            {
                string path = Path.ChangeExtension(packPath, extension);
                if (File.Exists(path))
                {
                    return path;
                }
            }

            return null;
        }

        /// <summary>Small square for the list. Null while loading or if there's no picture.</summary>
        public Image Thumbnail(string packPath)
        {
            Entry entry = Get(packPath);
            return entry.Thumbnail;
        }

        /// <summary>Bigger one for the side panel. Same deal, null until it's loaded.</summary>
        public Image Preview(string packPath)
        {
            Entry entry = Get(packPath);
            return entry.Preview;
        }

        /// <summary>Drop these from the cache so they get read again (we just downloaded a new picture).</summary>
        public void Reload(IEnumerable<string> packPaths)
        {
            lock (sync)
            {
                foreach (string packPath in packPaths)
                {
                    Entry entry;
                    if (cache.TryGetValue(packPath, out entry))
                    {
                        cache.Remove(packPath);
                        entry.Dispose();
                    }
                }
            }
        }

        public void Clear()
        {
            lock (sync)
            {
                foreach (Entry entry in cache.Values)
                {
                    entry.Dispose();
                }

                cache.Clear();
            }
        }

        public void Dispose()
        {
            Clear();
        }

        private Entry Get(string packPath)
        {
            Entry entry;
            lock (sync)
            {
                if (cache.TryGetValue(packPath, out entry))
                {
                    return entry;
                }

                entry = new Entry();
                cache[packPath] = entry;
            }

            Task.Run(() => Load(packPath, entry));
            return entry;
        }

        private void Load(string packPath, Entry entry)
        {
            loading.Wait();
            try
            {
                string imagePath = ImagePath(packPath);
                if (imagePath == null && FallbackPath != null)
                {
                    imagePath = FallbackPath(packPath);
                    if (imagePath != null && !File.Exists(imagePath))
                    {
                        imagePath = null;
                    }
                }

                if (imagePath == null)
                {
                    return;
                }

                // Image.FromFile keeps the file locked until the image is disposed, so go through a MemoryStream.
                using (var stream = new MemoryStream(File.ReadAllBytes(imagePath)))
                using (Image original = Image.FromStream(stream))
                {
                    entry.Thumbnail = Scale(original, ThumbnailSize, true);
                    entry.Preview = Scale(original, PreviewSize, false);
                }
            }
            catch (Exception)
            {
                // Broken image, whatever, the placeholder will do.
            }
            finally
            {
                loading.Release();
            }

            Action<string> handler = Loaded;
            if (handler != null && (entry.Thumbnail != null))
            {
                handler(packPath);
            }
        }

        /// <summary>Fit an image in a square. With crop it fills the square instead (centre crop, no bars).</summary>
        private static Image Scale(Image original, int size, bool crop)
        {
            float ratio = crop
                ? Math.Max((float)size / original.Width, (float)size / original.Height)
                : Math.Min((float)size / original.Width, (float)size / original.Height);

            int width = Math.Max(1, (int)(original.Width * ratio));
            int height = Math.Max(1, (int)(original.Height * ratio));
            int targetWidth = crop ? size : width;
            int targetHeight = crop ? size : height;

            var result = new Bitmap(targetWidth, targetHeight, PixelFormat.Format32bppPArgb);
            using (Graphics g = Graphics.FromImage(result))
            {
                g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                g.CompositingQuality = CompositingQuality.HighQuality;
                g.DrawImage(original, (targetWidth - width) / 2, (targetHeight - height) / 2, width, height);
            }

            return result;
        }

        /// <summary>Draws the mod picture, or a tile with the first letter when there isn't one.</summary>
        public static void Draw(Graphics g, Image image, Rectangle bounds, string name, Palette palette, float radius)
        {
            using (GraphicsPath path = Theme.RoundedRect(bounds, radius))
            {
                if (image != null)
                {
                    GraphicsState state = g.Save();
                    g.SetClip(path);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.DrawImage(image, bounds);
                    g.Restore(state);
                    return;
                }

                Color tile = Theme.Mix(palette.SurfaceAlt, palette.Accent, 0.12f);
                using (var brush = new SolidBrush(tile))
                {
                    g.FillPath(brush, path);
                }

                char initial = name.FirstOrDefault(char.IsLetter);
                string text = initial == default(char) ? "#" : char.ToUpperInvariant(initial).ToString();
                using (var font = new Font("Segoe UI", Math.Max(8f, bounds.Height * 0.32f), FontStyle.Bold, GraphicsUnit.Pixel))
                using (var brush = new SolidBrush(palette.SubText))
                using (var format = new StringFormat { Alignment = StringAlignment.Center, LineAlignment = StringAlignment.Center })
                {
                    g.DrawString(text, font, brush, bounds, format);
                }
            }
        }

        private sealed class Entry : IDisposable
        {
            public volatile Image Thumbnail;
            public volatile Image Preview;

            public void Dispose()
            {
                if (Thumbnail != null) Thumbnail.Dispose();
                if (Preview != null) Preview.Dispose();
            }
        }
    }
}
