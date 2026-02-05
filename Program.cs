using System;
using System.Collections.Generic;
using System.Drawing;
using System.Drawing.Drawing2D;
using System.Windows.Forms;

namespace winformWowSignal
{
    internal static class Program
    {
        [STAThread]
        static void Main() { Application.Run(new SanctuaryMonitor()); }
    }

    public class Moon
    {
        public string Name; public int Radius; public float Speed; public int Size;
        public Moon(string n, int r, float s, int sz) { Name = n; Radius = r; Speed = s; Size = sz; }
    }

    public class Planet
    {
        public string Name; public int Radius; public float Speed; public int Size; public Color Color;
        public List<Moon> Moons = new List<Moon>();
        public Planet(string n, int r, float s, int sz, Color c)
        { Name = n; Radius = r; Speed = s; Size = sz; Color = c; }
    }

    public class SanctuaryMonitor : Form
    {
        private bool[,] grid;
        private int cellSize = 4;
        private int rows, cols;
        private System.Windows.Forms.Timer timer;
        private string[] wowChars = { "6", "E", "Q", "U", "J", "5" };
        private int[] wowSignal = { 6, 14, 26, 30, 19, 5 };
        private int signalStep = 0;

        // --- NAVIGATION STATE ---
        private float timeStep = 0;
        private float atlasTime = -12.0f;
        private float atlasRotation = 0;
        private float atlasVelocity = 0.0232f;
        private bool flareActive = false;
        private List<Planet> planets = new List<Planet>();
        private List<PointF> asteroids = new List<PointF>();

        public SanctuaryMonitor()
        {
            this.Size = new Size(1920, 1080);
            this.DoubleBuffered = true;
            this.BackColor = Color.Black;
            this.FormBorderStyle = FormBorderStyle.None;
            this.WindowState = FormWindowState.Maximized;

            cols = Screen.PrimaryScreen.Bounds.Width / cellSize;
            rows = Screen.PrimaryScreen.Bounds.Height / cellSize;
            grid = new bool[cols, rows];

            // --- FULL SYSTEM RECOVERY ---
            planets.Add(new Planet("MERCURY", 70, 0.05f, 4, Color.Gray));
            planets.Add(new Planet("VENUS", 100, 0.018f, 7, Color.Gold));
            var earth = new Planet("EARTH", 150, 0.012f, 8, Color.RoyalBlue);
            earth.Moons.Add(new Moon("Luna", 18, 0.08f, 3));
            planets.Add(earth);

            var mars = new Planet("MARS", 225, 0.009f, 6, Color.OrangeRed);
            planets.Add(mars);

            var jupiter = new Planet("JUPITER", 415, 0.005f, 28, Color.SandyBrown);
            jupiter.Moons.Add(new Moon("Europa", 32, 0.10f, 4));
            planets.Add(jupiter);

            planets.Add(new Planet("SATURN", 540, 0.003f, 22, Color.Khaki));
            planets.Add(new Planet("NEPTUNE", 700, 0.001f, 13, Color.CornflowerBlue));

            // ASTEROID BELT
            Random rnd = new Random();
            for (int i = 0; i < 400; i++)
            {
                float angle = (float)(rnd.NextDouble() * Math.PI * 2);
                float dist = rnd.Next(270, 350);
                asteroids.Add(new PointF(angle, dist));
            }

            for (int x = 0; x < cols; x++)
                for (int y = 0; y < rows; y++)
                    grid[x, y] = rnd.Next(100) < 12;

            timer = new System.Windows.Forms.Timer { Interval = 40 };
            timer.Tick += (s, e) => { UpdateLife(); UpdatePhysics(); this.Invalidate(); };
            timer.Start();
        }

        private void UpdatePhysics()
        {
            timeStep += 1.0f;
            atlasRotation += 15.0f;
            flareActive = (Math.Abs(atlasTime) < 1.1f);
            atlasTime += atlasVelocity;
            if (atlasTime > 20) atlasTime = -15.0f;
        }

        protected override void OnPaint(PaintEventArgs e)
        {
            int currentIdx = (signalStep / 10) % 6;
            int intensity = wowSignal[currentIdx];
            float hue = 280 - (intensity * 4.5f);
            Color cellColor = ColorFromHSL(hue, 0.7f, 0.35f + (flareActive ? 0.2f : 0));

            using (SolidBrush brush = new SolidBrush(cellColor))
                for (int x = 0; x < cols; x++)
                    for (int y = 0; y < rows; y++)
                        if (grid[x, y]) e.Graphics.FillRectangle(brush, x * cellSize, y * cellSize, cellSize - 1, cellSize - 1);

            int cx = this.Width / 2; int cy = this.Height / 2;
            e.Graphics.FillEllipse(Brushes.Gold, cx - 25, cy - 25, 50, 50); // SUN

            // ASTEROID BELT
            foreach (var ast in asteroids)
            {
                float axp = cx + (float)Math.Cos(ast.X + (timeStep * 0.0005f)) * ast.Y;
                float ayp = cy + (float)Math.Sin(ast.X + (timeStep * 0.0005f)) * ast.Y;
                e.Graphics.FillRectangle(Brushes.Gray, axp, ayp, 1, 1);
            }

            foreach (var p in planets)
            {
                float px = cx + (float)Math.Cos(timeStep * p.Speed) * p.Radius;
                float py = cy + (float)Math.Sin(timeStep * p.Speed) * p.Radius;
                e.Graphics.FillEllipse(new SolidBrush(p.Color), px - p.Size / 2, py - p.Size / 2, p.Size, p.Size);
                if (p.Name == "JUPITER") e.Graphics.DrawEllipse(new Pen(Color.FromArgb(160, Color.Cyan), 1), px - 65, py - 65, 130, 130);
            }

            // --- THE 8 O'CLOCK HOOK MATH ---
            float ax = cx + (atlasTime * 145);

            // Reversing the Y-acceleration after the 1.36 AU gap pass
            // This forces it UP toward the 8 o'clock lane instead of down to 4 o'clock
            float steeringNudge = (atlasTime > 1.36f) ? (atlasTime - 1.36f) * 85.0f : 0;
            float ay = cy + (float)Math.Pow(atlasTime, 2) * 41.0f - 192 - steeringNudge;

            GraphicsState state = e.Graphics.Save();
            e.Graphics.TranslateTransform(ax, ay);
            e.Graphics.RotateTransform(atlasRotation);
            e.Graphics.FillPolygon(Brushes.White, new PointF[] { new PointF(-18, -3), new PointF(18, -2), new PointF(22, 0), new PointF(18, 2), new PointF(-18, 3), new PointF(-22, 0) });
            if (atlasTime > 1.36f) e.Graphics.DrawEllipse(new Pen(Color.Lime, 2), -26, -26, 52, 52);
            e.Graphics.Restore(state);

            // --- REPAIRED TELEMETRY ---
            using (Font f = new Font("Consolas", 14, FontStyle.Bold))
            {
                e.Graphics.DrawString($"𒁹 𒌋 𒊌 𒋛 𒉡 | SIGNAL: [ {wowChars[currentIdx]} ] | DATA-INT: {intensity}", f, Brushes.Magenta, 40, this.Height - 110);
                string mode = (atlasTime > 1.36f) ? "8 O'CLOCK BANK ACTIVE" : "SOLAR APPROACH";
                e.Graphics.DrawString($"{mode} | TARGET: HUB-NIBIRU INTERCEPT", new Font("Consolas", 11), Brushes.Cyan, 40, this.Height - 80);
                e.Graphics.DrawString($"PERIHELION: 1.36 AU GAP | NEPTUNE EVASION: ENGAGED", new Font("Consolas", 11), Brushes.White, 40, this.Height - 55);
            }
        }

        private Color ColorFromHSL(float h, float s, float l) { float r, g, b; if (s == 0) r = g = b = l; else { float q = l < 0.5f ? l * (1 + s) : l + s - l * s; float p = 2 * l - q; r = HueToRGB(p, q, h / 360 + 1.0f / 3); g = HueToRGB(p, q, h / 360); b = HueToRGB(p, q, h / 360 - 1.0f / 3); } return Color.FromArgb((int)(r * 255), (int)(g * 255), (int)(b * 255)); }
        private float HueToRGB(float p, float q, float t) { if (t < 0) t += 1; if (t > 1) t -= 1; if (t < 1.0f / 6) return p + (q - p) * 6 * t; if (t < 1.0f / 2) return q; if (t < 2.0f / 3) return p + (q - p) * (2.0f / 3 - t) * 6; return p; }
        private int GetNeighbors(int x, int y) { int count = 0; for (int i = -1; i <= 1; i++) for (int j = -1; j <= 1; j++) { if (i == 0 && j == 0) continue; int col = (x + i + cols) % cols; int row = (y + j + rows) % rows; if (grid[col, row]) count++; } return count; }
        private void UpdateLife() { bool[,] nextGen = new bool[cols, rows]; for (int x = 0; x < cols; x++) for (int y = 0; y < rows; y++) { int n = GetNeighbors(x, y); if (grid[x, y]) nextGen[x, y] = (n == 2 || n == 3); else nextGen[x, y] = (n == 3); } grid = nextGen; signalStep++; }
    }
}