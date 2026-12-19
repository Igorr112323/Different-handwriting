using System;
using System.Globalization;
using System.Linq;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Pocherk;

partial class Tests
{
    static void Repetitions()
    {
        const string ru="абвгдежзийклмнопрстуфхцчшщъыьэюя";
        const string lower=ru+"abcdefghijklmnopqrstuvwxyz";
        const string sample="т т т  тут тут  мама мама  Анна Анна  ооо еее";
        var comparison=new DrawingVisual();
        using (var dc=comparison.RenderOpen())
        {
            dc.DrawRectangle(Brushes.White,null,new Rect(0,0,1848,1248));
            dc.PushTransform(new ScaleTransform(1.5,1.5));
            int n=0;
            foreach (var hand in Hand.All)
            {
                var page=new Manuscript(hand,sample,421+n,CancellationToken.None);
                var label=new FormattedText((n+1).ToString("00")+"   "+hand.Name,
                    CultureInfo.InvariantCulture,FlowDirection.LeftToRight,
                    new Typeface("Segoe UI"),14,Brushes.SlateGray,1);
                double y=43+50*n;
                dc.DrawText(label,new Point(16,y-16));
                Ink.Row(dc,page,0,page.Marks.Count,166,y,null);
                Assert(page.Wrap(1048).Count==2,"Repeat sheet overflow "+hand.Name);
                Assert(page.Marks.Take(5).Where(m=>!m.Space).Select(m=>m.Form).Distinct().Count()==3,
                    "Repeated isolated т "+hand.Name);
                foreach (char c in lower+lower.ToUpperInvariant())
                {
                    int minimum=ru.Contains(c) ? 3 : 2;
                    var forms=hand.Style.Palette[c];
                    Assert(forms.Distinct().Count()>=minimum,hand.Name+" lacks variants for "+c);
                    var run=new Manuscript(hand,new string(c,8)+" "+c+" "+c,19,CancellationToken.None);
                    if (minimum==3)
                        Assert(run.Marks.Take(3).Select(m=>m.Form).Distinct().Count()==3,
                            "Three identical letters "+c+" "+hand.Name);
                    Cursive previous=null;
                    foreach (var m in run.Marks)
                    {
                        if (m.Space) continue;
                        Assert(previous!=m.Form,"Repeated shape "+c+" "+hand.Name);
                        previous=m.Form;
                    }
                }
                n++;
            }
            dc.Pop();
        }
        Save(comparison,1848,1248,"build/repetitions.png");
        Console.WriteLine("Repetition checks passed for all 16 hands");
    }
}
