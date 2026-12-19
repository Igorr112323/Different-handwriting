using System;
using System.Collections.Generic;
using System.Windows;
using System.Windows.Media;

namespace Pocherk
{
    // Alternate gestures, not transformations of the base outline. The paths
    // use a ten-unit writing box and are fitted to the writer's body height.
    internal static class Forms
    {
        static readonly Dictionary<string,Shape> shapes = new Dictionary<string,Shape>();
        static void Add(string chars, string group, string path)
        {
            var s = new Shape(Geometry.Parse(path),10,0,true);
            foreach (var c in chars) shapes.Add(group+c,s);
        }

        static Forms()
        {
            Add("оo","round","M6,-10 C.5,-11 -2,-2 3,-.4 C10,2 13,-9 6,-10 Q5,-10 4,-9");
            Add("аa","round","M8,-8 C6,-13 -2,-8 1,-2 C3,2 8,-1 8,-8 Q8,-12 8,-6 Q8,0 10,0");
            Add("еe","round","M1,-4 Q12,-4 9,-8 C5,-14 -3,-5 2,-1 Q5,1 10,-2");
            Add("н","round","M.5,-10 Q0,-5 1,0 M1,-4 Q6,-6 9,-5 M9,-10 Q8,-1 10,0");
            Add("л","round","M0,0 Q2,0 4,-8 Q5,-12 6,-8 Q8,-1 10,0");
            Add("и","round","M1,-10 C-2,6 5,.4 9,-10 Q8,-2 10,0");
            Add("м","round","M0,0 Q0,-15 2,-9 L5,-3 Q10,-16 9,-7 L10,-.2");
            Add("п","round","M1,0 L1,-10 L1,-6 C3,-11 8,-11 9,-8 Q10,-5 9,0");
            Add("сc","round","M9,-8 C8,-12 0,-10 .2,-4 Q1,3 10,-2");
            Add("т","round","M0,-9 Q5,-10 10,-9 M5,-9 Q4,-3 6,0");
            Add("к","round","M1,-10 L1,0 M9,-10 Q3,-4 1,-4 Q5,-5 10,0");
            Add("рp","round","M1,5 Q2,-5 0,-10 M1,-6 C4,-13 12,-10 9,-3 Q6,1 2,-1");
            Add("оo","plain","M5,-10 Q0,-10 0,-5 C0,1 9,2 10,-4 Q10,-10 4,-10");
            Add("аa","plain","M1,-8 C4,-11 9,-10 9,-6 L9,0 M9,-5 C-4,-8 -2,4 9,-1");
            Add("еe","plain","M0,-5 L9,-5 Q9,-11 3,-10 C-2,-9 -2,4 10,-1");
            Add("л","plain","M0,0 Q3,-1 2,-10 Q6,-9 9,-10 L10,0");
            Add("н","plain","M0,0 Q1,-3 0,-10 M.5,-5 L9,-4 M9,-10 L10,0");
            Add("п","plain","M0,0 L1,-9 Q5,-11 9,-10 Q9,-4 10,0");
            Add("и","plain","M0,-10 L.5,0 Q7,-6 9,-10 L10,0");
            Add("сc","plain","M10,-9 Q1,-12 0,-6 C-1,-1 4,2 10,-1");
            Add("м","plain","M0,0 L1,-10 L5,-4 L10,-10 L10,0");
            Add("т","plain","M0,-10 L10,-10 M5,-10 L5,0 M4,0 L7,0");
            Add("рp","plain","M0,5 L0,-9 Q11,-12 10,-5 Q9,-1 0,-2");
            Add("оo","script","M6,-10 C0,-12 -2,0 4,0 C9,0 10,-10 6,-10 Q6,-5 10,-5");
            Add("аa","script","M8,-9 C2,-13 -3,0 2,0 Q6,0 8,-10 Q6,3 10,-2");
            Add("еe","script","M0,-3 C9,-6 8,-12 4,-10 C-1,-7 .5,5 10,-3");
            Add("н","script","M0,-9 L.4,-.2 M.3,-5 Q4,-4 8,-6 M8,-10 Q6,3 10,-2");
            Add("сc","script","M8,-7 C8,-13 1,-9 1,-4 Q1,3 10,-2");
            Add("л","script","M0,-1 Q2,1 5,-10 Q6,4 10,-2");
            Add("и","script","M1,-10 C-1,6 5,0 8,-10 Q7,3 10,-2");
            Add("м","script","M0,0 L2,-10 L4,-1 L8,-10 Q8,2 10,-1");
            Add("п","script","M1,-10 L1,0 C3,-11 9,-13 8,-6 Q7,3 10,-2");
            Add("т","script","M1,-10 L1,0 C2,-12 6,-13 5,0 Q9,-18 9,-4 Q9,0 10,-1");
            Add("аa","caps","M0,0 Q3,-9 5,-10 Q7,-8 10,0 M2,-4 L8,-4");
            Add("АA","loop","M0,-1 C4,-1 6,-12 8,-10 Q7,2 10,-.5 M2,-4 Q5,-5 9,-4");
            Add("еe","caps","M10,-10 L1,-9 L0,0 L10,-.5 M1,-5 L8,-5");
            Add("и","caps","M0,-10 L.5,0 Q7,-5 9,-10 L10,0");
            Add("л","caps","M0,0 Q3,-5 4,-10 L6,-10 Q7,-4 10,0");
        }

        // Each family gets its own mix of printed, looped and angular forms.
        internal static Shape Alternative(Hand hand, char c, Shape basis)
        {
            string kind;
            bool cap = hand.Id=="pacifico" && (c=='А' || c=='A');
            double lean=0;
            switch (hand.Id)
            {
                case "neucha": kind="plain"; break;
                case "yomogi": kind="аеилнмптс".IndexOf(c)>=0 ? "script" : "round"; break;
                case "pangolin": kind="алиоеп".IndexOf(c)>=0 ? "round" : "plain"; break;
                case "kleeone": kind="plain"; break;
                case "comicrelief": kind="round"; break;
                case "hachimarupop": kind="онел".IndexOf(c)>=0 ? "plain" : "round"; break;
                case "amaticsc": kind="аaеeил".IndexOf(c)>=0 ? "caps" : "plain"; break;
                case "badscript": kind="script"; lean=.22; break;
                case "marckscript": kind="script"; lean=.43; break;
                case "comforter": kind="script"; lean=.26; break;
                case "greatvibes": kind="script"; lean=.53; break;
                case "pacifico": kind=cap ? "loop" : "script"; lean=.18; break;
                default: return null; // Use native pools for Playpen, Shantell and Caveat.
            }
            Shape master;
            if (!shapes.TryGetValue(kind+c,out master)) return null;
            var box = basis.Bounds;
            var measure = master.Bounds;
            double height=box.Height;
            if (height<6 || height>32) return null;
            double width=Math.Max(height*.47,box.Width-lean*height*.54);
            double dy=height/measure.Height, dx=width/measure.Width;
            double left=box.Left+(box.Width-width-lean*height)*.5;
            var strokes = new Point[master.Paths.Count][];
            for (int p=0;p<strokes.Length;p++)
            {
                var points = master.Paths[p];
                strokes[p] = new Point[points.Length];
                for (int i=0;i<points.Length;i++)
                {
                    double y = (points[i].Y-measure.Top)*dy;
                    strokes[p][i]=new Point(left+(points[i].X-measure.Left)*dx+(height-y)*lean,box.Top+y);
                }
            }
            return new Shape(strokes,1,basis.Width,0);
        }
    }
}
