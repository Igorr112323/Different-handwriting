using System;
using System.Windows;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.IO;
using System.Threading;
using Pocherk;

class Tests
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
            Assert(Hand.All.Count == 16, "Samples");
            var visual = new DrawingVisual();
            using (var dc = visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White,null,new Rect(0,0,1100,16*66));
                int y = 46;
                foreach (var h in Hand.All)
                {
                    Console.WriteLine(h.Id + " " + h.Alternatives.Count);
                    string abc = "ЁёABCDEFGHIJKLMNOPQRSTUVWXYZabcdefghijklmnopqrstuvwxyz0123456789";
                    for (int k=0x410; k<=0x44f; k++) abc += (char)k;
                    foreach (char c in abc)
                        Assert(h.Font.CharacterToGlyphMap.ContainsKey(c), h.Id + " missing " + c);
                    var sample = new Manuscript(h, "Привет! Ещё идёт снег. Ёжик, мама, ооо, ттт. Hello, Anna! 2026", 121, CancellationToken.None);
                    Ink.Row(dc, sample, 0, sample.Marks.Count, 26, y, null);
                    y += 66;
                    var page = new Manuscript(h, "A  B\r\n\r\nА\n\tЁ\u0378💙"+abc, 10, CancellationToken.None);
                    Assert(page.Marks[1].Space && page.Marks[2].Space && page.Marks[8].Advance == 40, "Whitespace");
                    Assert(page.Wrap(10000).Count == 5 && page.Wrap(150).Count > 10, "Wrap");
                    var repeats = new Manuscript(h, "ааааоооо", 21, CancellationToken.None);
                    Assert(repeats.Marks[1].Seed != repeats.Marks[2].Seed, "Repetition");
                    if (h.Id == "pen" || h.Id == "caveat" || h.Id == "playpensans" || h.Id == "shantellsans")
                        Assert(repeats.Marks[0].Shape != repeats.Marks[1].Shape, "Alternate");
                }
            }
            Save(visual,1100,16*66,"build/samples.png");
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
