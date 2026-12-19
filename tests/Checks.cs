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
            Proofs();
            foreach (var h in Hand.All)
            {
                Console.WriteLine(h.Id + " " + h.Alternatives.Count);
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
