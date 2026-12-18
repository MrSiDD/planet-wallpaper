// Planet Wallpaper for Windows. The Mac version is ../switcher.swift; keep their behaviour the same.
// Built with the C# compiler that ships in Windows, so this has to stay C# 5.
using System;
using System.Collections.Generic;
using System.Diagnostics;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Drawing.Imaging;
using System.Drawing.Text;
using System.Globalization;
using System.IO;
using System.IO.Compression;
using System.Linq;
using System.Net;
using System.Runtime.InteropServices;
using System.Security;
using System.Security.Cryptography;
using System.Security.Principal;
using System.Text;
using System.Text.RegularExpressions;
using System.Threading;
using System.Web.Script.Serialization;
using System.Windows.Forms;
using Microsoft.Win32;

class State
{
    public string current = "";
    public List<string> remaining = new List<string>();
    public string changed = "";
    public string fetched = "";
    public List<string> seen = null;
    public string mode = null;
    public List<string> other = new List<string>();
}

class Deep
{
    public readonly string Id, Url, Name, Credit;
    public readonly double Trim; // share cut off each side first, where a mosaic has ragged edges
    public Deep(string id, string url, string name, string credit, double trim) { Id = id; Url = url; Name = name; Credit = credit; Trim = trim; }
}

class Previous
{
    public string wallpaper = "", style = "", tile = "", background = "", copy = "";
}

static class Planet
{
    static readonly string AppVersion = "dev"; // build.ps1 puts the release number here

    const string ProgramName = "Planet Wallpaper Switcher.exe";
    const string Asset = "Planet-Wallpaper-Windows.zip";

    // Updates must be signed with the maintainer's release key (sign-release.sh). This is its public half.
    const string ReleaseKey = "1V8PakZZJnnrM9scH+5U6P33HRM/Tw/AQNB/YodeFcbiyjjbSKRldiEMoSU0eDWOl+sF71tGwHFe3+yuVrbjWwE0oZQbSlPxVgai9WUpQy8sW/TOQtVXPhgllUgyKUwRbZPXsJjk7GuMBccTgK+Jwi0GJSMOdlIAHRWZVCGGZN6TDEMBrDrsTcSC+Heu5NZLVyQ++2PPIQvrfyllfeTif0GVeEQuFqRh1aYhfBllSQf3kONVbPVitQqpI7zLsxWWYujTjSVOvM/R946Cf7TTr5HK9Fe2GtI+xlrfxNT06CM0O8kKIUktw+PdQsfrrrelDEQErGYnP7KrdbdgND5y0ylVGWYGndDheYoTRGA/io/t1CdKj/j5sehtfwaXlHcIkXdYLksy2pKJYGjyaCHx55bnCVM1NZK3bomeNSiu24rDSlNhh6iDher+IAf/uBfn9YqIinPY/DbOYQX2NmiVnQ3lpKplY8eT7q3n9u8S7og06n+r3hD1Kp8gjedFGqkJ";
    const string ReleaseKeyTest = "aj2jCWgQEsC6t8oJ7wplpPnft/IqFSZH2LmEXrwTlOKlAKuKBi4UDd1np9V73nqXxJXLX2YPRJOFKhE6Herkq/WjBLvy5Wzay9lIkxqdJqF/vpMbIVZZh9odmjCqEyOEAtKWYR+BV9gF5IcfR0VwfrlLJbBrFPwKWrj15xpY0D8EO/H9sFRu39iASjanly10Bo0ENWMir0/x+Dwjj9ZC4DsYBsJBSfQNSTXimS5eJ3K1FbL+chPFpFzLhLVfTm8eCTx6tioOH4p7OblROWGDG8eQJNt6JIB0RGgaRKef6E64wvKI+WdpVfwZfaxKZM4tYTlygQZohvfY6U7xc8VUd83K4XKrrrjG6r7ySel0JOw14HHI+HPrjs/lgIRKN47LunUE+tGYdIQbv0YeW8jVFZ8p3+3H+N3h31yk1c2iToGDAf2q0RoGSzAQrphcJo593bhbnAvMnhzl6qjdkIf/Fa5lG2yGR60/GiTa2WNbzDMBUPyRsv+UJA9e0lfpwU+2"; // signature over "planet-wallpaper selftest"

    static readonly string[] Worlds = { "Sun", "Mercury", "Venus", "Earth", "Moon", "Mars", "Jupiter", "Saturn", "Uranus", "Neptune", "Pluto", "Titan" };
    static readonly Dictionary<string, string> Photos = new Dictionary<string, string> {
        { "Sun", "PIA26681" }, { "Mercury", "PIA15162" }, { "Venus", "PIA23791" }, { "Earth", "PIA18033" },
        { "Moon", "PIA00405" }, { "Mars", "PIA00407" }, { "Jupiter", "PIA02873" }, { "Saturn", "PIA11141" },
        { "Uranus", "PIA18182" }, { "Neptune", "PIA01492" }, { "Pluto", "PIA19952" }, { "Titan", "PIA06230" } };
    static readonly string[] Banned = { "artist", "concept", "illustration", "rendering", "simulat", "animation", "map", "diagram", "annotat", "graphic", "montage", "compar", "collage", "poster", "transit", "eclipse", "false", "infrared", "ultraviolet", "radar", "topograph", "projection", "model", "globe of", "rover", "spacecraft", "launch", "team", "engineer", "crater", "surface", "close-up", "detail" };

    // Hand-picked Hubble, Webb and Roman pictures, downloaded on this computer. Keep in step with ../switcher.swift.
    static readonly Deep[] DeepSpace = {
        new Deep("heic0406a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic0406a.jpg", "Hubble Ultra Deep Field · Hubble", "NASA, ESA, S. Beckwith (STScI) and the HUDF Team", 0),
        new Deep("heic0506a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic0506a.jpg", "Whirlpool Galaxy · Hubble", "NASA, ESA, S. Beckwith (STScI), The Hubble Heritage Team (STScI/AURA)", 0),
        new Deep("heic0601a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic0601a.jpg", "Orion Nebula · Hubble", "NASA, ESA, M. Robberto (STScI/ESA), Hubble Orion Treasury Project Team", 0),
        new Deep("heic0602a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic0602a.jpg", "Pinwheel Galaxy · Hubble", "European Space Agency & NASA", 0),
        new Deep("heic0707a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic0707a.jpg", "Carina Nebula · Hubble", "NASA, ESA, N. Smith (UC Berkeley), The Hubble Heritage Team (STScI/AURA)", 0),
        new Deep("heic0910h", "https://cdn.esahubble.org/archives/images/publicationjpg/heic0910h.jpg", "Butterfly Nebula · Hubble", "NASA, ESA and the Hubble SM4 ERO Team", 0),
        new Deep("heic1302a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic1302a.jpg", "Messier 106 · Hubble", "NASA, ESA, the Hubble Heritage Team (STScI/AURA), R. Gendler; acknowledgment: J. GaBany", 0),
        new Deep("heic1501a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic1501a.jpg", "Pillars of Creation · Hubble", "NASA, ESA/Hubble and the Hubble Heritage Team", 0),
        new Deep("heic1509a", "https://cdn.esahubble.org/archives/images/publicationjpg/heic1509a.jpg", "Westerlund 2 · Hubble", "NASA, ESA, the Hubble Heritage Team (STScI/AURA), A. Nota (ESA/STScI), Westerlund 2 Science Team", 0),
        new Deep("opo0328a", "https://cdn.esahubble.org/archives/images/publicationjpg/opo0328a.jpg", "Sombrero Galaxy · Hubble", "NASA/ESA and The Hubble Heritage Team (STScI/AURA)", 0),
        new Deep("weic2205a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2205a.jpg", "Cosmic Cliffs · Webb", "NASA, ESA, CSA, STScI", 0),
        new Deep("weic2207b", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2207b.jpg", "Southern Ring Nebula · Webb", "NASA, ESA, CSA, STScI, Webb ERO Production Team", 0),
        new Deep("weic2208a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2208a.jpg", "Stephan's Quintet · Webb", "NASA, ESA, CSA, STScI", 0),
        new Deep("weic2209a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2209a.jpg", "SMACS 0723 · Webb", "NASA, ESA, CSA, STScI", 0),
        new Deep("weic2211a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2211a.jpg", "Cartwheel Galaxy · Webb", "NASA, ESA, CSA, STScI", 0),
        new Deep("weic2212a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2212a.jpg", "Tarantula Nebula · Webb", "NASA, ESA, CSA, STScI", 0),
        new Deep("weic2316a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2316a.jpg", "Rho Ophiuchi · Webb", "NASA, ESA, CSA, STScI, K. Pontoppidan (STScI), A. Pagan (STScI)", 0),
        new Deep("weic2330a", "https://cdn.esawebb.org/archives/images/publicationjpg/weic2330a.jpg", "Cassiopeia A · Webb", "NASA, ESA, CSA, STScI, D. Milisavljevic, T. Temim, I. De Looze", 0),
        new Deep("roman-carina", "https://stsci-opo.org/STScI-01M8XXBV6589HK6PDE6W0Q163B.jpg", "Carina Nebula · Roman", "NASA, STScI, Caltech/IPAC", 0.09),
        new Deep("roman-orion", "https://stsci-opo.org/STScI-01M8YFKNC2ZEW1SD0AXWSVYMD4.jpg", "Orion Nebula · Roman", "NASA, STScI, Caltech/IPAC", 0),
        new Deep("roman-fornax", "https://stsci-opo.org/STScI-01M8Y2ZAZZD6E7TYB794ZE8H14.jpg", "Fornax A · Roman", "NASA, STScI, Caltech/IPAC", 0.16),
        new Deep("roman-abell", "https://stsci-opo.org/STScI-01M8YEMK659BN4196TCBV7WECY.jpg", "Abell 3128 · Roman", "NASA, Caltech/IPAC, STScI", 0.16),
    };

    static readonly TimeSpan Interval = TimeSpan.FromHours(2);
    static readonly Random Rng = new Random();

    static readonly bool OnWindows = Environment.OSVersion.Platform == PlatformID.Win32NT;

    static string Env(string name)
    {
        var v = Environment.GetEnvironmentVariable(name);
        return string.IsNullOrEmpty(v) ? null : v;
    }

    static readonly string ExePath = System.Reflection.Assembly.GetExecutingAssembly().Location;
    static readonly string ExeDir = Path.GetDirectoryName(ExePath);
    static readonly string AppDir = Env("PLANET_DIR")
        ?? Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.LocalApplicationData), "PlanetWallpaper");
    static readonly bool NoAgent = Env("PLANET_NO_AGENT") != null;
    static readonly string TaskName = "Planet Wallpaper (" + Environment.UserName + ")";
    // The folder the program works in. Everything below is relative to it.
    static string Home = ExeDir;
    static string Images { get { return Path.Combine(Home, "images"); } }
    static string DeepImages { get { return Path.Combine(Home, "deep"); } }
    static string StateFile { get { return Path.Combine(Home, "state.json"); } }

    static void Say(string s)
    {
        var line = DateTime.Now.ToString("yyyy-MM-dd HH:mm:ss") + ": " + s;
        Console.WriteLine(line);
        try
        {
            var log = Path.Combine(Home, "log.txt");
            if (!Directory.Exists(Images)) return;
            if (File.Exists(log) && new FileInfo(log).Length > 1000000) File.Delete(log);
            File.AppendAllText(log, line + Environment.NewLine);
        }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // ---- Drawing ----

    // Wallpapers are drawn at the main screen's pixel size (PLANET_SIZE=1920x1080 overrides it).
    static Size ScreenSize()
    {
        var wanted = (Env("PLANET_SIZE") ?? "").Split('x');
        int w, h;
        if (wanted.Length == 2 && int.TryParse(wanted[0], out w) && int.TryParse(wanted[1], out h) && w > 0 && h > 0) return new Size(w, h);
        var screen = Screen.PrimaryScreen;
        return screen != null ? screen.Bounds.Size : new Size(2560, 1440);
    }

    static Bitmap Load(byte[] data)
    {
        try
        {
            using (var stream = new MemoryStream(data))
            {
                // look at the size first: a small file can claim to be an enormous picture
                using (var header = Image.FromStream(stream, false, false))
                    if ((long)header.Width * header.Height > 200000000) return null;
                stream.Position = 0;
                using (var image = Image.FromStream(stream, true)) // true: honour the photo's colour profile
                    return Resize(image, image.Width, image.Height);
            }
        }
        catch (ArgumentException) { return null; }
        catch (OutOfMemoryException) { return null; } // GDI+ reports unreadable pictures this way
        catch (ExternalException) { return null; }
    }

    static Bitmap Resize(Image image, int w, int h)
    {
        var result = new Bitmap(w, h, PixelFormat.Format32bppArgb);
        using (var g = Graphics.FromImage(result))
        using (var edges = new ImageAttributes())
        {
            edges.SetWrapMode(WrapMode.TileFlipXY); // no faint border around the scaled picture
            g.Clear(Color.Black);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            g.DrawImage(image, new Rectangle(0, 0, w, h), 0, 0, image.Width, image.Height, GraphicsUnit.Pixel, edges);
        }
        return result;
    }

    // The pixels as bytes, four per pixel (blue, green, red, alpha), top row first.
    static byte[] Pixels(Bitmap b, Action<byte[]> change)
    {
        var data = b.LockBits(new Rectangle(0, 0, b.Width, b.Height), ImageLockMode.ReadWrite, PixelFormat.Format32bppArgb);
        var p = new byte[b.Width * b.Height * 4];
        Marshal.Copy(data.Scan0, p, 0, p.Length);
        if (change != null) { change(p); Marshal.Copy(p, 0, data.Scan0, p.Length); }
        b.UnlockBits(data);
        return p;
    }

    static int Max(byte[] p, int i) { return Math.Max(p[i], Math.Max(p[i + 1], p[i + 2])); }

    static byte[] Compose(string name, Bitmap input, bool crop, Size screen)
    {
        int W = screen.Width, H = screen.Height;
        double unit = Math.Min(H / 1664.0, W / 2560.0); // layout was designed at 2560 x 1664
        int inW = crop && name == "Venus" ? (int)(input.Width * 0.47) : input.Width;
        double k = Math.Min(1.0, 3000.0 / Math.Max(inW, input.Height));
        int w = (int)(inW * k), h = (int)(input.Height * k);
        using (var part = input.Clone(new Rectangle(0, 0, inW, input.Height), PixelFormat.Format32bppArgb))
        using (var c = Resize(part, w, h))
        {
            int x0 = w, x1 = 0, y0 = h, y1 = 0;
            Pixels(c, p =>
            {
                for (int y = 0; y < h; y++)
                    for (int x = 0; x < w; x++)
                    {
                        int i = (y * w + x) * 4;
                        int m = Max(p, i);
                        if (name == "Sun") // fade the corona out in a circle: no square edges, no printed timestamp
                        {
                            double dx = x - w / 2.0, dy = y - h / 2.0;
                            double f = Math.Max(0, Math.Min(1, (0.46 - Math.Sqrt(dx * dx + dy * dy) / w) / 0.06));
                            for (int j = 0; j < 3; j++) p[i + j] = (byte)(p[i + j] * f);
                        }
                        if (Max(p, i) < (crop ? 8 : 18)) { p[i] = 0; p[i + 1] = 0; p[i + 2] = 0; }
                        else if (m > (name == "Titan" ? 8 : 22)) { x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                    }
            });
            if (x1 <= x0 || y1 <= y0) return null;
            using (var body = c.Clone(new Rectangle(x0, y0, x1 - x0 + 1, y1 - y0 + 1), PixelFormat.Format32bppArgb))
            using (var o = new Bitmap(W, H, PixelFormat.Format24bppRgb))
            {
                double s = Math.Min(1650 * unit / body.Width, 1180 * unit / body.Height);
                double dw = body.Width * s, dh = body.Height * s;
                using (var g = Graphics.FromImage(o))
                using (var edges = new ImageAttributes())
                {
                    edges.SetWrapMode(WrapMode.TileFlipXY);
                    g.Clear(Color.Black);
                    g.InterpolationMode = InterpolationMode.HighQualityBicubic;
                    g.PixelOffsetMode = PixelOffsetMode.HighQuality;
                    var at = new Rectangle((int)Math.Round(W * 0.62 - dw / 2), (int)Math.Round(H / 2.0 - dh / 2), (int)Math.Round(dw), (int)Math.Round(dh));
                    g.SetClip(at); // an enlarged picture must not tile past its own edges
                    g.DrawImage(body, at, 0, 0, body.Width, body.Height, GraphicsUnit.Pixel, edges);
                    g.ResetClip();
                    Label(g, name.ToUpperInvariant(), unit, W, H);
                }
                return Jpeg(o);
            }
        }
    }

    // Always covers the whole screen; what does not fit is cut off evenly on both sides.
    static byte[] ComposeDeep(Deep d, Bitmap input, Size screen)
    {
        int W = screen.Width, H = screen.Height;
        double unit = Math.Min(H / 1664.0, W / 2560.0);
        var part = new Rectangle((int)(input.Width * d.Trim), (int)(input.Height * d.Trim),
            (int)(input.Width * (1 - 2 * d.Trim)), (int)(input.Height * (1 - 2 * d.Trim)));
        double s = Math.Max((double)W / part.Width, (double)H / part.Height);
        int dw = (int)Math.Ceiling(part.Width * s), dh = (int)Math.Ceiling(part.Height * s);
        using (var o = new Bitmap(W, H, PixelFormat.Format24bppRgb))
        using (var g = Graphics.FromImage(o))
        using (var edges = new ImageAttributes())
        {
            edges.SetWrapMode(WrapMode.TileFlipXY);
            g.Clear(Color.Black);
            g.InterpolationMode = InterpolationMode.HighQualityBicubic;
            g.PixelOffsetMode = PixelOffsetMode.HighQuality;
            var at = new Rectangle((W - dw) / 2, (H - dh) / 2, dw, dh);
            g.SetClip(at);
            g.DrawImage(input, at, part.X, part.Y, part.Width, part.Height, GraphicsUnit.Pixel, edges);
            g.ResetClip();
            Line(g, d.Name.ToUpperInvariant(), 30, 204, 8, unit, W, H, 195, true);
            Line(g, d.Credit, 18, 153, 1, unit, W, H, 160, true);
            return Jpeg(o);
        }
    }

    // Downloads and draws whatever is not there yet. A picture that fails is tried again another day.
    static void DownloadDeep(Action<string> progress)
    {
        Directory.CreateDirectory(DeepImages);
        var screen = ScreenSize();
        var missing = DeepSpace.Where(d => !File.Exists(Path.Combine(DeepImages, d.Id + ".jpg"))).ToList();
        for (int i = 0; i < missing.Count; i++)
        {
            var d = missing[i];
            progress("Downloading " + d.Name + " (" + (i + 1) + " of " + missing.Count + ")");
            try
            {
                byte[] result = null;
                var data = Get(d.Url);
                if (data != null)
                    using (var photo = Load(data))
                        if (photo != null) result = ComposeDeep(d, photo, screen);
                if (result == null) progress("Could not get " + d.Name + ".");
                else WriteAtomically(Path.Combine(DeepImages, d.Id + ".jpg"), result);
            }
            catch (Exception e) { progress("Could not get " + d.Name + ": " + e.Message); }
        }
    }

    static List<string> DeepReady()
    {
        return DeepSpace.Select(d => d.Id).Where(id => File.Exists(Path.Combine(DeepImages, id + ".jpg"))).ToList();
    }

    // Widely spaced name in the bottom right corner. GDI+ has no letter spacing, so it is drawn letter by letter.
    static void Label(Graphics g, string text, double unit, int W, int H)
    {
        Line(g, text, 34, 153, 10, unit, W, H, 200, false);
    }

    // One right-aligned line, its bottom `up` units above the bottom of the screen.
    static void Line(Graphics g, string text, int points, int alpha, int spacing, double unit, int W, int H, int up, bool shadow)
    {
        float size = (float)Math.Max(1, points * unit), kern = (float)(spacing * unit);
        using (var font = new Font("Segoe UI Light", size, FontStyle.Regular, GraphicsUnit.Pixel))
        using (var brush = new SolidBrush(Color.FromArgb(alpha, 255, 255, 255)))
        using (var dark = new SolidBrush(Color.FromArgb(200, 0, 0, 0)))
        using (var format = (StringFormat)StringFormat.GenericTypographic.Clone())
        {
            g.TextRenderingHint = TextRenderingHint.AntiAlias;
            format.FormatFlags |= StringFormatFlags.MeasureTrailingSpaces;
            var widths = text.Select(ch => g.MeasureString(ch.ToString(), font, PointF.Empty, format).Width + kern).ToArray();
            float x = W - (float)(120 * unit) - widths.Sum();
            float y = H - (float)(up * unit) - font.GetHeight(g);
            float off = (float)Math.Max(1, 2 * unit);
            for (int i = 0; i < text.Length; i++)
            {
                if (shadow) g.DrawString(text[i].ToString(), font, dark, x + off, y + off, format);
                g.DrawString(text[i].ToString(), font, brush, x, y, format);
                x += widths[i];
            }
        }
    }

    static byte[] Jpeg(Bitmap b)
    {
        var codec = ImageCodecInfo.GetImageEncoders().First(c => c.FormatID == ImageFormat.Jpeg.Guid);
        using (var options = new EncoderParameters(1))
        using (var stream = new MemoryStream())
        {
            options.Param[0] = new EncoderParameter(System.Drawing.Imaging.Encoder.Quality, 93L);
            b.Save(stream, codec, options);
            return stream.ToArray();
        }
    }

    // ---- NASA ----

    static byte[] Get(string url)
    {
        try
        {
            if (!url.StartsWith("https://", StringComparison.Ordinal)) return null;
            var request = (HttpWebRequest)WebRequest.Create(Uri.EscapeUriString(url));
            request.UserAgent = "PlanetWallpaper"; // GitHub refuses requests without one
            request.Timeout = 40000;
            request.ReadWriteTimeout = 40000;
            using (var response = (HttpWebResponse)request.GetResponse())
            using (var stream = response.GetResponseStream())
            using (var result = new MemoryStream())
            {
                if (response.StatusCode != HttpStatusCode.OK) return null;
                var part = new byte[81920];
                int read;
                while ((read = stream.Read(part, 0, part.Length)) > 0)
                {
                    result.Write(part, 0, read);
                    if (result.Length > 200 * 1024 * 1024) return null;
                }
                return result.ToArray();
            }
        }
        catch (WebException) { return null; }
        catch (IOException) { return null; }
    }

    // A picture's id from NASA becomes part of an address and a file name, so it may not hold a path.
    static bool SafeId(string id)
    {
        return Regex.IsMatch(id, @"^[A-Za-z0-9 ._~()-]+$") && !id.Contains("..");
    }

    // Is this a whole world on a black sky? A full disc fills about 79% of its bounding box.
    static bool WholeWorld(string name, Bitmap image)
    {
        int w = 400, h = Math.Max(1, 400 * image.Height / image.Width);
        using (var c = Resize(image, w, h))
        {
            var p = Pixels(c, null);
            int x0 = w, x1 = 0, y0 = h, y1 = 0, lit = 0, edge = 0, edgeLit = 0;
            for (int y = 0; y < h; y++)
                for (int x = 0; x < w; x++)
                {
                    bool on = Max(p, (y * w + x) * 4) > 30;
                    if (x < 6 || y < 6 || x >= w - 6 || y >= h - 6) { edge++; if (on) edgeLit++; }
                    if (on) { lit++; x0 = Math.Min(x0, x); x1 = Math.Max(x1, x); y0 = Math.Min(y0, y); y1 = Math.Max(y1, y); }
                }
            if (x1 <= x0 || y1 <= y0 || edgeLit * 100 > edge) return false;
            double bw = x1 - x0 + 1, bh = y1 - y0 + 1, aspect = bw / bh, fill = lit / (bw * bh);
            if (name == "Saturn") return aspect > 1.6 && aspect < 2.8 && fill > 0.25 && fill < 0.65 && bw > 200;
            return aspect > 0.93 && aspect < 1.07 && fill > 0.73 && fill < 0.82 && bw > 160;
        }
    }

    static object Json(byte[] data)
    {
        if (data == null) return null;
        try { return new JavaScriptSerializer { MaxJsonLength = int.MaxValue }.DeserializeObject(Encoding.UTF8.GetString(data)); }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    static object Field(object node, string name)
    {
        var map = node as Dictionary<string, object>;
        object value;
        return map != null && map.TryGetValue(name, out value) ? value : null;
    }

    static List<T> Shuffled<T>(IEnumerable<T> items)
    {
        var list = items.ToList();
        for (int i = list.Count - 1; i > 0; i--)
        {
            int j = Rng.Next(i + 1);
            var t = list[i]; list[i] = list[j]; list[j] = t;
        }
        return list;
    }

    // Looks for one unused NASA photo of this world. Returns its id and the finished wallpaper.
    static Tuple<string, byte[]> FindNew(string name, List<string> seen, Size screen)
    {
        var j = Json(Get("https://images-api.nasa.gov/search?q=" + name + "&media_type=image&page_size=100"));
        var items = Field(Field(j, "collection"), "items") as object[];
        if (items == null) return null;
        int tries = 0;
        foreach (var item in Shuffled(items))
        {
            var data = Field(item, "data") as object[];
            if (data == null || data.Length == 0) continue;
            var id = Field(data[0], "nasa_id") as string;
            var title = Field(data[0], "title") as string;
            if (id == null || title == null || !SafeId(id) || seen.Contains(id)) continue;
            title = title.ToLowerInvariant();
            var words = Regex.Split(title, @"\P{L}+");
            if (!words.Contains(name.ToLowerInvariant()) || Banned.Any(title.Contains)) continue;
            var about = (Field(data[0], "description") as string ?? "").ToLowerInvariant();
            if (new[] { "artist", "illustration", "false color", "false-color", "simulat" }.Any(about.Contains)) continue;
            if (++tries > 25) break;
            var address = "https://images-assets.nasa.gov/image/" + id + "/" + id;
            seen.Add(id);
            var smallData = Get(address + "~medium.jpg") ?? Get(address + "~small.jpg");
            if (smallData == null) continue;
            using (var small = Load(smallData))
                if (small == null || !WholeWorld(name, small)) continue;
            var bigData = Get(address + "~orig.jpg") ?? Get(address + "~large.jpg");
            if (bigData == null) continue;
            using (var big = Load(bigData))
            {
                if (big == null || Math.Max(big.Width, big.Height) < 1400) continue;
                var result = Compose(name, big, false, screen);
                if (result != null) return Tuple.Create(id, result);
            }
        }
        return null;
    }

    // ---- Rotation: a random world every 2 hours, all of them before any repeats. ----

    static void Advance(State s, List<string> all)
    {
        s.remaining = (s.remaining ?? new List<string>()).Where(all.Contains).ToList();
        if (s.remaining.Count == 0)
        {
            s.remaining = Shuffled(all);
            // never the same world twice in a row across two rounds
            int last = s.remaining.Count - 1;
            if (last > 0 && s.remaining[last] == s.current) { s.remaining[last] = s.remaining[0]; s.remaining[0] = s.current; }
        }
        s.current = s.remaining[s.remaining.Count - 1];
        s.remaining.RemoveAt(s.remaining.Count - 1);
    }

    // Each collection keeps its own round: `remaining` is the shown one's, `other` waits for its turn.
    static void SwitchCollection(State s, bool deep)
    {
        var mode = deep ? "deep" : null;
        if (mode == s.mode) return;
        var waiting = s.other ?? new List<string>();
        s.other = s.remaining;
        s.remaining = waiting;
        s.mode = mode;
    }

    static string Stamp(DateTime t) { return t.ToString("o", CultureInfo.InvariantCulture); }

    static DateTime? Time(string s)
    {
        DateTime t;
        return DateTime.TryParse(s, CultureInfo.InvariantCulture, DateTimeStyles.RoundtripKind, out t) ? t : (DateTime?)null;
    }

    static T Read<T>(string path) where T : class
    {
        try { return new JavaScriptSerializer().Deserialize<T>(File.ReadAllText(path)); }
        catch (IOException) { return null; }
        catch (ArgumentException) { return null; }
        catch (InvalidOperationException) { return null; }
    }

    // Written next to the file and swapped in, so a crash never leaves half a file.
    static void WriteAtomically(string path, byte[] data)
    {
        var tmp = path + "." + Process.GetCurrentProcess().Id + ".tmp"; // two runs may write at once
        File.WriteAllBytes(tmp, data);
        if (File.Exists(path)) File.Replace(tmp, path, null);
        else File.Move(tmp, path);
    }

    static void Save(string path, object value)
    {
        WriteAtomically(path, Encoding.UTF8.GetBytes(new JavaScriptSerializer().Serialize(value)));
    }

    // "Saturn.jpg" is the original; "Saturn@<id>.jpg" is a newer photo that takes its place.
    static List<string> ImageFiles()
    {
        if (!Directory.Exists(Images)) return new List<string>();
        return Directory.GetFiles(Images, "*.jpg").Select(Path.GetFileName).ToList();
    }

    static string FileFor(string world)
    {
        return ImageFiles().FirstOrDefault(f => f.StartsWith(world + "@")) ?? world + ".jpg";
    }

    // Keeps two runs from changing the state at the same time.
    static void Locked(Action action)
    {
        using (var mutex = new Mutex(false, "PlanetWallpaperState"))
        {
            try { mutex.WaitOne(); }
            catch (AbandonedMutexException) { } // the other run was killed; the lock is ours now
            try { action(); }
            finally { mutex.ReleaseMutex(); }
        }
    }

    // ---- The desktop ----

    [DllImport("user32.dll")] static extern bool SetProcessDPIAware();
    [DllImport("user32.dll", CharSet = CharSet.Unicode, SetLastError = true)]
    static extern bool SystemParametersInfo(int action, int param, string value, int flags);
    [DllImport("user32.dll")] static extern bool SetSysColors(int count, int[] elements, int[] colors);
    [DllImport("kernel32.dll", CharSet = CharSet.Unicode)] static extern bool DeleteFileW(string path);

    const string DesktopKey = @"Control Panel\Desktop";
    const string ColorsKey = @"Control Panel\Colors";

    static string Setting(string key, string name)
    {
        using (var k = Registry.CurrentUser.OpenSubKey(key))
            return k == null ? "" : k.GetValue(name) as string ?? "";
    }

    static void SetSetting(string key, string name, string value)
    {
        using (var k = Registry.CurrentUser.CreateSubKey(key)) k.SetValue(name, value);
    }

    static bool SetDesktop(string path, string style, string tile, string background)
    {
        SetSetting(DesktopKey, "WallpaperStyle", style);
        SetSetting(DesktopKey, "TileWallpaper", tile);
        var rgb = background.Split(' ');
        int r, g, b;
        if (rgb.Length == 3 && int.TryParse(rgb[0], out r) && int.TryParse(rgb[1], out g) && int.TryParse(rgb[2], out b))
        {
            SetSetting(ColorsKey, "Background", background);
            SetSysColors(1, new[] { 1 }, new[] { r | g << 8 | b << 16 });
        }
        return SystemParametersInfo(0x14 /* set wallpaper */, 0, path, 3 /* save and tell everyone */);
    }

    // Applied on every run, so other virtual desktops and newly plugged-in screens catch up.
    static bool Apply(string path)
    {
        if (string.Equals(Setting(DesktopKey, "Wallpaper"), path, StringComparison.OrdinalIgnoreCase)) return true;
        return SetDesktop(path, "6" /* fit */, "0", "0 0 0");
    }

    // ---- The background run ----

    // mode: null to keep the collection, "deep" or "planets" to switch.
    static int Tick(bool next, bool fetch, string mode = null)
    {
        if (mode == "deep" && DeepReady().Count == 0)
        {
            DownloadDeep(Say);
            if (DeepReady().Count == 0) { Console.Error.WriteLine("no deep space pictures could be downloaded"); return 1; }
        }
        var planets = Worlds.Where(w => File.Exists(Path.Combine(Images, FileFor(w)))).ToList();
        var all = planets;
        if (planets.Count == 0) { Console.Error.WriteLine("no images in " + Images); return 1; }
        State state = null;
        bool failed = false;
        Locked(() =>
        {
            state = Read<State>(StateFile) ?? new State();
            if (mode != null) SwitchCollection(state, mode == "deep");
            bool deep = state.mode == "deep" && DeepReady().Count > 0;
            if (deep) all = DeepReady();
            var changed = Time(state.changed);
            var age = changed == null ? (TimeSpan?)null : DateTime.UtcNow - changed.Value.ToUniversalTime();
            if (next || mode != null || age == null || age >= Interval || age < TimeSpan.Zero || !all.Contains(state.current))
            {
                Advance(state, all);
                state.changed = Stamp(DateTime.UtcNow);
                Say(state.current);
            }
            if (Time(state.fetched) == null) state.fetched = Stamp(DateTime.UtcNow);
            Save(StateFile, state);
            var picture = deep ? Path.Combine(DeepImages, state.current + ".jpg") : Path.Combine(Images, FileFor(state.current));
            if (!NoAgent && !Apply(picture))
            {
                Say("Windows did not accept the wallpaper (error " + Marshal.GetLastWin32Error() + ").");
                failed = true;
            }
        });
        // Once a week, try to replace one world (not the one on screen) with a new photo.
        if (fetch || DateTime.UtcNow - Time(state.fetched).Value.ToUniversalTime() >= TimeSpan.FromDays(7)) Fetch(planets, state);
        if (!next && !fetch && mode == null) { TopUp(); CheckForUpdate(); }
        return failed ? 1 : 0;
    }

    // Once a day, get deep space pictures that are still missing (after an update, or a failed download).
    static void TopUp()
    {
        if (DeepReady().Count == DeepSpace.Length) return;
        var marker = Path.Combine(Home, "last-deep-download");
        if (File.Exists(marker) && DateTime.UtcNow - File.GetLastWriteTimeUtc(marker) < TimeSpan.FromHours(24)) return;
        File.WriteAllText(marker, "");
        DownloadDeep(Say);
    }

    static void Fetch(List<string> all, State before)
    {
        var seen = before.seen ?? Photos.Values.ToList();
        var screen = ScreenSize();
        Tuple<string, byte[]> found = null;
        string world = null;
        foreach (var n in Shuffled(all.Where(w => w != before.current)))
        {
            found = FindNew(n, seen, screen);
            if (found != null) { world = n; break; }
        }
        Locked(() =>
        {
            var state = Read<State>(StateFile) ?? before; // it may have moved on while we were downloading
            if (found != null)
            {
                var old = ImageFiles().Where(f => f.StartsWith(world + "@")).ToList();
                WriteAtomically(Path.Combine(Images, world + "@" + found.Item1 + ".jpg"), found.Item2);
                foreach (var f in old) File.Delete(Path.Combine(Images, f));
                Say("new photo for " + world + ": https://images.nasa.gov/details/" + found.Item1);
                state.fetched = Stamp(DateTime.UtcNow);
            }
            state.seen = seen;
            Save(StateFile, state);
        });
    }

    // ---- Self-update: once a day the background run looks for a newer GitHub release. ----

    static bool Newer(string a, string b)
    {
        Version x, y;
        return Version.TryParse(a, out x) && Version.TryParse(b, out y) && x > y;
    }

    static bool SignedByMaintainer(byte[] data, byte[] signature)
    {
        using (var rsa = RSA.Create())
        {
            rsa.ImportParameters(new RSAParameters { Modulus = Convert.FromBase64String(ReleaseKey), Exponent = new byte[] { 1, 0, 1 } });
            return rsa.VerifyData(data, signature, HashAlgorithmName.SHA256, RSASignaturePadding.Pkcs1);
        }
    }

    static string Output(string program, string arguments)
    {
        var info = new ProcessStartInfo(program, arguments) { UseShellExecute = false, CreateNoWindow = true, RedirectStandardOutput = true };
        using (var p = Process.Start(info))
        {
            var text = p.StandardOutput.ReadToEnd();
            p.WaitForExit();
            return text.Trim();
        }
    }

    static void CheckForUpdate()
    {
        var marker = Path.Combine(Home, "last-update-check");
        if (File.Exists(marker) && DateTime.UtcNow - File.GetLastWriteTimeUtc(marker) < TimeSpan.FromHours(24)) return;
        File.WriteAllText(marker, "");
        try
        {
            var v = SelfUpdate();
            if (v != null) Say("updated to " + v);
        }
        catch (Exception e) { Say(e.Message); }
    }

    // Replaces the program in Home with the one from the latest release. Returns the new version, or null if current.
    static string SelfUpdate()
    {
        if (AppVersion == "dev") return null; // built from source
        var release = Json(Get("https://api.github.com/repos/MrSiDD/planet-wallpaper/releases/latest"));
        var tag = Field(release, "tag_name") as string;
        var assets = Field(release, "assets") as object[];
        if (tag == null || assets == null) throw new Exception("Could not ask GitHub for the latest release.");
        var version = tag.TrimStart('v');
        if (!Newer(version, AppVersion)) return null;
        var asset = assets.FirstOrDefault(a => Field(a, "name") as string == Asset);
        if (asset == null) return null; // the Windows zip is added a little after the release appears
        var signed = assets.FirstOrDefault(a => Field(a, "name") as string == Asset + ".sig");
        var signatureLink = signed == null ? null : Field(signed, "browser_download_url") as string;
        var signature = signatureLink == null ? null : Get(signatureLink);
        if (signature == null) throw new Exception("Version " + version + " is not signed. Not installing it.");
        var link = Field(asset, "browser_download_url") as string;
        var digest = Field(asset, "digest") as string;
        var zip = link == null ? null : Get(link);
        if (zip == null || digest == null) throw new Exception("Could not download version " + version + ".");
        using (var sha = SHA256.Create())
            if (digest != "sha256:" + BitConverter.ToString(sha.ComputeHash(zip)).Replace("-", "").ToLowerInvariant())
                throw new Exception("The download of " + version + " is damaged.");
        if (!SignedByMaintainer(zip, signature)) throw new Exception("Version " + version + " has a wrong signature. Not installing it.");
        var tmp = TempDir("planet-update-");
        var next = Path.Combine(Home, ProgramName + ".new.exe");
        try
        {
            var archive = Path.Combine(tmp, "update.zip");
            File.WriteAllBytes(archive, zip);
            ZipFile.ExtractToDirectory(archive, Path.Combine(tmp, "files"));
            // try the new program next to the old one, and only then swap them
            File.Copy(Path.Combine(tmp, "files", "Planet Wallpaper.exe"), next, true);
            Unblock(next);
            if (Run(next, "--selftest") != 0) throw new Exception("Version " + version + " does not run on this PC.");
            // a signed but older download must not be passed off as a newer one
            if (Output(next, "--version") != version) throw new Exception("The download is not version " + version + ". Not installing it.");
            Swap(next, Path.Combine(Home, ProgramName));
            File.WriteAllText(Path.Combine(Home, "version"), version);
            return version;
        }
        finally
        {
            TryDelete(next);
            Directory.Delete(tmp, true);
        }
    }

    // ---- Install and uninstall ----

    static string TempDir(string prefix)
    {
        var path = Path.Combine(Path.GetTempPath(), prefix + Guid.NewGuid().ToString("N"));
        Directory.CreateDirectory(path);
        return path;
    }

    static void TryDelete(string path)
    {
        try { File.Delete(path); }
        catch (IOException) { }
        catch (UnauthorizedAccessException) { }
    }

    // Removes the "downloaded from the internet" mark.
    static void Unblock(string path) { if (OnWindows) DeleteFileW(path + ":Zone.Identifier"); }

    // A running program cannot be overwritten on Windows, but it can be renamed out of the way.
    static void Swap(string source, string target)
    {
        if (File.Exists(target))
        {
            var old = target + "." + Guid.NewGuid().ToString("N") + ".old";
            File.Move(target, old);
            try { File.Move(source, target); }
            catch { File.Move(old, target); throw; }
        }
        else File.Move(source, target);
        foreach (var f in Directory.GetFiles(Path.GetDirectoryName(target), "*.old")) TryDelete(f);
    }

    static int Run(string program, string arguments)
    {
        var info = new ProcessStartInfo(program, arguments) { UseShellExecute = false, CreateNoWindow = true };
        using (var p = Process.Start(info)) { p.WaitForExit(); return p.ExitCode; }
    }

    static int Schtasks(string arguments)
    {
        return Run(Path.Combine(Environment.SystemDirectory, "schtasks.exe"), arguments);
    }

    static void CopyProgram()
    {
        Directory.CreateDirectory(AppDir);
        var target = Path.Combine(AppDir, ProgramName);
        if (!string.Equals(Path.GetFullPath(ExePath), Path.GetFullPath(target), StringComparison.OrdinalIgnoreCase))
        {
            var next = target + ".new.exe";
            File.Copy(ExePath, next, true);
            Unblock(next); // the user has already approved the download
            Swap(next, target);
        }
        File.WriteAllText(Path.Combine(AppDir, "version"), AppVersion);
    }

    // A task for this user only: at sign-in and every 5 minutes, without admin rights.
    static void Activate()
    {
        var user = SecurityElement.Escape(WindowsIdentity.GetCurrent().User.Value);
        var program = SecurityElement.Escape(Path.Combine(AppDir, ProgramName));
        var xml = "<?xml version=\"1.0\" encoding=\"UTF-16\"?>\r\n"
            + "<Task version=\"1.2\" xmlns=\"http://schemas.microsoft.com/windows/2004/02/mit/task\">"
            + "<Triggers><LogonTrigger><UserId>" + user + "</UserId></LogonTrigger>"
            + "<TimeTrigger><Repetition><Interval>PT5M</Interval></Repetition><StartBoundary>2020-01-01T00:00:00</StartBoundary></TimeTrigger></Triggers>"
            + "<Principals><Principal id=\"Author\"><UserId>" + user + "</UserId><LogonType>InteractiveToken</LogonType><RunLevel>LeastPrivilege</RunLevel></Principal></Principals>"
            + "<Settings><MultipleInstancesPolicy>IgnoreNew</MultipleInstancesPolicy><DisallowStartIfOnBatteries>false</DisallowStartIfOnBatteries>"
            + "<StopIfGoingOnBatteries>false</StopIfGoingOnBatteries><StartWhenAvailable>true</StartWhenAvailable><ExecutionTimeLimit>PT30M</ExecutionTimeLimit></Settings>"
            + "<Actions Context=\"Author\"><Exec><Command>" + program + "</Command><Arguments>--run</Arguments></Exec></Actions></Task>";
        var file = Path.Combine(AppDir, "task.xml");
        File.WriteAllText(file, xml, Encoding.Unicode);
        int result = Schtasks("/Create /F /TN \"" + TaskName + "\" /XML \"" + file + "\"");
        File.Delete(file);
        if (result != 0) throw new Exception("The background task could not be created.");
        Schtasks("/Run /TN \"" + TaskName + "\""); // if this fails, the timer starts it within 5 minutes
    }

    static bool Installed()
    {
        return File.Exists(Path.Combine(AppDir, ProgramName)) && Directory.Exists(Path.Combine(AppDir, "images"))
            && (NoAgent || Schtasks("/Query /TN \"" + TaskName + "\"") == 0);
    }

    static void Install(Action<string> progress)
    {
        Home = AppDir;
        var tmp = TempDir("planets-");
        try
        {
            int i = 0;
            foreach (var p in Photos.OrderBy(p => p.Key))
            {
                progress("Downloading " + p.Key + " from NASA (" + ++i + " of " + Photos.Count + ")");
                var url = "https://images-assets.nasa.gov/image/" + p.Value + "/" + p.Value + "~orig.jpg";
                var data = Get(url) ?? Get(url);
                if (data == null) throw new Exception("Could not download " + p.Key + ". Check your internet connection and open the app again.");
                File.WriteAllBytes(Path.Combine(tmp, p.Key + ".jpg"), data);
            }
            progress("Drawing the wallpapers");
            CopyProgram();
            Build(tmp);
        }
        finally { Directory.Delete(tmp, true); }
        DownloadDeep(progress);
        if (NoAgent) return;
        var backup = Path.Combine(AppDir, "previous-wallpaper.json");
        if (!File.Exists(backup)) // kept from the first install
        {
            var current = Setting(DesktopKey, "Wallpaper");
            var copy = "";
            if (File.Exists(current))
            {
                var extension = Path.GetExtension(current);
                copy = "previous-wallpaper" + (extension == "" || extension == ".json" ? ".jpg" : extension);
                File.Copy(current, Path.Combine(AppDir, copy), true);
            }
            Save(backup, new Previous
            {
                copy = copy,
                wallpaper = current,
                style = Setting(DesktopKey, "WallpaperStyle"),
                tile = Setting(DesktopKey, "TileWallpaper"),
                background = Setting(ColorsKey, "Background")
            });
        }
        Activate();
    }

    // First build from the hand-picked photos in the given folder.
    static void Build(string source)
    {
        var screen = ScreenSize();
        Directory.CreateDirectory(Images);
        foreach (var n in Worlds)
        {
            byte[] result = null;
            using (var photo = Load(File.ReadAllBytes(Path.Combine(source, n + ".jpg"))))
                if (photo != null) result = Compose(n, photo, true, screen);
            if (result == null) throw new Exception("Could not draw the wallpaper for " + n + ".");
            WriteAtomically(Path.Combine(Images, n + ".jpg"), result);
        }
    }

    // An older installation is brought up to this program's version. The pictures and the rotation stay.
    static void UpgradeIfOlder()
    {
        string installed;
        try { installed = File.ReadAllText(Path.Combine(AppDir, "version")).Trim(); }
        catch (IOException) { installed = "dev"; }
        if (!(installed == "dev" || Newer(AppVersion, installed))) return;
        CopyProgram();
        if (!NoAgent) Activate();
    }

    // The picture to put back: "" for a plain colour, null to leave the desktop as it is.
    static string Restorable(Previous old)
    {
        if (old.wallpaper == "") return "";
        var copy = string.IsNullOrEmpty(old.copy) ? null : Path.Combine(AppDir, old.copy);
        if (copy == null || !File.Exists(copy)) return File.Exists(old.wallpaper) ? old.wallpaper : null;
        if (File.Exists(old.wallpaper) && File.ReadAllBytes(old.wallpaper).SequenceEqual(File.ReadAllBytes(copy))) return old.wallpaper;
        // the original changed or is gone: put our copy somewhere that outlives this folder
        var themes = Path.Combine(Environment.GetFolderPath(Environment.SpecialFolder.ApplicationData), @"Microsoft\Windows\Themes");
        Directory.CreateDirectory(themes);
        var kept = Path.Combine(themes, "PlanetWallpaper-" + old.copy);
        File.Copy(copy, kept, true);
        return kept;
    }

    // Set by Uninstall when the folder can only be removed after this program has ended.
    static Action afterExit;

    static void Uninstall()
    {
        // only delete a folder that really is an installation
        bool real = File.Exists(Path.Combine(AppDir, ProgramName));
        if (!NoAgent)
        {
            Schtasks("/End /TN \"" + TaskName + "\"");
            Schtasks("/Delete /F /TN \"" + TaskName + "\"");
            var old = Read<Previous>(Path.Combine(AppDir, "previous-wallpaper.json"));
            var picture = old == null ? null : Restorable(old);
            if (picture != null) SetDesktop(picture, old.style, old.tile, old.background);
        }
        if (!real) return;
        Home = ExeDir;
        if (Path.GetFullPath(ExeDir).TrimEnd('\\').Equals(Path.GetFullPath(AppDir).TrimEnd('\\'), StringComparison.OrdinalIgnoreCase))
        {
            // a program cannot delete its own folder while running, so leave that to a command that waits for us
            afterExit = () =>
            {
                var system = Environment.SystemDirectory; // full paths: never run a look-alike from another folder
                var command = "/d /c \"\"" + Path.Combine(system, "ping.exe") + "\" -n 6 127.0.0.1 >nul & rmdir /s /q \"" + AppDir + "\"\"";
                Process.Start(new ProcessStartInfo(Path.Combine(system, "cmd.exe"), command)
                { UseShellExecute = false, CreateNoWindow = true, WorkingDirectory = system });
            };
            return;
        }
        for (int attempt = 1; ; attempt++)
        {
            try { Directory.Delete(AppDir, true); return; }
            catch (Exception e)
            {
                if (!(e is IOException || e is UnauthorizedAccessException) || attempt == 10) throw;
                Thread.Sleep(500); // the background program may still be closing
            }
        }
    }

    // ---- Windows shown when the program is double-clicked ----

    static Form Dialog(string title, int height, int width = 440)
    {
        return new Form
        {
            Text = title, ClientSize = new Size(width, height), FormBorderStyle = FormBorderStyle.FixedDialog,
            MaximizeBox = false, MinimizeBox = false, StartPosition = FormStartPosition.CenterScreen,
            Font = SystemFonts.MessageBoxFont, AutoScaleMode = AutoScaleMode.None
        };
    }

    // The layout is written for 100% scaling; stretch it to the screen's. Call after adding the controls.
    static void FitScreen(Form f)
    {
        using (var g = f.CreateGraphics()) f.Scale(new SizeF(g.DpiX / 96f, g.DpiY / 96f));
    }

    // Returns the index of the clicked button, or -1 if the window was closed.
    static int Ask(string title, string text, params string[] buttons)
    {
        int answer = -1;
        using (var f = Dialog("Planet Wallpaper", 150, 540))
        {
            var heading = new Label { Text = title, Bounds = new Rectangle(20, 16, 500, 24) };
            heading.Font = new Font(f.Font, FontStyle.Bold);
            f.Controls.Add(heading);
            f.Controls.Add(new Label { Text = text, Bounds = new Rectangle(20, 44, 500, 56) });
            for (int i = 0; i < buttons.Length; i++)
            {
                int index = i;
                var b = new Button { Text = buttons[i], Bounds = new Rectangle(520 - (buttons.Length - i) * 126 + 6, 108, 120, 28) };
                b.Click += (sender, e) => { answer = index; f.Close(); };
                f.Controls.Add(b);
                if (i == 0) f.AcceptButton = b;
            }
            FitScreen(f);
            f.ShowDialog();
        }
        return answer;
    }

    // Runs slow work behind a small window with a progress bar. Returns what went wrong, if anything.
    static Exception WithWindow(Action<Action<string>> work)
    {
        Exception failure = null;
        using (var f = Dialog("Planet Wallpaper", 90))
        {
            var label = new Label { Text = "Starting…", Bounds = new Rectangle(20, 16, 400, 24) };
            f.Controls.Add(label);
            f.Controls.Add(new ProgressBar { Style = ProgressBarStyle.Marquee, Bounds = new Rectangle(20, 48, 400, 20) });
            bool done = false;
            f.FormClosing += (sender, e) => { if (!done) e.Cancel = true; };
            f.Shown += (sender, e) => new Thread(() =>
            {
                try { work(text => f.BeginInvoke((Action)(() => label.Text = text))); }
                catch (Exception x) { failure = x; }
                f.BeginInvoke((Action)(() => { done = true; f.Close(); }));
            }) { IsBackground = true }.Start();
            FitScreen(f);
            f.ShowDialog();
        }
        return failure;
    }

    static void InstallWithWindow()
    {
        var failure = WithWindow(Install);
        if (failure != null) Ask("Installation did not finish", failure.Message, "OK");
        else Ask("Planet Wallpaper is installed", "The first one appears in a few seconds, then a new one every 2 hours. Open this app again to skip ahead or uninstall.", "OK");
    }

    static void RunApp()
    {
        Application.EnableVisualStyles();
        if (!Installed())
        {
            if (Ask("Install Planet Wallpaper?", "A different world as your wallpaper every 2 hours. It downloads about 100 MB of pictures from NASA and ESA and runs quietly in the background.", "Install", "Cancel") == 0)
                InstallWithWindow();
            return;
        }
        try { UpgradeIfOlder(); }
        catch (Exception e) { Ask("Could not update", e.Message, "OK"); }
        string installed;
        try { installed = File.ReadAllText(Path.Combine(AppDir, "version")).Trim(); }
        catch (IOException) { installed = AppVersion; }
        var saved = Read<State>(Path.Combine(AppDir, "state.json"));
        bool deep = saved != null && saved.mode == "deep";
        var program = Path.Combine(AppDir, ProgramName);
        switch (Ask("Planet Wallpaper is running", "Showing " + (deep ? "deep space" : "the solar system") + ", a new picture every 2 hours. Version " + installed + ", updated automatically.",
            "Next Picture", deep ? "Show Solar System" : "Show Deep Space", "Close", "Uninstall"))
        {
            case 0:
                try
                {
                    if (Run(program, "--next") != 0) Ask("Could not change the wallpaper", "See log.txt in " + AppDir, "OK");
                }
                catch (Exception e) { Ask("Could not change the wallpaper", e.Message, "OK"); }
                break;
            case 1:
                var failure = WithWindow(progress =>
                {
                    Home = AppDir;
                    if (!deep) DownloadDeep(progress); // normally there since the installation
                    if (Run(program, deep ? "--planets" : "--deep") != 0) throw new Exception("Check your internet connection and try again.");
                });
                if (failure != null) Ask("Could not switch", failure.Message, "OK");
                break;
            case 3:
                if (Ask("Uninstall Planet Wallpaper?", "This removes the background task and its pictures.", "Uninstall", "Cancel") != 0) break;
                try { Uninstall(); Ask("Removed", "If your old wallpaper is not back, pick one in Settings > Personalization. You can now delete the downloaded app.", "OK"); }
                catch (Exception e) { Ask("Could not uninstall", e.Message, "OK"); }
                break;
        }
    }

    static int SelfTest()
    {
        var all = Worlds.ToList();
        for (int run = 0; run < 2000; run++)
        {
            var s = new State();
            var seen = new List<string>();
            for (int i = 0; i < all.Count * 3; i++) { Advance(s, all); seen.Add(s.current); }
            for (int r = 0; r < 3; r++)
                if (seen.Skip(r * all.Count).Take(all.Count).Distinct().Count() != all.Count) { Console.Error.WriteLine("repeat inside a round"); return 1; }
            for (int i = 1; i < seen.Count; i++)
                if (seen[i] == seen[i - 1]) { Console.Error.WriteLine("same twice in a row"); return 1; }
        }
        var round = new State();
        var shown = new HashSet<string>();
        for (int i = 0; i < 7; i++) { Advance(round, all); shown.Add(round.current); }
        SwitchCollection(round, true);
        Advance(round, DeepSpace.Select(d => d.Id).ToList());
        SwitchCollection(round, false);
        for (int i = 7; i < all.Count; i++) { Advance(round, all); shown.Add(round.current); }
        if (shown.Count != all.Count) { Console.Error.WriteLine("switching collections lost the round"); return 1; }
        if (!SafeId("PIA03606") || !SafeId("carina_nebula") || SafeId("../x") || SafeId("a/b")) { Console.Error.WriteLine("picture ids"); return 1; }
        var test = Encoding.UTF8.GetBytes("planet-wallpaper selftest");
        var signature = Convert.FromBase64String(ReleaseKeyTest);
        if (!SignedByMaintainer(test, signature) || SignedByMaintainer(test.Concat(new byte[] { 0 }).ToArray(), signature))
        { Console.Error.WriteLine("release signature check"); return 1; }
        // a tall white picture must still cover the whole screen
        var screen = ScreenSize();
        using (var white = new Bitmap(100, 300, PixelFormat.Format32bppArgb))
        {
            using (var g = Graphics.FromImage(white)) g.Clear(Color.White);
            using (var stream = new MemoryStream(ComposeDeep(new Deep("t", "", "t", "t", 0), white, screen)))
            using (var drawn = new Bitmap(stream))
                foreach (var p in new[] { new Point(1, 1), new Point(screen.Width - 2, 1), new Point(1, screen.Height - 2), new Point(screen.Width - 2, screen.Height - 2) })
                    if (drawn.GetPixel(p.X, p.Y).R < 230) { Console.Error.WriteLine("deep space picture leaves a bar"); return 1; }
        }
        Console.WriteLine("selftest ok, version " + AppVersion);
        return 0;
    }

    [STAThread]
    static int Main(string[] args)
    {
        ServicePointManager.SecurityProtocol = (SecurityProtocolType)3072; // TLS 1.2
        if (OnWindows) SetProcessDPIAware(); // real pixels, not scaled ones
        var first = args.Length > 0 ? args[0] : "";
        try
        {
            switch (first)
            {
                case "": RunApp(); return 0;
                case "--version": Console.WriteLine(AppVersion); return 0;
                case "--selftest": return SelfTest();
                case "--run": return Tick(false, false);
                case "--next": return Tick(true, false);
                case "--fetch": return Tick(false, true);
                case "--deep": return Tick(false, false, "deep");
                case "--planets": return Tick(false, false, "planets");
                case "--update":
                    var v = SelfUpdate();
                    Say(v != null ? "updated to " + v : "up to date (" + AppVersion + ")");
                    return 0;
                // these three let a release be tested without clicking through the dialogs
                case "--install": Install(Console.WriteLine); return 0;
                case "--upgrade": UpgradeIfOlder(); return 0;
                case "--uninstall": Uninstall(); return 0;
                case "--trial": // writes what the weekly search would accept, without installing it
                    var seenIds = new List<string>();
                    var screen = ScreenSize();
                    foreach (var n in Worlds)
                    {
                        var found = FindNew(n, seenIds, screen);
                        if (found == null) Say(n + ": nothing passed");
                        else { File.WriteAllBytes(Path.Combine(args[1], n + ".jpg"), found.Item2); Say(n + ": " + found.Item1); }
                    }
                    return 0;
                default:
                    Console.Error.WriteLine("unknown option " + first);
                    return 2;
            }
        }
        catch (Exception e)
        {
            Console.Error.WriteLine(e);
            if (first == "--run") Say(e.Message);
            return 1;
        }
        finally
        {
            if (afterExit != null) afterExit();
        }
    }
}
