using System;
using System.IO;
using System.Threading;
using System.Linq;
using System.Windows;
using System.Windows.Controls;
using System.Windows.Media;
using System.Windows.Media.Imaging;
using System.Globalization;
using Pocherk;

partial class Tests
{
    const string Phrase = "Ёжик, ещё кофе? Анна шла по аллее. Мама, осень, 2026!";
    const string Normalized = "Ежик, еще кофе? Анна шла по аллее. Мама, осень, 2026!";
    const string Second = "Всё тихо. Тёплый ветер шевелит листья. Время — 12:30.";
    const int ProofWidth = 990;

    static byte[] Png(Manuscript page, double width)
    {
        using (var file=new MemoryStream())
        {
            Paper.WritePng(file,page,page.Wrap(width-58),width);
            return file.ToArray();
        }
    }

    static byte[] Raster(Visual v,int w,int h)
    {
        var bitmap=new RenderTargetBitmap(w,h,96,96,PixelFormats.Pbgra32);
        bitmap.Render(v);
        byte[] result=new byte[w*h*4];
        bitmap.CopyPixels(result,w*4,0);
        return result;
    }

    static void CheckPage(Hand h, Manuscript page, Manuscript expected)
    {
        var viewport = new ScrollViewer { HorizontalScrollBarVisibility=ScrollBarVisibility.Disabled,
            VerticalScrollBarVisibility=ScrollBarVisibility.Disabled };
        var paper = new Paper(viewport);
        viewport.Content = paper;
        var size = new Size(ProofWidth,190);
        Action<Manuscript> draw = p => {
            paper.ShowPage(p);
            viewport.Measure(size);
            viewport.Arrange(new Rect(size));
            viewport.UpdateLayout();
        };
        draw(page);
        var ink = Raster(paper,ProofWidth,190);
        Assert(ink.Where((x,i)=>i%4==3 && x>240).Count()>1000, "Blank screen "+h.Id);
        draw(expected);
        Assert(ink.SequenceEqual(Raster(paper,ProofWidth,190)), "Screen normalization "+h.Id);
    }

    static void Proofs()
    {
        Directory.CreateDirectory("build/proofs");
        var sheet=new DrawingVisual();
        int n=0;
        using (var dc=sheet.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,1120,16*65+24));
            foreach (var h in Hand.All)
            {
                int seed = 251+n*17;
                var page = new Manuscript(h,Phrase+"\n"+Second,seed,CancellationToken.None);
                var expected = new Manuscript(h,Normalized+"\n"+Second.Replace('ё','е'),seed,CancellationToken.None);
                var decomposed = new Manuscript(h,Phrase.Replace("Ё","Е\u0308").Replace("ё","е\u0308")+"\n"+Second,seed,CancellationToken.None);
                Assert(page.Marks.All(m=>m.Shape==null || m.Shape.Monoline),"Missing trail "+h.Id);
                Assert(page.Wrap(ProofWidth-58).Count==3, "Sample clipped "+h.Id);
                CheckPage(h,page,expected);
                byte[] bytes = Png(page,ProofWidth);
                Assert(bytes.SequenceEqual(Png(expected,ProofWidth)) && bytes.SequenceEqual(Png(decomposed,ProofWidth)),
                    "PNG normalization "+h.Id);
                string number=(n+1).ToString("00");
                File.WriteAllBytes("build/proofs/"+number+"-"+h.Id+".png",bytes);
                double y=53+n*65;
                var label=new FormattedText(number+"   "+h.Name,CultureInfo.InvariantCulture,
                    FlowDirection.LeftToRight,new Typeface("Segoe UI"),15,Brushes.SlateGray,1.0);
                dc.DrawText(label,new Point(18,y-18));
                Ink.Row(dc,page,0,Phrase.Length,186,y,null);
                n++;
            }
        }
        Save(sheet,1120,16*65+24,"build/samples.png");

        var longText = string.Concat(Enumerable.Repeat(Phrase+"  "+Second+"\r\n\r\n",1000));
        var longPage = new Manuscript(Hand.All[12],longText,86,CancellationToken.None);
        int narrow=longPage.Wrap(245).Count;
        int wide=longPage.Wrap(725).Count;
        Assert(narrow>wide && wide>=3001,"Long text reflow");
        var lastPage = new DrawingVisual();
        var rows=longPage.Wrap(725);
        using (var dc=lastPage.RenderOpen())
            Ink.Row(dc,longPage,rows[rows.Count-4],rows[rows.Count-3],25,45,null);
        Assert(!lastPage.ContentBounds.IsEmpty,"Long text last row");
        Console.WriteLine("Screen + PNG comparison passed for 16 hands. Long text: "+longText.Length+
            " chars, rows: "+(narrow-1)+" / "+(wide-1));
    }
}
