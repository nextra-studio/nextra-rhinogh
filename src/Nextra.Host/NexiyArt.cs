using System;
using Eto.Drawing;

namespace Nextra.Host
{
    /// What Nexiy looks like in one frame. Set by StatusDot (and the Grasshopper runner) from the state and the running act.
    class NexiyLook
    {
        public Color Body = NexiyArt.Lime;
        public NexiyFace Face = NexiyFace.Normal;
        public NexiyProp Prop = NexiyProp.None;
        public float Dx, Dy;          // whole figure offset (shake, hop), in art units
        public float Spin;            // degrees, about the figure's centre (a flip in the air)
        public bool Flip;             // facing right instead of left (mirrored)
        public float EyesDx;          // looking sideways
        public float ArmL, ArmR;      // arm lift in art units (0 = down; 12 = raised)
        public float LegL, LegR;      // leg lift (running / walking steps)
        public bool ThinkDots, DotsLit;
        public bool Sparks;           // just connected / done
        public bool Zzz;              // asleep (drawn only when big enough)
        public double Phase;          // 0..1 within the act, for props that move (steam, confetti, tears)
    }

    enum NexiyFace { Normal, Blink, Worried, Asleep, Cry, Eat }
    enum NexiyProp { None, Laptop, Cup, Snack, Confetti, Glasses, Sunglasses, Onigiri }

    /// Nexiy, the Nextra engineer mascot, drawn with Eto shapes from the same geometry as the SVG in
    /// nextra.workspace/src/mascot.tsx (its art units: the figure spans about x 0..72, y 1..74), with the same acts:
    /// typing (laptop), reading (glasses), coffee, snack, party (confetti), crying, sleeping, looking, stretching, jumping.
    /// Plain rectangles and a few strokes, so it scales cleanly from 16 px to 96 px and is the same on Windows and Mac.
    static class NexiyArt
    {
        public static readonly Color Lime = Color.FromArgb(0xa6, 0xe5, 0x53);
        public static readonly Color Amber = Color.FromArgb(0xf0, 0xaa, 0x1e);
        public static readonly Color Red = Color.FromArgb(0xf2, 0x55, 0x5a);
        public static readonly Color Purple = Color.FromArgb(0xa8, 0x68, 0xe8);
        public static readonly Color Orange = Color.FromArgb(0xff, 0x90, 0x28);
        public static readonly Color Blue = Color.FromArgb(0x4d, 0xb6, 0xff);
        static readonly Color Ink = Color.FromArgb(0x1c, 0x2a, 0x22);
        static readonly Color White = Colors.White;

        /// Art-space box drawn into the window: room above the helmet for hops, the thinking dots and confetti; room on the
        /// right for the cup.
        public const float Left = -8, Top = -20, Width = 92, Height = 100;

        /// Window size (pixels) for a figure width of `size` pixels (the figure is 72 art units wide inside a 92-unit box).
        public static Size WindowSize(int size) => new Size((int)Math.Round(size * Width / 72), (int)Math.Round(size * Height / 72));

        public static void Draw(Graphics g, int size, NexiyLook k)
        {
            float s = size / 72f;
            bool detail = size >= 28;     // small triangles, Z, crumbs: only when they are more than a pixel
            g.AntiAlias = true;
            g.SaveTransform();
            g.ScaleTransform(s);
            g.TranslateTransform(-Left + k.Dx, -Top + k.Dy);
            if (k.Spin != 0 || k.Flip)
            {
                g.TranslateTransform(36, 40);
                if (k.Spin != 0) g.RotateTransform(k.Spin);
                if (k.Flip) g.ScaleTransform(-1, 1);
                g.TranslateTransform(-36, -40);
            }

            // helmet (white with a dark outline: outline first, fill on top, like paint-order: stroke)
            Box(g, White, 1.6f, 7.6f, 19, 57, 6);
            Box(g, White, 1.6f, 30, 1, 12, 16.4f);
            Box(g, White, 1.6f, 19.2f, 7, 6.4f, 12); Box(g, White, 1.6f, 15.6f, 10, 3.6f, 9); Box(g, White, 1.6f, 12.6f, 13, 3, 6);
            Box(g, White, 1.6f, 46.4f, 7, 6.4f, 12); Box(g, White, 1.6f, 52.8f, 10, 3.6f, 9); Box(g, White, 1.6f, 56.4f, 13, 3, 6);
            g.FillRectangle(White, 7.6f, 19, 57, 6); g.FillRectangle(White, 30, 1, 12, 18);
            g.FillRectangle(White, 19.2f, 7, 6.4f, 13); g.FillRectangle(White, 15.6f, 10, 3.6f, 10); g.FillRectangle(White, 12.6f, 13, 3, 7);
            g.FillRectangle(White, 46.4f, 7, 6.4f, 13); g.FillRectangle(White, 52.8f, 10, 3.6f, 10); g.FillRectangle(White, 56.4f, 13, 3, 7);

            // body: arms, legs, torso (typing: the hands are on the keyboard instead, drawn with the laptop)
            bool typing = k.Prop == NexiyProp.Laptop;
            // onigiri: both hands shape the rice (Phase < .55), then the right hand holds it up to eat
            bool shaping = k.Prop == NexiyProp.Onigiri && k.Phase < .55, eating = k.Prop == NexiyProp.Onigiri && !shaping;
            if (!typing && !shaping) Box(g, k.Body, 1.2f, 0.4f, 41 - k.ArmL, 9.6f, 9.6f);
            if (!typing && !shaping && !eating) Box(g, k.Body, 1.2f, 62, 41 - k.ArmR, 9.6f, 9.6f);
            Box(g, k.Body, 1.2f, 18, 64 - k.LegL, 9.2f, 10);
            Box(g, k.Body, 1.2f, 45, 64 - k.LegR, 9.2f, 10);
            Box(g, k.Body, 1.2f, 9.6f, 29.5f, 53, 35.4f);

            // face
            switch (k.Face)
            {
                case NexiyFace.Worried:
                    using (var p = RoundPen(Ink, 2.2f)) { g.DrawLine(p, 18.5f, 34.5f, 26, 32); g.DrawLine(p, 45.5f, 32, 53, 34.5f); }
                    g.FillRectangle(Ink, 21, 37.6f, 4.6f, 6.4f); g.FillRectangle(Ink, 46.4f, 37.6f, 4.6f, 6.4f);
                    using (var p = RoundPen(White, 2.4f)) g.DrawPath(p, Curve(24, 55, 32, 51, 40, 51, 48, 55));
                    break;
                case NexiyFace.Cry:
                {
                    // sad, not scary: brows up in the middle, eyes shut in soft arcs, tears running from them, a small wobbly frown
                    using (var p = RoundPen(Ink, 2.2f))
                    {
                        g.DrawLine(p, 18, 33, 26.5f, 31); g.DrawLine(p, 45.5f, 31, 54, 33);
                        g.DrawPath(p, Curve(19.5f, 39, 21.5f, 42.5f, 25.5f, 42.5f, 27.5f, 39));
                        g.DrawPath(p, Curve(44.5f, 39, 46.5f, 42.5f, 50.5f, 42.5f, 52.5f, 39));
                    }
                    var tear = Color.FromArgb(0x7c, 0xc6, 0xff);
                    var tearEdge = Color.FromArgb(0x3a, 0x8f, 0xd6);
                    float run = (float)(k.Phase * 9 % 9);
                    // streams down the cheeks, a drop at the end
                    g.FillRectangle(tear, 22, 43, 2.6f, 4 + run); g.FillRectangle(tear, 47.6f, 43, 2.6f, 4 + (run + 4) % 9);
                    g.FillEllipse(tearEdge, 21.3f, 46 + run, 4, 4.6f); g.FillEllipse(tearEdge, 46.9f, 46 + (run + 4) % 9, 4, 4.6f);
                    using (var p = RoundPen(White, 2.4f)) g.DrawPath(p, Curve(28, 57, 32, 53, 40, 53, 44, 57));
                    break;
                }
                case NexiyFace.Asleep:
                    using (var p = RoundPen(Ink, 2.4f)) { g.DrawLine(p, 20, 42, 26, 42); g.DrawLine(p, 45, 42, 51, 42); }
                    Smile(g, detail);
                    break;
                case NexiyFace.Blink:
                    g.FillRectangle(Ink, 21 + k.EyesDx, 40, 4.6f, 1.6f); g.FillRectangle(Ink, 46.4f + k.EyesDx, 40, 4.6f, 1.6f);
                    Smile(g, detail);
                    break;
                case NexiyFace.Eat:
                    g.FillRectangle(Ink, 21 + k.EyesDx, 36, 4.6f, 9.4f); g.FillRectangle(Ink, 46.4f + k.EyesDx, 36, 4.6f, 9.4f);
                    using (var p = RoundPen(White, 2.4f)) g.DrawPath(p, (k.Phase * 6 % 1) < .5 ? Curve(28, 52, 33, 56, 39, 56, 44, 52) : Curve(29, 53, 33, 54, 39, 54, 43, 53));
                    break;
                default:
                    if (typing)
                    {
                        // looking down at the keys, concentrating: eyes lower and shorter, a small closed smile
                        g.FillRectangle(Ink, 21, 40, 4.6f, 6); g.FillRectangle(Ink, 46.4f, 40, 4.6f, 6);
                        using (var p = RoundPen(White, 2.4f)) g.DrawPath(p, Curve(27, 52.5f, 32, 55, 40, 55, 45, 52.5f));
                        break;
                    }
                    g.FillRectangle(Ink, 21 + k.EyesDx, 36, 4.6f, 9.4f); g.FillRectangle(Ink, 46.4f + k.EyesDx, 36, 4.6f, 9.4f);
                    Smile(g, detail);
                    break;
            }

            // props of the act
            switch (k.Prop)
            {
                case NexiyProp.Laptop:
                {
                    // typing: a keyboard in front, both hands on it tapping in turn (the key under the pressing hand lights up),
                    // and a small screen top right where a line of code is being written, with a blinking cursor
                    var kbd = Color.FromArgb(0x2c, 0x3e, 0x33);
                    var key = Color.FromArgb(0x5d, 0x73, 0x66);
                    Box(g, kbd, 1.2f, 6, 64, 60, 9);                                           // keyboard slab
                    if (detail)
                        for (int row = 0; row < 2; row++)
                            for (int col = 0; col < 9; col++)
                                g.FillRectangle(key, 9 + col * 6.2f + row * 2.4f, 65.6f + row * 3.6f, 4.4f, 2.2f);
                    double beat = k.Phase * 7;                                                   // taps per second
                    float tapL = (float)Math.Max(0, Math.Sin(beat * Math.PI * 2)), tapR = (float)Math.Max(0, -Math.Sin(beat * Math.PI * 2));
                    int colL = (int)(beat * 3.1) % 3, colR = 3 + (int)(beat * 2.3) % 3;         // which key each hand presses
                    if (tapL > .5) g.FillRectangle(Lime, 11 + colL * 6.2f, 65.4f, 5, 2.6f);
                    if (tapR > .5) g.FillRectangle(Lime, 23 + colR * 6.2f, 65.4f, 5, 2.6f);
                    // hands: on the dark keyboard (so they stand out), lifted 4 units between taps, down on the keys at the tap
                    Box(g, k.Body, 1.2f, 12 + colL * 2, 59 + tapL * 4 - 2, 10, 7);
                    Box(g, k.Body, 1.2f, 50 - (5 - colR) * 2, 59 + tapR * 4 - 2, 10, 7);
                    // the screen: three lines of code, the last one growing, a cursor that blinks
                    var scr = Color.FromArgb(0x1d, 0x2a, 0x23);
                    Box(g, scr, 1.2f, 60, -16, 24, 18);
                    double line = k.Phase * 1.2 % 1;                                             // the line being typed
                    g.FillRectangle(Lime, 63, -13, 14, 2.2f);
                    g.FillRectangle(Color.FromArgb(0xd8, 0xe8, 0xdc), 63, -9, 9, 2.2f);
                    float typed = (float)(line * 16);
                    g.FillRectangle(Lime, 63, -5, typed, 2.2f);
                    if ((k.Phase * 2.5 % 1) < .55) g.FillRectangle(White, 63 + typed + .8f, -5.6f, 1.6f, 3.4f);
                    break;
                }
                case NexiyProp.Cup:
                {
                    float lift = (float)Math.Max(0, Math.Sin(k.Phase * Math.PI * 2)) * 8;
                    Box(g, White, 1.4f, 66 - lift, 38 - lift, 11, 13);
                    using (var p = new Pen(Ink, 1.4f)) { g.DrawLine(p, 77 - lift, 41 - lift, 80 - lift, 41 - lift); g.DrawLine(p, 80 - lift, 41 - lift, 80 - lift, 47 - lift); g.DrawLine(p, 80 - lift, 47 - lift, 77 - lift, 47 - lift); }
                    if (detail) using (var p = RoundPen(Color.FromArgb(150, 0x9f, 0xb1, 0xa5), 1.4f)) { float st = (float)(k.Phase * 3 % 1) * 3; g.DrawLine(p, 69 - lift, 34 - lift - st, 70 - lift, 30 - lift - st); g.DrawLine(p, 74 - lift, 34 - lift - st, 75 - lift, 30 - lift - st); }
                    break;
                }
                case NexiyProp.Snack:
                {
                    // a piece of salmon nigiri, lifted to the mouth for each bite (rice, salmon with white stripes, nori band)
                    float up = (float)Math.Max(0, Math.Sin(k.Phase * Math.PI * 2)) * 4;
                    float y0 = 58 - up;
                    g.FillRectangle(White, 25, y0 + 4, 22, 6);                                   // rice
                    using (var p = new Pen(Ink, 1.2f)) g.DrawRectangle(p, 25, y0 + 4, 22, 6);
                    g.FillRectangle(Color.FromArgb(0xff, 0x8a, 0x5b), 24, y0, 24, 5);          // salmon
                    using (var p = new Pen(Ink, 1.2f)) g.DrawRectangle(p, 24, y0, 24, 5);
                    if (detail) using (var p = new Pen(Color.FromArgb(0xff, 0xd8, 0xc4), 1.1f)) { g.DrawLine(p, 29, y0 + 1, 31, y0 + 4); g.DrawLine(p, 36, y0 + 1, 38, y0 + 4); g.DrawLine(p, 43, y0 + 1, 45, y0 + 4); }
                    g.FillRectangle(Color.FromArgb(0x1f, 0x33, 0x27), 34, y0, 4, 10);            // nori
                    break;
                }
                case NexiyProp.Onigiri:
                {
                    var nori = Color.FromArgb(0x1f, 0x33, 0x27);
                    if (shaping)
                    {
                        // three presses: the hands squeeze the rice from both sides; a round blob becomes a triangle, then the
                        // nori band slides on
                        double u = k.Phase / .55;
                        float press = (float)Math.Abs(Math.Sin(u * Math.PI * 3));
                        float tri = (float)Math.Min(1, u / .6);                                  // 0 blob .. 1 triangle
                        float cx = 36, by = 72, half = 13 - press * 2, h = 17 + tri * 3;
                        using (var path = Poly(cx - half, by, cx - half * (1 - tri) * .9f, by - h * (.55f + .45f * tri), cx, by - h, cx + half * (1 - tri) * .9f, by - h * (.55f + .45f * tri), cx + half, by))
                        {
                            g.FillPath(White, path);
                            using (var p = new Pen(Ink, 1.2f) { LineJoin = PenLineJoin.Round }) g.DrawPath(p, path);
                        }
                        if (u > .7) { float slide = (float)Math.Min(1, (u - .7) / .25); g.FillRectangle(nori, cx - 6, by - 9 * slide, 12, 9 * slide); }
                        if (detail && press > .8) { g.FillRectangle(White, cx - half - 6, by - 15, 2, 2); g.FillRectangle(White, cx + half + 4, by - 11, 2, 2); }  // a grain flies
                        Box(g, k.Body, 1.2f, cx - half - 10 + press * 4, by - 14, 10, 10);       // the hands, squeezing
                        Box(g, k.Body, 1.2f, cx + half - press * 4, by - 14, 10, 10);
                    }
                    else
                    {
                        // three bites: lifted to the mouth for each, a bite (in the body's colour) out of the top each time
                        double v = (k.Phase - .55) / .45;
                        int bites = Math.Min(3, (int)(v * 3.3));
                        // held upright beside the mouth, wholly in front of the body; it moves in to the mouth for each bite
                        float inward = (float)Math.Max(0, Math.Sin(v * Math.PI * 6)) * 3;
                        float cx = 48 - inward, by = 64, half = 9.5f, h = 16;          // its top stays below the eye
                        using (var path = Poly(cx - half, by, cx, by - h, cx + half, by))
                        {
                            g.FillPath(White, path);
                            using (var p = new Pen(Ink, 1.2f) { LineJoin = PenLineJoin.Round }) g.DrawPath(p, path);
                        }
                        g.FillRectangle(nori, cx - 5, by - 7, 10, 7);
                        // the bites come out of the edge facing the mouth, one more each time (in the body's colour: the body is behind)
                        for (int b = 0; b < bites; b++)
                        {
                            float bx = cx - half * (0.62f - b * 0.08f), byy = by - h * (0.56f + b * 0.16f);
                            g.FillEllipse(k.Body, bx - 3.2f, byy - 3.2f, 6.4f, 6.4f);
                        }
                        Box(g, k.Body, 1.2f, cx - 1, by - 2, 9.6f, 8);                            // the hand holding it
                    }
                    break;
                }
                case NexiyProp.Glasses:
                    using (var p = new Pen(Ink, 2)) { g.DrawEllipse(p, 16.8f, 34, 13, 13); g.DrawEllipse(p, 42.2f, 34, 13, 13); g.DrawLine(p, 29.8f, 40.5f, 42.2f, 40.5f); }
                    break;
                case NexiyProp.Sunglasses:
                    g.FillRectangle(Ink, 15, 35, 17, 10); g.FillRectangle(Ink, 40, 35, 17, 10); g.FillRectangle(Ink, 31, 37, 10, 2.4f);
                    if (detail) g.FillRectangle(Color.FromArgb(180, 255, 255, 255), 18, 37, 5, 2);
                    break;
                case NexiyProp.Confetti:
                {
                    var cols = new[] { Orange, Blue, Purple, Red, Lime, Color.FromArgb(0xff, 0xd2, 0x3f) };
                    var at = new[] { (-6f, 4f), (76f, 8f), (-2f, -12f), (72f, -14f), (36f, -18f), (10f, -6f) };
                    for (int i = 0; i < 6; i++)
                    {
                        float t = (float)((k.Phase * 2 + i * .17) % 1);
                        g.SaveTransform();
                        g.TranslateTransform(at[i].Item1 + 2, at[i].Item2 + 8 - t * 18);
                        g.RotateTransform(t * 220);
                        g.FillRectangle(cols[i], -2, -2, 4, 4);
                        g.RestoreTransform();
                    }
                    break;
                }
            }

            if (k.Sparks)
                using (var p = new Pen(k.Body, 3.2f)) { g.DrawLine(p, 60, -4, 64, -10); g.DrawLine(p, 66, 4, 72, 0); }
            if (k.ThinkDots && k.DotsLit)
            {
                Box(g, White, 1, 62, -6, 6, 6);
                Box(g, White, 1, 58, 4, 3.6f, 3.6f);
            }
            if (k.Zzz && detail)
            {
                float zt = (float)(k.Phase % 1) * 6;
                using (var p = new Pen(Ink, 2)) { g.DrawLine(p, 64, -2 - zt, 71, -2 - zt); g.DrawLine(p, 71, -2 - zt, 64, 6 - zt); g.DrawLine(p, 64, 6 - zt, 71, 6 - zt); }
            }
            g.RestoreTransform();
        }

        /// one frame as PNG bytes (for the Grasshopper canvas, which draws with System.Drawing)
        public static byte[] Png(int size, NexiyLook k)
        {
            var ws = WindowSize(size);
            using var bmp = new Bitmap(ws.Width, ws.Height, PixelFormat.Format32bppRgba);
            using (var g = new Graphics(bmp)) { g.Clear(Colors.Transparent); Draw(g, size, k); }
            return bmp.ToByteArray(ImageFormat.Png);
        }

        static void Smile(Graphics g, bool detail)
        {
            using (var p = RoundPen(White, 2.4f)) g.DrawPath(p, Curve(15, 49.5f, 29, 54.5f, 43, 54.5f, 57, 49.5f));
            if (!detail) return;
            using (var p = RoundPen(White, 1.6f))
            {
                g.DrawPath(p, Triangle(19, 52.4f, 16, 58.4f, 22.4f, 58.4f));
                g.DrawPath(p, Triangle(53, 52.4f, 49.6f, 58.4f, 56, 58.4f));
            }
        }

        /// Filled rectangle with an outline of width `w` around it (outline under the fill, as in the SVG).
        static void Box(Graphics g, Color fill, float w, float x, float y, float width, float height)
        {
            float h = w / 2;
            g.FillRectangle(Ink, x - h, y - h, width + w, height + w);
            g.FillRectangle(fill, x, y, width, height);
        }

        static void Circle(Graphics g, Color fill, float cx, float cy, float r)
        {
            g.FillEllipse(Ink, cx - r - .6f, cy - r - .6f, 2 * r + 1.2f, 2 * r + 1.2f);
            g.FillEllipse(fill, cx - r, cy - r, 2 * r, 2 * r);
        }

        static Pen RoundPen(Color c, float w) => new Pen(c, w) { LineCap = PenLineCap.Round, LineJoin = PenLineJoin.Round };

        static GraphicsPath Curve(float x0, float y0, float x1, float y1, float x2, float y2, float x3, float y3)
        {
            var path = new GraphicsPath();
            path.AddBezier(new PointF(x0, y0), new PointF(x1, y1), new PointF(x2, y2), new PointF(x3, y3));
            return path;
        }

        /// a wobbly crying mouth
        static GraphicsPath Wave(float x, float y)
        {
            var path = new GraphicsPath();
            for (int i = 0; i < 4; i++) path.AddBezier(new PointF(x + i * 5, y), new PointF(x + i * 5 + 1.6f, y - 3), new PointF(x + i * 5 + 3.4f, y - 3), new PointF(x + i * 5 + 5, y));
            return path;
        }

        static GraphicsPath Poly(params float[] xy)
        {
            var path = new GraphicsPath();
            for (int i = 0; i + 3 < xy.Length; i += 2) path.AddLine(xy[i], xy[i + 1], xy[i + 2], xy[i + 3]);
            path.CloseFigure();
            return path;
        }

        static GraphicsPath Triangle(float x0, float y0, float x1, float y1, float x2, float y2)
        {
            var path = new GraphicsPath();
            path.AddLine(x0, y0, x1, y1);     // AddLine, not AddLines: its signature differs between Eto versions
            path.AddLine(x1, y1, x2, y2);
            path.CloseFigure();
            return path;
        }
    }
}
