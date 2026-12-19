using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Threading;
using Pocherk;

partial class Tests
{
    static void Assert(bool b, string reason) { if (!b) throw new Exception(reason); }

    static void PlainLetters(Hand hand)
    {
        foreach (char letter in "тш")
        {
            var forms=hand.Style.Palette[letter];
            Assert(forms.Length>=2,"No alternates for "+letter);
            foreach (var form in forms)
                Assert(form.Outline.Paths.Count==1,"Detached mark in "+hand.Name+letter);
            for (int seed=0;seed<8;seed++)
            {
                var page=new Manuscript(hand,letter.ToString(),seed,CancellationToken.None);
                var visual=new DrawingVisual();
                using (var dc=visual.RenderOpen()) Ink.Row(dc,page,0,1,30,42,null);
                var drawing=(GeometryDrawing)visual.Drawing.Children[0];
                var figures=PathGeometry.CreateFromGeometry(drawing.Geometry).Figures;
                Assert(figures.Count>0,"No paths "+hand.Name);
                if (letter=='т')
                {
                    // One uninterrupted body and just the release on the right.
                    // The left-hand approach stroke would be a third figure.
                    Assert(figures.Count==2,"Lead-in on т in "+hand.Name+" count "+figures.Count+" seed "+seed);
                }
                foreach (var figure in figures)
                {
                    // Entry, body and release all touch the main letter.
                    // A decorative overline or underline would fail here.
                    Point p,q;
                    var geometry=new PathGeometry(new[]{figure.Clone()});
                    geometry.GetPointAtFractionLength(1,out q,out p);
                    p=figure.StartPoint;
                    var offset=new Vector(30,42);
                    var mark=page.Marks[0];
                    Assert(Math.Min(DistanceToInk(mark,p-offset),DistanceToInk(mark,q-offset))<.5,
                        "Detached stroke in "+hand.Name+" "+letter);
                }
            }
        }
    }

    internal static void Save(Visual visual, int width, int height, string file)
    {
        var bmp = new RenderTargetBitmap(width,height,96,96,PixelFormats.Pbgra32);
        bmp.Render(visual);
        var png = new PngBitmapEncoder();
        png.Frames.Add(BitmapFrame.Create(bmp));
        using (var stream = File.Create(file)) png.Save(stream);
    }

    [STAThread]
    static int Main()
    {
        try
        {
            new Application();
            Hand.Load();
            Inspect();
            Assert(Hand.All.Count == 16, "Samples");
            Joints();
            Repetitions();
            Proofs();
            foreach (var h in Hand.All)
            {
                PlainLetters(h);
                string abc = "ЁёABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
                for (int k=0x410; k<=0x44f; k++) abc += (char)k;
                foreach (char c in abc)
                    Assert(h.Font.CharacterToGlyphMap.ContainsKey(c), h.Id + " missing " + c);
                var letters = new Manuscript(h,abc,55,CancellationToken.None);
                foreach (var m in letters.Marks) Assert(m.Shape.Monoline,"Missing single stroke "+h.Id);
                var page = new Manuscript(h, "A  B\r\n\r\nА\n\tЁ\u0378💙"+abc, 10, CancellationToken.None);
                Assert(page.Marks[1].Space && page.Marks[2].Space && page.Marks[8].Advance == 40, "Whitespace");
                Assert(page.Wrap(10000).Count == 5 && page.Wrap(150).Count > 10, "Wrap");
                var repeats = new Manuscript(h, "ааааоооо", 21, CancellationToken.None);
                Assert(repeats.Marks[1].Seed != repeats.Marks[2].Seed, "Repetition");
                Assert(repeats.Marks[0].Shape != repeats.Marks[1].Shape, "Alternate "+h.Id);
            }

            var script = new Manuscript(Hand.All[0],
                "абвгдеёжзийклмнопрстуфхцчшщъыьэюя\nabcdefghijklmnopqrstuvwxyz\n" +
                "Съешь ещё этих мягких французских булок, да выпей чаю!\n" +
                "Жизнь хороша. Быстрое письмо. Лучшая школа в городе.\n" +
                "The quick brown fox jumps over the lazy dog.", 543, CancellationToken.None);
            using (var file = File.Create("build/handwriting.png"))
                Paper.WritePng(file,script,script.Wrap(736),794);
            var image = BitmapFrame.Create(new Uri(Path.GetFullPath("build/handwriting.png")));
            Assert(image.PixelWidth == 1588 && image.PixelHeight >= 608, "PNG export");
            Console.WriteLine("PASS");
            return 0;
        }
        catch (Exception ex) { Console.WriteLine(ex); return 1; }
    }
}
