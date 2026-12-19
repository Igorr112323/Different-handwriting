using System;
using System.Text;
using System.Threading;
using System.Windows;
using System.Windows.Media;
using Pocherk;

partial class Tests
{
    static double DistanceToInk(Mark m, Point point)
    {
        double best = double.PositiveInfinity;
        foreach (var path in m.Shape.Paths)
        {
            var a=m.PointAt(path[0]);
            for (int i=1;i<path.Length;i++)
            {
                var b=m.PointAt(path[i]);
                var v=b-a;
                double t=Vector.Multiply(point-a,v)/Math.Max(.000001,v.LengthSquared);
                best=Math.Min(best,(point-(a+v*Math.Max(0,Math.Min(1,t)))).Length);
                a=b;
            }
        }
        return best;
    }

    static void Joints()
    {
        const string russian="абвгдежзийклмнопрстуфхцчшщъыьэюя";
        string starts=russian+russian.ToUpperInvariant();
        var pairs=new StringBuilder();
        foreach (char a in starts)
        foreach (char b in russian)
            pairs.Append(a).Append(b).Append(' ');
        int total=0;
        foreach (Hand hand in Hand.All)
        {
            var page=new Manuscript(hand,pairs.ToString(),532,CancellationToken.None);
            int lower=0, capitals=0;
            for (int i=0;i<page.Marks.Count;i+=3)
            {
                var first=page.Marks[i];
                var second=page.Marks[i+1];
                Assert(!first.Joined && !page.Marks[i+2].Joined, "Space crossed");
                Assert(first.Form!=null && second.Form!=null,"Missing Cyrillic path");
                if (!second.Joined) continue;
                double dx=first.Advance-first.Lead+second.Lead;
                var from=new Point(second.Exit.X+dx,second.Exit.Y);
                var gap=Math.Max(DistanceToInk(first,from), DistanceToInk(second,second.Entry));
                Assert(gap<Ink.Thickness*.5, "Detached "+hand.Id+" "+first.Letter+second.Letter+" "+gap);
                if (first.Form.Capital) capitals++; else lower++;
                total++;
            }
            Assert(lower>750 && capitals>300, hand.Name+" joins "+lower+"/"+capitals);
            Console.WriteLine(hand.Id+" joined "+lower+" lowercase, "+capitals+" after capitals");
            var run = new Manuscript(hand,"Вышли  в\nподъезд.\r\n\r\n"+new string('ш',150),89,CancellationToken.None);
            var rows=run.Wrap(230);
            Assert(rows.Count>12 && !run.Marks[8].Joined, "Wrap and break");
            for(int r=0;r<rows.Count-1;r++)
            {
                var line=new DrawingVisual();
                using(var dc=line.RenderOpen()) Ink.Row(dc,run,rows[r],rows[r+1],29,47,null);
                var bounds=line.ContentBounds;
                Assert(bounds.IsEmpty || (bounds.Left>0 && bounds.Right<288), "Overflow "+hand.Id);
            }
        }
        Console.WriteLine("Pairs tested "+(pairs.Length/3*Hand.All.Count)+", attached joins "+total);
    }
}
