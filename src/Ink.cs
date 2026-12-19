using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;
using System.Threading;

namespace Pocherk
{
    internal sealed class Shape
    {
        internal readonly List<Point[]> Paths = new List<Point[]>();
        internal readonly bool Stroke;
        internal readonly double Width;
        internal readonly Rect Bounds;
        internal readonly FillRule Rule;

        internal Shape(Geometry geometry, double width, double offset, bool stroke)
        {
            Stroke = stroke;
            Width = width;
            var path = geometry.GetFlattenedPathGeometry(stroke ? .055 : .105, ToleranceType.Absolute);
            Rule = path.FillRule;
            var matrix = path.Transform == null ? Matrix.Identity : path.Transform.Value;
            matrix.Translate(offset, 0);
            var bounds = Rect.Empty;
            foreach (var figure in path.Figures)
            {
                var points = new List<Point> { figure.StartPoint };
                foreach (var segment in figure.Segments)
                {
                    var poly = segment as PolyLineSegment;
                    if (poly != null) points.AddRange(poly.Points);
                    else points.Add(((LineSegment)segment).Point);
                }
                var array = points.ToArray();
                matrix.Transform(array);
                foreach (var p in array) bounds.Union(p);
                Paths.Add(array);
            }
            Bounds = bounds;
        }
    }

    internal struct Mark
    {
        internal Shape Shape;
        internal double Advance;
        internal int Seed;
        internal bool Space, Break;
    }

    internal sealed class Manuscript
    {
        internal readonly Hand Hand;
        internal readonly List<Mark> Marks = new List<Mark>();
        readonly Dictionary<int, Shape> shapes = new Dictionary<int, Shape>();
        readonly Dictionary<int, int> last = new Dictionary<int, int>();
        readonly Random random;
        static readonly GlyphTypeface fallback = SystemFace("Segoe UI");
        static readonly GlyphTypeface symbols = SystemFace("Segoe UI Symbol");
        static readonly GlyphTypeface emoji = SystemFace("Segoe UI Emoji");

        static GlyphTypeface SystemFace(string name)
        {
            GlyphTypeface face;
            new Typeface(name).TryGetGlyphTypeface(out face);
            return face;
        }

        int Next(int code, int count)
        {
            if (count <= 1) return 0;
            int old;
            int n = random.Next(count);
            if (last.TryGetValue(code, out old) && n == old)
                n = (old + 1 + random.Next(count - 1)) % count;
            last[code] = n;
            return n;
        }

        Shape Select(int code, bool first, bool final)
        {
            Shape shape;
            Script.Letter letter;
            if (Hand.Id == "pen" && code <= 65535 && Script.Alphabet.TryGetValue((char)code, out letter))
            {
                int index = Next(code, letter.Forms.Length);
                int key = -code * 10 - index;
                if (!shapes.TryGetValue(key, out shape))
                    shapes[key] = shape = new Shape(letter.Forms[index], letter.Width * 1.39, 0, true);
                return shape;
            }

            var face = Hand.Font;
            ushort id;
            int source = 0;
            if (!face.CharacterToGlyphMap.TryGetValue(code, out id) || id == 0)
            {
                foreach (var other in new[] {fallback, symbols, emoji})
                {
                    source++;
                    if (other != null && other.CharacterToGlyphMap.TryGetValue(code, out id) && id != 0)
                    { face = other; break; }
                    id = 0;
                }
                if (id == 0) { source = 1; face = fallback; id = face.CharacterToGlyphMap['?']; }
            }
            else if (code <= 65535 && Hand.Alternatives.Count != 0)
            {
                string c = ((char)code).ToString();
                ushort[] pool;
                if ((final && Hand.Alternatives.TryGetValue(c + "end", out pool)) ||
                    (first && Hand.Alternatives.TryGetValue(c + "start", out pool)))
                    id = pool[0];
                else if (Hand.Alternatives.TryGetValue(c + "any", out pool))
                {
                    int alt = Next(code, pool.Length + 1);
                    if (alt > 0) id = pool[alt-1];
                }
            }
            int cacheId = source * 65536 + id;
            if (shapes.TryGetValue(cacheId, out shape)) return shape;
            double size = source == 0 ? Hand.Em : 22;
            var outline = face.GetGlyphOutline(id, size, size);
            double advance = face.AdvanceWidths[id] * size;
            double offset = 0;
            if (Hand.Tight && source == 0 && code >= 1024 && code <= 1327)
            {
                // Proportional spacing for Cyrillic in the full-width CJK faces.
                offset = 1.75 - outline.Bounds.Left;
                advance = outline.Bounds.Width + 3.5;
            }
            if (outline.Bounds.IsEmpty && code != '?') return Select('?', false, false);
            shape = new Shape(outline, Math.Max(advance, 1), offset, false);
            if (shapes.Count < 4096) shapes[cacheId] = shape;
            return shape;
        }

        internal Manuscript(Hand hand, string text, int seed, CancellationToken token)
        {
            Hand = hand;
            random = new Random(seed);
            double rhythm = 1;
            bool first = true;
            for (int i = 0; i < text.Length; i++)
            {
                if ((i & 255) == 0) token.ThrowIfCancellationRequested();
                char ch = text[i];
                if (ch == '\r' || ch == '\n' || ch == '\u2028' || ch == '\u2029')
                {
                    if (ch == '\r' && i+1 < text.Length && text[i+1] == '\n') i++;
                    Marks.Add(new Mark { Break = true });
                    first = true;
                    continue;
                }
                if (char.IsWhiteSpace(ch))
                {
                    Marks.Add(new Mark { Space = true, Advance = ch == '\t' ? 40 : 10 });
                    first = true;
                    continue;
                }
                if (ch == '\ufe0f' || ch == '\ufe0e' || ch == '\u200d') continue;
                int code = ch;
                if (char.IsSurrogatePair(text, i)) { code = char.ConvertToUtf32(text, i); i++; }
                bool final = i+1 == text.Length || !char.IsLetter(text, i+1);
                if (first) rhythm = .955 + random.NextDouble() * .09;
                Shape shape = Select(code, first, final);
                double stretch = hand.Linked ? .032 : .065;
                double dx = shape.Width * (rhythm + stretch * (random.NextDouble()*2-1));
                Marks.Add(new Mark { Shape = shape, Advance = dx, Seed = random.Next() });
                first = !char.IsLetter(ch);
            }
        }

        // Rows are ranges in the original sequence. No spaces are removed on wrapping.
        internal List<int> Wrap(double width)
        {
            var rows = new List<int> { 0 };
            int start = 0, afterSpace = -1;
            double x = 0;
            for (int i = 0; i < Marks.Count; i++)
            {
                var m = Marks[i];
                if (m.Break)
                {
                    start = i + 1;
                    rows.Add(start);
                    x = 0;
                    afterSpace = -1;
                    continue;
                }
                double edge = m.Advance;
                if (m.Shape != null && !m.Shape.Stroke)
                    edge = Math.Max(edge, m.Shape.Bounds.Right * 1.1);
                if (x + edge > width && i > start)
                {
                    start = afterSpace > start && !m.Space ? afterSpace : i;
                    rows.Add(start);
                    x = 0;
                    afterSpace = -1;
                    i = start - 1;
                    continue;
                }
                x += m.Advance;
                if (m.Space) afterSpace = i+1;
            }
            rows.Add(Marks.Count);
            return rows;
        }
    }

    internal static class Ink
    {
        internal const double Line = 54;
        static readonly Brush[] Blues = { Paint(32,61,129), Paint(34,64,134), Paint(36,67,137), Paint(31,59,128) };
        static Brush Paint(byte r, byte g, byte b)
        {
            var bsh = new SolidColorBrush(Color.FromRgb(r,g,b));
            bsh.Freeze();
            return bsh;
        }

        static double Wave(double x, int seed)
        {
            return 1.05 * Math.Sin(x*.024 + seed%67) + .58 * Math.Sin(x*.059 + seed%13);
        }

        // A continuous displacement field bends stems, bowls and loops together.
        // Shared endpoints stay fixed so neighbouring pen strokes meet exactly.
        internal static void Row(DrawingContext dc, Manuscript page, int start, int end,
                                 double left, double baseline, Brush overrideBrush)
        {
            double x = 0;
            int seed = start < end ? page.Marks[start].Seed : 0;
            for (int i = start; i < end; i++)
            {
                var m = page.Marks[i];
                var shape = m.Shape;
                if (shape == null) { x += m.Advance; continue; }
                var rand = new Random(m.Seed);
                double sx = m.Advance / shape.Width;
                double sy = .944 + rand.NextDouble()*.112;
                double shear = (rand.NextDouble()-.5) * (page.Hand.Linked ? .085 : .13);
                double u = rand.NextDouble()*6.28, v = rand.NextDouble()*6.28;
                double tilt = (rand.NextDouble()-.5)*.082;
                double weight = 1.45 + rand.NextDouble()*.26;
                double jitter = (rand.NextDouble()-.5)*(page.Hand.Linked ? .6 : 1.36);
                double dy = Wave(x, seed);
                double next = Wave(x+m.Advance, seed);
                var color = overrideBrush ?? Blues[m.Seed % Blues.Length];
                var ink = new StreamGeometry { FillRule = shape.Rule };
                using (var path = ink.Open())
                {
                    foreach (Point[] stroke in shape.Paths)
                    {
                        for (int j = 0; j < stroke.Length; j++)
                        {
                            Point p = stroke[j];
                            double a = p.X, b = p.Y;
                            double X, Y;
                            if (shape.Stroke)
                            {
                                double t = a * 1.39 / shape.Width;
                                double influence = Math.Min(1, Math.Abs(b+3)*.34 + Math.Abs(t*(1-t))*4);
                                X = a*1.39*sx - (b+3)*(.47+shear) +
                                    influence*(.49*Math.Sin(.44*b+u) + .24*Math.Sin(.65*a+v));
                                Y = (b+3)*1.41*sy - 4.23 + dy*(1-t) + next*t +
                                    influence*(.5*Math.Sin(.46*a+v) + .22*Math.Cos(.57*b+u) + jitter);
                            }
                            else
                            {
                                X = a*sx + b*shear + .45*Math.Sin(b*.32+u) + .25*Math.Sin(a*.41+v);
                                Y = b*sy + a*tilt + dy + jitter + .46*Math.Sin(a*.34+v) + .22*Math.Cos(b*.42+u);
                            }
                            var q = new Point(left+x+X, baseline+Y);
                            if (j == 0) path.BeginFigure(q, !shape.Stroke, !shape.Stroke);
                            else path.LineTo(q, true, true);
                        }
                    }
                }
                ink.Freeze();
                if (shape.Stroke)
                {
                    var pen = new Pen(color, weight) { StartLineCap=PenLineCap.Round,
                        EndLineCap=PenLineCap.Round, LineJoin=PenLineJoin.Round };
                    dc.DrawGeometry(null, pen, ink);
                }
                else dc.DrawGeometry(color, null, ink);
                x += m.Advance;
            }
        }
    }
}
