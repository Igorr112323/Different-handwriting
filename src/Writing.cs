using System;
using System.Collections.Generic;
using System.Windows;

namespace Pocherk
{
    internal sealed partial class Cursive
    {
        static void Roman()
        {
            Add("оo",4,"ox",Ring,Pear);
            Add("оo",5,"ox","M0,-5 C0,-12 9,-12 8,-5 C7,2 0,1 0,-5",
                "M0,-5 C1,-12 9,-11 8,-4 C7,2 -1,1 0,-5");
            Add("оo",6,"so","M0,-4 C0,-10 8,-13 7,-6 C6,1 0,2 0,-4 M7,-6 L7,-4",
                "M0,-4 C2,-11 8,-12 7,-6 Q6,1 2,0 Q0,-1 0,-4 M7,-5 L7,-4");
            Add("еe",4,"ss","M0,-4 Q7,-7 6,-9 C3,-13 0,-7 1,-3 Q2,2 8,-2",
                "M0,-4 C8,-6 8,-12 3,-9 C-1,-6 0,4 8,-2");
            Add("d",0,"os",Ring+"M8,-17 Q6,2 9,-1");
            Add("h",0,"ss","M0,-6 C9,-21 1,-23 1,-9 L1,0 C4,-12 9,-13 8,-4 Q7,1 10,-1");
            Add("h",2,"hs","M1,-17 L0,0 Q9,-18 8,-4 Q7,1 10,-1");
            Add("b",0,"so","M0,-6 C9,-23 1,-20 1,-9 L1,0 C3,-12 10,-12 8,-5 Q6,1 1,0 M8,-6 L8,-5");
            Add("k",0,"ss","M0,-6 C9,-21 1,-23 1,-9 L1,0 M8,-10 L2,-4 Q4,-5 8,-1 Q9,0 10,0");
            Add("f",0,"ss","M0,-6 C7,-20 2,-21 1,-12 L1,6 C5,4 5,0 2,-2 Q4,-1 6,-2|M0,-9 L6,-10");
            Add("i",0,"hs","M1,-10 Q-1,1 3,0|M1,-14 L1.2,-14.6");
            Add("j",0,"hs","M4,-10 C6,13 -4,8 1,4 L6,-1|M4,-14 L4.2,-14.6");
            Add("l",0,"ss","M0,-6 C9,-22 1,-20 1,-8 Q.5,2 4,-1");
            Add("l",2,"hs","M1,-17 Q0,1 3,0");
            Add("q",0,"ox",Ring+"M7,-10 L7,7 L10,3");
            Add("r",0,"ss","M0,-7 Q2,-12 2,-9 Q1,-7 6,-8 Q4,1 7,-1");
            Add("r",1,"hx","M0,-10 L0,0 Q2,-12 6,-9");
            Add("s",0,"so","M0,-6 L4,-10 C2,-8 11,-2 5,0 Q2,1 0,-1 M7,-4 L7,-3");
            Add("s",1,"xo","M7,-9 C1,-13 -2,-7 4,-5 Q11,-1 4,0 Q1,0 0,-1 M7,-3 L7,-2");
            Add("t",0,"ss","M0,-7 Q2,-11 2,-15 Q0,2 6,-1|M0,-9 L6,-10");
            Add("v",0,"hs","M0,-10 Q1,8 6,-4 Q10,-13 7,-9 Q5,-6 9,-6");
            Add("w",0,"hs",Cup+"Q7,8 12,-4 Q16,-13 13,-9 Q11,-6 15,-6");
            Add("z",0,"ss","M0,-8 Q3,-11 7,-10 L1,-.5 Q5,-1 8,0");
            Add("D",0,"xo","M1,-16 L1,0 M0,-16 C17,-21 18,3 1,0 M13,-7 L13,-5");
            Add("F",0,"xx","M1,0 L1,-16 L12,-17 M0,-8 L9,-9");
            Add("G",0,"xx","M13,-14 C7,-23 -3,-11 2,-2 Q6,3 12,-2 L12,-7 L7,-7");
            Add("I",0,"xd","M1,-17 L1,0|M0,-17 L3,-17");
            Add("J",0,"xx","M8,-17 Q10,5 0,-1");
            Add("L",0,"xs","M2,-17 L1,0 Q5,-1 12,0");
            Add("N",0,"xx","M0,0 L1,-17 L12,0 L13,-17");
            Add("Q",0,"xs","M7,-16 C-1,-20 -3,-1 5,0 C15,2 17,-18 7,-16 M7,-5 Q12,2 16,1");
            Add("R",0,"xs","M1,-16 L0,0 M0,-16 C17,-20 12,-7 3,-8 Q9,-1 13,0");
            Add("S",0,"xo","M11,-14 C6,-21 -4,-13 5,-9 C19,-3 7,4 0,-2 M10,-6 L10,-5");
            Add("V",0,"xx","M0,-17 Q1,-14 5,0 L13,-17");
            Add("W",0,"xx","M1,-17 L3,0 L10,-14 L13,0 L20,-17");
            Add("Z",0,"xs","M0,-16 L13,-17 L0,0 L13,0");
        }

        // Cache the accepted letter shapes for one writer. This is independent
        // of the variation seed and is shared by the thumbnails and the page.
        internal static Dictionary<char,Cursive[]> Palette(Rhythm style)
        {
            var result = new Dictionary<char,Cursive[]>();
            foreach (var pair in Set)
            {
                int group = Array.FindIndex(Groups, g=>g.IndexOf(pair.Key)>=0);
                int preferred = style.Families[group<0 ? 5 : group]-'0';
                var forms = pair.Value.FindAll(f=>f.Family==preferred);
                if (forms.Count==0)
                    forms = pair.Value.FindAll(f=>f.Family==(preferred==Note ? 0 : preferred%2));
                if (forms.Count==0)
                    forms = pair.Value.FindAll(f=>f.Family==pair.Value[0].Family);
                // Only the compatible alternates are shared. Do not mix
                // unrelated styles just because they encode the same letter.
                int minimum=char.IsLower(pair.Key) ? 4 : 2;
                foreach (var other in pair.Value)
                {
                    if (forms.Count>=minimum) break;
                    if (other.Family==Shared) forms.Add(other);
                }
                result.Add(pair.Key,forms.ToArray());
            }
            return result;
        }

        // Contextual allographs. A closed final oval has no spare stub.
        // A low exit leads into л/м/я, and repeated arches alternate.
        internal static Cursive[] Choose(Rhythm style,char letter,char next,bool final)
        {
            Cursive[] pool;
            if (!style.Palette.TryGetValue(letter,out pool)) return null;
            if (letter=='о' || letter=='o')
            {
                if (final) return style.Closed;
                if ("лмя".IndexOf(next)>=0) return style.Low;
            }
            if ((letter=='е' || letter=='e') && next==letter && style.Families[0]!='1')
                return style.DoubleE;
            return pool;
        }

        internal static void Join(Mark left, ref Mark right, double step, Rhythm style)
        {
            var first = left.Form;
            var next = right.Form;
            if (first.Out=='x' || next.In=='x' || next.Capital) return;
            // Lift before selected high or difficult entries, never at random
            // between two halves of one gesture.
            bool high = next.In=='h';
            bool oval = first.Out=='o';
            if (high && first.Exit.Y < -3 && style.Lifts && right.Letter!='и' &&
                right.Letter!='у') return;
            // In separated hands break the run of five similar stems
            // at the letter boundary, never in the middle of a letter.
            if (style.Lifts && left.Letter=='и' && right.Letter=='ш') return;
            if (style.Lifts && "жфъ".IndexOf(right.Letter)>=0) return;

            var a = left.PointAt(first.Exit);
            var b = right.PointAt(next.Entry);
            a.X -= step;
            var u = left.PointAt(first.Departure);
            u.X -= step;
            var v = right.PointAt(next.Approach);
            // Work in the writer's unslanted plane. A rising connector
            // advances further to the right when the whole hand leans.
            double lean=(left.Lean+right.Lean)*.5;
            double dx=b.X-a.X + (b.Y-a.Y)*lean, dy=b.Y-a.Y;
            if (dx<.7 || dx>13.5 || Math.Abs(dy)>18) return;
            double turn=style.Turn;
            double length=Math.Min(5.2, Math.Sqrt(dx*dx+dy*dy)*.37);
            Point c,d;
            if (oval || first.Out=='d')
            {
                double dip = next.In=='l' ? Math.Max(0,dy)*.7 : Math.Max(-1,Math.Min(1.4,dy*.22));
                if (oval && next.In!='l') dip+=.85*turn;
                c=new Point(a.X+dx*.38-dip*lean,a.Y+dip+turn*.45);
            }
            else
            {
                var direction=a-u;
                direction.Normalize();
                var amount=Math.Min(length,dx*.55);
                c=a+direction*amount;
            }
            if (high)
            {
                if ("ишщу".IndexOf(left.Letter)>=0 && "ишщут".IndexOf(right.Letter)>=0)
                {
                    // Delay the rise between similar reversals, to distinguish
                    // e.g. иш from the three internal strokes of a single ш.
                    double drop=.9*turn;
                    c=new Point(a.X+.54*dx-drop*lean,a.Y+drop);
                }
                // Narrow a rising stem into a reversal at the top.
                double pull = Math.Min(-dy*.56,5.6);
                d=new Point(b.X-dx*.17-pull*lean,b.Y+pull);
            }
            else if (next.In=='o' || (oval && right.Letter=='б'))
            {
                double pull = Math.Min(3.1,Math.Max(1,-dy*.56+turn));
                d=new Point(b.X-dx*.35-pull*lean,b.Y+pull);
            }
            else
            {
                var direction=v-b;
                direction.Normalize();
                d=b-direction*Math.Min(length,dx*.42);
                if (next.In=='l') d.Y+=.4*turn;
            }
            // Bound horizontal handles to prevent backtracking in tight pairs.
            c.X = Math.Max(a.X+.08,Math.Min(c.X+(c.Y-a.Y)*lean,a.X+dx*.55))-(c.Y-a.Y)*lean;
            d.X = Math.Min(b.X-.08,Math.Max(d.X+(d.Y-b.Y)*lean,b.X-dx*.45))-(d.Y-b.Y)*lean;
            right.Exit=a; right.Entry=b;
            right.Control1=c; right.Control2=d;
            right.Joined=true;
        }
    }
}
