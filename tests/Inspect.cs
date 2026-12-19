using System;
using System.Windows;
using System.Windows.Media;
using System.Threading;
using Pocherk;

partial class Tests
{
    static void Inspect()
    {
        for (int group=0;group<4;group++)
        {
            var visual = new DrawingVisual();
            using (var dc=visual.RenderOpen())
            {
                dc.DrawRectangle(Brushes.White,null,new Rect(0,0,2400,1160));
                dc.PushTransform(new ScaleTransform(1.75,1.75));
                for (int k=0;k<4;k++)
                {
                    var h = Hand.All[group*4+k];
                    double y = k*165 + 38;
                    foreach (var text in new [] { "абвгдежзийклмнопрстуфхцчшщъыьэюя. ооо, ааа, нн, ее, лл",
                        "АБВГДЕЖЗИЙКЛМНОПРСТУФХЦЧШЩЪЫЬЭЮЯ 0123456789",
                        "Дождь и ветер. Тишина, река и город. Hello, letter! office, sky." })
                    {
                        var page = new Manuscript(h,text,237,CancellationToken.None);
                        Ink.Row(dc,page,0,page.Marks.Count,16,y,null);
                        y+=52;
                    }
                }
                dc.Pop();
            }
            Save(visual,2400,1160,"build/group"+group+".png");
        }
    }
}
