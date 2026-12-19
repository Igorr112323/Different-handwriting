using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Pocherk
{
    // Coordinates are in tenths of the lower-case body. The part after |
    // contains delayed strokes (crossbars, dots) which never carry a join.
    internal sealed partial class Cursive
    {
        internal readonly Shape Outline;
        internal readonly Point Entry, Exit, Approach, Departure;
        internal readonly char In, Out;
        internal readonly int Family;
        internal readonly bool Capital;

        Cursive(string path, string ends, int family, bool capital)
        {
            Family = family;
            Capital = capital;
            In = ends[0]; Out = ends[1];
            var parts = path.Split('|');
            var main = new Shape(Geometry.Parse(parts[0]), 1, 0, true);
            var a = main.Paths[0];
            var b = main.Paths[main.Paths.Count-1];
            Entry = a[0]; Approach = a[1];
            Exit = b[b.Length-1]; Departure = b[b.Length-2];
            // Preserve the direction at either end, including when a curve
            // becomes almost flat. Control points for joins are computed later.
            var all = new Shape(Geometry.Parse(path.Replace('|',' ')),1,0,true);
            // An extra short stroke on a closed bowl denotes the intended
            // contact. Project it onto the actual curve, then remove the guide.
            if (Out=='o' && b.Length==2 && (Exit-Departure).Length<=2.1 && main.Paths.Count>1)
            {
                all.Paths.RemoveAt(main.Paths.Count-1);
                double distance=double.MaxValue;
                Point closest=Exit;
                foreach (var points in all.Paths)
                for (int i=1;i<points.Length;i++)
                {
                    Vector r=points[i]-points[i-1];
                    double t=Vector.Multiply(Exit-points[i-1],r)/Math.Max(.0001,r.LengthSquared);
                    var candidate=points[i-1]+r*Math.Max(0,Math.Min(1,t));
                    if ((candidate-Exit).Length<distance)
                    { closest=candidate; distance=(candidate-Exit).Length; }
                }
                Exit=closest;
            }
            // Straight sections also have to pass through the changing pen
            // axis. Transforming only their endpoints leaves rigid stems.
            for (int i=0;i<all.Paths.Count;i++)
            {
                var points=all.Paths[i];
                var samples=new List<Point> { points[0] };
                for (int j=1;j<points.Length;j++)
                {
                    var direction=points[j]-points[j-1];
                    int steps=Math.Max(1,(int)Math.Ceiling(direction.Length/2.5));
                    for (int k=1;k<steps;k++)
                        samples.Add(points[j-1]+direction*((double)k/steps));
                    samples.Add(points[j]);
                }
                all.Paths[i]=samples.ToArray();
            }
            Outline = new Shape(all.Paths.ToArray(), 1, Math.Max(3,all.Bounds.Right+2),0);
        }

        internal static readonly Dictionary<char,List<Cursive>> Set = new Dictionary<char,List<Cursive>>();
        // Each writer favours a specific ductus in each group: ovals,
        // humps, ascenders, descenders, turning strokes, capitals.
        internal static readonly string[] Groups = {
            "аоесaoec", "иптшщцймнлunm", "вбкьъыbhkld", "друфзpgqyfj", "гжхчэюяirsvtwxz"
        };
        static void Add(string letters, int family, string ends, params string[] paths)
        {
            foreach (var p in paths)
            {
                var form = new Cursive(p,ends,family,char.IsUpper(letters[0]));
                foreach (char c in letters)
                {
                    List<Cursive> list;
                    if (!Set.TryGetValue(c,out list)) Set[c]=list=new List<Cursive>();
                    list.Add(form);
                }
            }
        }

        // In: h = high reversal, o = oval contact, s = flowing start,
        // l = low turn, x = lift. Out: s = follow tangent, o = bowl,
        // d = turn at the foot of a downstroke, x = lift.
        const string Ring = "M0,-5 C.4,-11 7,-12 7,-6 C7,1 0,2 0,-4.8 ";
        const string Pear = "M0,-4 C1,-9 6,-13 7,-8 C8,-3 4,1 1,0 Q-.6,-1 0,-4 ";
        const string A = "M0,-4 Q1,-10 6,-10 C2,-11 -3,-1 2,0 Q6,0 7,-10 ";
        const string Cup = "M.5,-10 C-1,4 4,3 7,-10 ";
        const string Finish = "Q6,2 9,-.6";
        const string Arch = "M1,-10 L0,0 C2,-11 8,-14 7,-5 Q6,1 9,-.5";
        const string Double = "M1,-10 L0,0 C2,-11 7,-14 6,0 C8,-11 14,-13 13,-5 Q12,1 15,-.6";
        const string Loop = "C7,13 -4,8 3,3 Q5,1 8,-1";
        const string Accent = "|M2,-14 Q4,-10 7,-14";
        const string Third = "M.5,-10 C-1,4 4,3 7,-10 C6,4 11,3 13,-10 ";
        const string Down = "Q7,0 9,0 C13,0 8,8 7,5 Q6,4 11,-1";
        const string Stem = "M1,-10 Q0,-5 0,0 ";
        const string Hump = "M0,0 Q2,1 5,-10 ";

        static Cursive()
        {
            // Four basic movement families. A number of letters share a
            // movement without sharing the pen entry, return or final stroke.
            Add("оo",0,"oo",Ring+"M6,-9 Q8,-9 7,-5", Pear+"M7,-8 Q6,-5 8,-5");
            Add("оo",1,"oo","M0,-5 C1,-12 8,-12 8,-5 C8,2 0,2 0,-5 M8,-5 L8.2,-5.1",
                "M0,-6 C2,-12 9,-11 8,-4 C7,2 -1,1 0,-6 M7,-8 Q7,-5 8,-4");
            Add("оo",2,"so","M0,-3 Q1,-9 6,-10 C10,-9 6,1 2,0 Q-1,-.5 0,-4 M7,-9 L7,-7",
                "M0,-3 Q3,-12 7,-10 C9,-6 5,1 1,0 Q-1,-1 0,-4 M7,-9 L7,-7");
            Add("оo",3,"os","M0,-5 C1,-12 8,-11 7,-5 C6,2 0,1 0,-5 M5,-10 Q7,-4 9,-5",
                "M0,-4 C0,-11 8,-12 7,-6 C6,2 -1,1 0,-4 M6,-9 Q7,-4 9,-4");
            Add("аa",0,"os",Ring+"M7,-10 "+Finish, Pear+"M7,-10 Q6,1 9,-1");
            Add("аa",1,"os","M0,-5 C1,-12 8,-11 7,-6 C6,1 0,2 0,-5 M7,-9 C7,-6 6,1 9,0",
                "M0,-6 C2,-12 8,-10 7,-5 C6,2 -1,1 0,-6 M7,-9 Q6,0 9,0");
            Add("аa",2,"ss",A+"L7,-2 Q7,1 9,-1",
                "M0,-3 Q3,-11 7,-10 C4,-13 -3,-1 1,0 Q5,1 7,-10 Q6,3 9,-1");
            Add("аa",3,"os","M0,-5 C2,-11 8,-11 7,-7 Q4,1 1,0 Q-1,-1 0,-5 M7,-10 Q5,3 10,-1",
                Pear+"M7,-9 C6,-5 6,2 10,-1");
            Add("еe",0,"ss","M0,-4 C8,-6 7,-13 3,-9 C-2,-5 0,3 7,-1",
                "M0,-3 Q8,-8 5,-10 C1,-11 -3,4 7,-1");
            Add("еe",1,"os","M0,-5 Q11,-5 7,-9 C2,-13 -1,-5 1,-2 Q3,1 8,-1",
                "M0,-5 C2,-4 10,-6 7,-9 C2,-13 -2,-2 2,-.5 Q4,1 8,-1");
            Add("еe",2,"ss","M0,-3 C7,-7 6,-11 4,-10 Q0,-9 1,-2 Q1,1 7,-1",
                "M0,-4 Q7,-7 5,-10 C2,-12 -1,-1 2,0 Q4,1 7,-1");
            Add("еe",3,"ss","M0,-4 C9,-6 8,-12 3,-9 C-2,-6 -1,4 9,-2");
            Add("сc",0,"os","M0,-5 Q3,-12 7,-9 C5,-12 0,-8 0,-4 Q0,2 7,-1");
            Add("сc",1,"os","M0,-5 C1,-9 6,-12 8,-8 M0,-5 Q0,2 8,-1");
            Add("сc",2,"ss","M0,-4 C3,-10 6,-12 7,-8 C4,-12 -1,-3 2,-.5 Q3,1 7,-1");
            Add("сc",3,"os","M0,-5 C1,-10 6,-11 7,-8 M0,-5 C-1,1 4,1 8,-1");

            Add("иu",0,"hs",Cup+Finish,"M1,-10 Q-2,9 7,-10 Q6,2 9,-1");
            Add("иu",1,"hs","M0,-10 L0,-3 Q1,4 7,-9 Q6,2 9,0");
            Add("иu",2,"hs","M1,-10 L0,0 Q3,0 7,-10 L7,-1 Q7,0 9,-.4");
            Add("иu",3,"hs","M1,-10 C-2,4 4,2 8,-9 C7,-3 7,1 10,-1");
            Add("й",0,"hs",Cup+Finish+Accent);
            Add("й",2,"hs","M1,-10 Q-1,8 7,-10 Q6,2 9,-1"+Accent);
            Add("пn",0,"hs",Arch,"M.5,-10 L0,0 Q8,-19 7,-4 Q7,1 9,-1");
            Add("пn",1,"hs","M0,-10 L.3,0 M.2,-6 C1,-11 8,-12 8,-6 Q7,1 10,0");
            Add("пn",2,"hs","M1,-10 L0,0 L6,-10 Q7,-12 7,-3 Q7,1 9,-1");
            Add("пn",3,"hs","M1,-9 L0,0 Q3,-11 7,-10 C10,-10 6,2 11,-.5");
            Add("н",0,"hs",Stem+"M0,-5 Q6,-4 7,-7 L7,-10 "+Finish);
            Add("н",1,"hs","M0,-10 Q0,-6 .4,0 M8,-10 Q7,1 10,0|M0,-5 Q4,-6 8,-5");
            Add("н",2,"hs","M1,-10 L0,0 Q0,-6 7,-6 L7,-10 Q6,2 9,-1");
            Add("н",3,"hs","M1,-10 Q0,-7 0,0 M0,-4 Q6,-6 8,-5 M8,-10 Q7,2 11,-1");
            Add("л",0,"ls",Hump+"Q6,3 10,-1");
            Add("л",1,"ls","M0,-.5 Q3,0 4,-8 Q5,-12 6,-8 Q7,1 10,0");
            Add("л",2,"ls","M0,-1 L1,0 L6,-10 L8,-1 Q8,0 10,-.5");
            Add("л",3,"ls","M0,-1 C2,3 5,-8 6,-10 Q8,3 11,-1");
            Add("м",0,"ls",Hump+"L6,0 Q8,-3 11,-10 Q12,2 15,-1");
            Add("м",1,"ls","M0,0 Q2,0 3,-10 Q6,0 7,-2 L11,-10 Q11,1 14,0");
            Add("м",2,"ls","M0,0 L4,-10 L6,-1 L11,-10 L12,-1 Q12,0 14,-.6");
            Add("м",3,"ls",Hump+"Q5,9 12,-10 Q13,3 16,-1");
            Add("m",0,"hs",Double,"M1,-10 L0,0 Q7,-20 6,0 Q13,-18 13,-4 Q13,1 15,-1");
            Add("m",1,"hs","M0,-10 L0,0 M0,-6 C0,-11 7,-12 7,-6 L7,0 M7,-6 C8,-11 14,-12 14,-6 Q13,1 16,0");
            Add("ц",0,"hs",Cup+Down);
            Add("ц",1,"hs",Cup+"Q6,0 9,0 Q11,0 10,5 M9,0 Q10,0 11,-1");
            Add("щ",0,"hs",Third+"Q12,1 15,0 C19,0 14,8 13,5 Q12,4 17,-1");
            Add("щ",1,"hs",Third+"Q12,0 15,0 Q17,0 16,5 M15,0 Q16,0 17,-1");
            Add("л",0,"ls","M0,-1 Q2,3 5,-10 Q6,3 10,-.5");
            Add("л",1,"ls","M0,0 Q3,0 4,-9 Q5,-11 6,-8 Q7,2 10,-.5");
            Add("л",2,"ls","M0,-1 Q1,2 5,-10 L8,-2 Q8,0 10,-1");
            Add("л",3,"ls","M0,0 C3,1 4,-6 6,-10 C7,-4 7,1 11,0");
            Add("н",0,"hs","M.5,-10 Q0,-6 0,0 M0,-4 Q8,-6 7,-10 Q6,1 9,-1");
            Add("н",1,"hs","M.5,-10 L0,0 M7,-10 Q7,1 9,0|M0,-5 L7,-5");
            Add("н",2,"hs","M1,-10 L0,0 M0,-4 L7,-6 M7,-10 Q6,2 9,-1");
            Add("н",3,"hs","M1,-10 L0,0 M0,-6 Q6,-4 8,-6 M8,-10 Q7,3 11,-1");
            Stems();
            Everyday();
            Capitals();
            Roman();
            Alternates();
            Longhand();
        }
    }
}
