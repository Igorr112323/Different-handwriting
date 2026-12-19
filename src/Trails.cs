using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;

namespace Pocherk
{
    // Centre lines in 1/4096 em. The original fonts remain the source of the
    // character map, advance widths, alternates and less common Unicode symbols.
    internal static class Trails
    {
        internal static void Load()
        {
            using (var input = Application.GetResourceStream(new Uri("pack://application:,,,/fonts/strokes.dat")).Stream)
            using (var data = new BinaryReader(input))
            {
                if (data.ReadUInt32() != 0x314b4e49) throw new InvalidDataException("Ink paths");
                string family;
                while ((family = data.ReadString()).Length > 0)
                {
                    int count = data.ReadUInt16();
                    var map = new Dictionary<ushort,Point[][]>(count);
                    for (int i=0; i<count; i++)
                    {
                        ushort id = data.ReadUInt16();
                        var paths = new Point[data.ReadUInt16()][];
                        for (int p=0; p<paths.Length; p++)
                        {
                            var points = new Point[data.ReadUInt16()];
                            for (int j=0; j<points.Length; j++)
                                points[j] = new Point(data.ReadInt16()/4096.0,data.ReadInt16()/4096.0);
                            paths[p] = points;
                        }
                        map.Add(id,paths);
                    }
                    foreach (var h in Hand.All)
                        if (h.Id == family || (h.Id=="pen" && family=="badscript")) h.Trails=map;
                }
            }
        }
    }

    internal sealed class Rhythm
    {
        internal readonly double Aspect, Lean, Gap, Space, Motion, Size, Long, Turn;
        internal readonly string Families;
        internal readonly bool Lifts, ShortT;
        internal readonly Cursive[] Closed, Low, DoubleE;
        internal readonly int Bars;
        internal readonly Dictionary<char,Cursive[]> Palette;

        Rhythm(string families, double size, double aspect, double lean,
               double gap, double space, double motion, double tall, double turn, int bars, bool lifts=false, bool shortT=false)
        {
            Families=families; Size=size; Aspect=aspect; Lean=lean; Gap=gap;
            Space=space; Motion=motion; Long=tall; Turn=turn; Lifts=lifts; Bars=bars;
            ShortT=shortT;
            Palette=Cursive.Palette(this);
            Closed=Cursive.Set['о'].FindAll(f=>f.Family==(families[0]=='1' ? 5 : 4)).ToArray();
            Low=Cursive.Set['о'].FindAll(f=>f.Family==6).ToArray();
            DoubleE=Cursive.Set['е'].FindAll(f=>f.Family==4).ToArray();
        }

        internal static Rhythm For(string id)
        {
            // Movement groups, x-height, width, slope, letter/word gaps,
            // drift, ascenders, curvature, bars over т / under ш, pen lifts.
            switch (id)
            {
                case "pen":          return new Rhythm("000000",1.40,.98,.33,3.7,10,.85,1,1.3,3);
                case "caveat":       return new Rhythm("220212",1.29,1.04,.39,3.35,10,1.1,.91,.6,0,true);
                case "marckscript":  return new Rhythm("333003",1.26,1.13,.47,3.8,11,.84,.93,1.4,2);
                case "neucha":       return new Rhythm("121111",1.48,.84,-.025,3.45,10,.96,.85,.8,0,true,true);
                case "badscript":    return new Rhythm("002202",1.46,.88,.22,3.95,11,.84,1.13,.95,1);
                case "playpensans":  return new Rhythm("113110",1.42,1.04,.08,4.2,11,.88,.91,1.2,0);
                case "comforter":    return new Rhythm("232301",1.24,1.09,.26,3.4,10,1.09,1.21,.65,1);
                case "yomogi":       return new Rhythm("011301",1.32,.96,.31,4.15,12,.84,.85,1.2,0,true,true);
                case "shantellsans": return new Rhythm("300110",1.35,1.12,.17,4.2,12,1.07,.87,1.35,2);
                case "greatvibes":   return new Rhythm("023202",1.34,.91,.49,3.8,10,.78,1.10,1.0,0);
                case "pangolin":     return new Rhythm("131111",1.38,1.04,-.12,4.05,11,.98,.9,1.2,1,true);
                case "amaticsc":     return new Rhythm("222022",1.55,.76,.20,3.45,9.5,.72,1.12,.6,3);
                case "pacifico":     return new Rhythm("330313",1.33,1.04,.25,3.9,11,.94,.84,1.4,0);
                case "kleeone":      return new Rhythm("102011",1.28,.92,.03,4.35,11,.82,1.04,.8,2);
                case "comicrelief":  return new Rhythm("203103",1.38,1.01,.39,3.5,11,1,.96,.7,1,true);
                case "hachimarupop": return new Rhythm("313311",1.45,1.09,.13,4.35,12,.87,.89,1.35,0,true,true);
                default: throw new ArgumentException(id);
            }
        }
    }
}
