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
        internal readonly double Width;
        internal readonly Rect Bounds;
        internal readonly FillRule Rule;

        internal readonly bool Monoline;
        internal Shape(Point[][] trails, double em, double width, double offset)
        {
            Monoline = true;
            Width = width;
            var bounds = Rect.Empty;
            foreach (Point[] trail in trails)
            {
                var points = new Point[trail.Length];
                for (int i=0; i<trail.Length; i++)
                {
                    points[i] = new Point(offset + trail[i].X*em,trail[i].Y*em);
                    bounds.Union(points[i]);
                }
                Paths.Add(points);
            }
            Bounds=bounds;
        }

        internal Shape(Geometry geometry, double width, double offset, bool stroke)
        {
            Monoline = stroke;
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
        internal bool Space, Break, Joined;
        internal Point Exit, Entry, Control1, Control2;
        internal Cursive Form;
        internal char Letter;
        internal double Tall;
        internal double Lead, Right, Rise, RiseEnd, Scale, Height, Lean, Bow, Loop, Tip;
        internal Point PointAt(Point p)
        {
            double x = p.X, y = p.Y;
            double t = Math.Max(-.4,Math.Min(1.4,x / Shape.Width));
            if (Form != null)
            {
                if (y < -10) y=-10+(y+10)*Tall;
                else if (y>0) y*=Tall;
                double v0=-y*.1;
                double bowl=Math.Max(-.65,4*v0*(1-v0));
                double edge=Math.Max(-.3,4*t*(1-t));
                double height=y*Height;
                return new Point(x*Scale - height*Lean + Bow*bowl + Tip*(2*t-1)*(v0-.5),
                    height + Rise+(RiseEnd-Rise)*t + Loop*edge + Bow*(t-.5)*.6);
            }
            double v = -y/14;
            // Independent changes to the waist of a stem, the axis of a bowl
            // and the end of a stroke. Preserve both anchors on joined letters.
            double side = 4*t*(1-t);
            double arch = Math.Max(-.85, Math.Min(1, 4*v*(1-v)));
            double local = Math.Min(1, Math.Abs(side)+Math.Abs(y+4.23)*.31);
            double across = Math.Max(-1.15,Math.Min(1.15,t*2-1));
            double bend = Bow*arch + Tip*across*(v-.5);
            double oval = Loop*Math.Max(-1,side) + Bow*across*.48;
            double lift = Rise + (RiseEnd-Rise)*t;
            return new Point(x*Scale - y*Lean + local*bend,
                y*Height + lift + local*oval);
        }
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
            Point[][] lines;
            if (source == 0 && Hand.Trails.TryGetValue(id,out lines))
                shape = new Shape(lines, size, Math.Max(advance,1), offset);
            else shape = new Shape(outline, Math.Max(advance, 1), offset, false);
            if (shapes.Count < 4096) shapes[cacheId] = shape;
            return shape;
        }

        internal Manuscript(Hand hand, string text, int seed, CancellationToken token)
        {
            Hand = hand;
            random = new Random(seed);
            text = text.Replace('ё','е').Replace('Ё','Е')
                       .Replace("е\u0308","е").Replace("Е\u0308","Е");
            var style = hand.Style;
            double pace=0, slant=0, height=0, drift=0, speed=0, lift=0;
            var previous = new Profile();
            var current = new Profile();
            Mark before = new Mark();
            bool first = true;
            for (int i = 0; i < text.Length; i++)
            {
                token.ThrowIfCancellationRequested();
                char ch = text[i];
                if (ch == '\r' || ch == '\n' || ch == '\u2028' || ch == '\u2029')
                {
                    if (ch == '\r' && i+1 < text.Length && text[i+1] == '\n') i++;
                    Marks.Add(new Mark { Break = true });
                    before = new Mark();
                    drift = lift = speed = 0;
                    first = true;
                    continue;
                }
                if (char.IsWhiteSpace(ch))
                {
                    Marks.Add(new Mark { Space = true, Advance = ch == '\t' ? 40 : style.Space * (1 + .15 * Signed() + pace*.06) });
                    before = new Mark();
                    first = true;
                    continue;
                }
                if (ch == '\ufe0f' || ch == '\ufe0e' || ch == '\u200d') continue;
                int code = ch;
                if (char.IsSurrogatePair(text, i)) { code = char.ConvertToUtf32(text, i); i++; }
                bool final = i+1 == text.Length || !char.IsLetter(text, i+1);
                if (first)
                {
                    pace = pace*.35 + Signed()*.75;
                    slant = slant*.46 + Signed()*.61;
                    height = height*.4 + Signed()*.71;
                }
                speed = speed*.75 + Signed()*.43 - drift*.12;
                drift = Math.Max(-2,Math.Min(2,drift+speed));
                slant = .85*slant + .22*Signed();
                height = .8*height + .28*Signed();
                double amount = style.Motion;
                var choices=Cursive.Choose(style,ch,final ? '\0' : text[i+1],final);
                Cursive form=null;
                if (choices!=null)
                {
                    int pick=Next(ch,choices.Length);
                    form=choices[pick];
                }
                Shape shape = form==null ? Select(code,first,final) : form.Outline;
                double next = drift * amount + .39*amount*Signed();
                var m = new Mark { Shape=shape, Form=form, Letter=ch, Seed=random.Next(),
                    Scale=style.Aspect*(1 + .056*pace + .048*Signed()*amount),
                    Height=1 + amount*(.065*height + .042*Signed() - .02*pace),
                    Lean=style.Lean + amount*(.098*slant + .035*Signed()),
                    Rise=lift, RiseEnd=next,
                    Bow=Signed()*.55*amount, Loop=Signed()*.65*amount, Tip=Signed()*.46*amount };
                if (form!=null)
                {
                    m.Scale*=style.Size;
                    // Short, repeated stems need more lateral breathing room.
                    if (ch=='ш' || ch=='щ' || ch=='т') m.Scale*=1.035;

                    m.Height*=style.Size;
                    m.Tall=style.Long + .055*Signed();
                    if (ch=='б' && i>0 && text[i-1]=='б') m.Tall*=.94;
                    m.Bow*=.84; m.Loop*=.79;
                }
                else
                {
                    m.Scale*=1.02/style.Aspect;
                    m.Lean*=.24;
                }
                lift=next;
                current.Measure(m);
                if (before.Shape != null)
                {
                    double gap = style.Gap + amount*(.59*Signed()-.35*pace);
                    bool pair = form!=null && before.Form!=null && !form.Capital;
                    if (pair)
                    {
                        if (form.In=='l') gap-=.6;
                        if (form.In=='h' && before.Form.Out=='o') gap+=.45;
                        if (ch=='ш' || ch=='щ' || ch=='т') gap+=.32;
                        if (before.Letter=='б' || before.Letter=='о') gap+=.5;
                    }
                    double step = previous.Spacing(current,Math.Max(3.1,gap));
                    double natural = before.Advance-before.Lead;
                    m.Lead = step-natural;
                    if (pair) Cursive.Join(before,ref m,step,style);
                }
                // A flourish must not consume the following space or move the pen backwards.
                m.Advance = Math.Max(1,m.Lead + shape.Width*m.Scale);
                if (final) m.Advance=Math.Max(m.Advance,m.Lead+current.Max-1);
                m.Right = m.Lead + current.Max + 1;
                Marks.Add(m);
                var swap = previous; previous=current; current=swap;
                before=m;
                first = !char.IsLetter(ch);
            }
        }

        double Signed() { return 2*random.NextDouble()-1; }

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
                double edge = Math.Max(m.Advance,m.Right);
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

    // Compare ink in horizontal bands instead of comparing advance boxes.
    // Tall strokes may occupy the empty space above the neighbouring bowl.
    internal sealed class Profile
    {
        const int Count = 32;
        readonly double[] left = new double[Count], right = new double[Count];
        internal double Min, Max;
        internal void Measure(Mark m)
        {
            Min = 1000; Max = -1000;
            for (int i=0;i<Count;i++) { left[i]=1000; right[i]=-1000; }
            foreach (var trail in m.Shape.Paths)
            {
                Point prev = m.PointAt(trail[0]);
                foreach (Point point in trail)
                {
                    Point p = m.PointAt(point);
                    int count = 1+(int)Math.Abs(prev.Y-p.Y);
                    for (int k=1;k<=count;k++)
                    {
                        double t = (double)k/count;
                        double x = prev.X + t*(p.X-prev.X);
                        int y = Math.Max(0,Math.Min(Count-1,(int)((prev.Y+t*(p.Y-prev.Y)+42)*.5)));
                        left[y] = Math.Min(left[y],x);
                        right[y] = Math.Max(right[y],x);
                    }
                    Min=Math.Min(Min,p.X); Max=Math.Max(Max,p.X);
                    prev=p;
                }
            }
        }
        internal double Spacing(Profile next, double gap)
        {
            double delta = Max-next.Min - 11;
            for (int i=0;i<Count;i++)
            {
                double clearance = (i<14 || i>21) ? .9 : 0;
                delta = Math.Max(delta, right[i]-next.left[i]-clearance);
                if (i>0 && i<Count-1)
                    delta = Math.Max(delta, right[i]-Math.Min(next.left[i-1],next.left[i+1])-.85);
            }
            return delta + gap;
        }
    }

    internal static class Ink
    {
        internal const double Line = 54, Thickness = 1.65;
        internal static readonly Color InkColor = Color.FromRgb(32,61,129);
        static readonly Pen Blue = CreatePen();
        static Pen CreatePen()
        {
            var pen = PenFor(new SolidColorBrush(InkColor));
            pen.Freeze();
            return pen;
        }
        static Pen PenFor(Brush brush)
        {
            return new Pen(brush,Thickness) { StartLineCap=PenLineCap.Round,
                EndLineCap=PenLineCap.Round, LineJoin=PenLineJoin.Round };
        }

        internal static void Row(DrawingContext dc, Manuscript page, int start, int end,
                                 double left, double baseline, Brush overrideBrush)
        {
            var pen = overrideBrush == null ? Blue : PenFor(overrideBrush);
            double x=left;
            for (int i=start;i<end;i++)
            {
                var m=page.Marks[i];
                var shape=m.Shape;
                if (shape == null) { x+=m.Advance; continue; }
                var ink = new StreamGeometry { FillRule=shape.Rule };
                using (var path=ink.Open())
                {
                    if (m.Joined && i>start)
                    {
                        var from = m.Exit;
                        var to = m.Entry;
                        from.Offset(x+m.Lead,baseline);
                        to.Offset(x+m.Lead,baseline);
                        var c=m.Control1;
                        var d=m.Control2;
                        c.Offset(x+m.Lead,baseline); d.Offset(x+m.Lead,baseline);
                        path.BeginFigure(from,false,false);
                        path.BezierTo(c,d,to,true,true);
                    }
                    if (m.Form!=null)
                    {
                        var style=page.Hand.Style;
                        bool bar=(m.Letter=='т' && (style.Bars&1)!=0) ||
                                 (m.Letter=='ш' && (style.Bars&2)!=0);
                        if (bar)
                        {
                            double y=m.Letter=='т' ? -12.6 : 2.6;
                            var a=m.PointAt(new Point(1.25+m.Tip*1.8,y));
                            var b=m.PointAt(new Point(shape.Bounds.Right-1.5+m.Loop,y-.35+m.Bow));
                            a.Offset(x+m.Lead,baseline); b.Offset(x+m.Lead,baseline);
                            path.BeginFigure(a,false,false);
                            path.QuadraticBezierTo(new Point((a.X+b.X)*.5,a.Y+m.Tip),b,true,true);
                        }
                        // A leading upstroke belongs to the first stem only.
                        if (m.Form.In=='h' && !m.Form.Capital && (i==start || !m.Joined)
                            && (i==start || page.Marks[i-1].Shape==null) && style.Turn>=1)
                        {
                            Point head=m.PointAt(m.Form.Entry);
                            head.Offset(x+m.Lead,baseline);
                            double lift=3.5+m.Tip;
                            double reach=lift*m.Lean+2.4;
                            path.BeginFigure(head+new Vector(-reach,lift),false,false);
                            path.QuadraticBezierTo(head+new Vector(-reach*.28,lift*.42),head,true,true);
                        }
                        // Finish a word or a lifted stroke with a short release.
                        if (m.Form.Out=='s' && (i+1==end || !page.Marks[i+1].Joined))
                        {
                            var a=m.PointAt(m.Form.Exit);
                            var dir=a-m.PointAt(m.Form.Departure);
                            if (dir.Length>.01)
                            {
                                dir.Normalize();
                                a.Offset(x+m.Lead,baseline);
                                path.BeginFigure(a,false,false);
                                path.QuadraticBezierTo(a+dir*1.1,a+new Vector(1.6+m.Tip,-.8+m.Loop),true,true);
                            }
                        }
                    }
                    foreach (Point[] stroke in shape.Paths)
                    {
                        for (int j=0;j<stroke.Length;j++)
                        {
                            Point q = m.PointAt(stroke[j]);
                            q.Offset(x+m.Lead,baseline);
                            if (j==0) path.BeginFigure(q,!shape.Monoline,!shape.Monoline);
                            else path.LineTo(q,true,true);
                        }
                    }
                }
                ink.Freeze();
                if (shape.Monoline) dc.DrawGeometry(null,pen,ink);
                else dc.DrawGeometry(pen.Brush,null,ink);
                x+=m.Advance;
            }
        }
    }
}
