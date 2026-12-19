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
        internal readonly bool Lifts;
        internal readonly double Body, Compression, Release;
        internal readonly Cursive[] Closed, Low, DoubleE;
        internal readonly Dictionary<char,Cursive[]> Palette;

        Rhythm(string families, double size, double aspect, double lean,
               double gap, double space, double motion, double tall, double turn,
               double body, double compression, double release, bool lifts=false)
        {
            Families=families; Size=size; Aspect=aspect; Lean=lean; Gap=gap;
            Space=space; Motion=motion; Long=tall; Turn=turn; Lifts=lifts;
            Body=body; Compression=compression; Release=release;
            Palette=Cursive.Palette(this);
            Closed=Cursive.Set['о'].FindAll(f=>f.Family==(families[0]=='1' ? 5 : 4)).ToArray();
            Low=Cursive.Set['о'].FindAll(f=>f.Family==6).ToArray();
            DoubleE=Cursive.Set['е'].FindAll(f=>f.Family==4).ToArray();
        }

        internal static Rhythm For(string id)
        {
            // Movement groups, x-height, width, slope, letter/word gaps,
            // drift, ascenders, curvature, body height, mid-word reduction, release, lifts.
            switch (id)
            {
                case "pen":          return new Rhythm("000000",1.40,.99,.36,3.7,13,1.02,1.17,1.25, .88,.11,1.2);
                case "caveat":       return new Rhythm("220212",1.32,1.12,.44,3.4,15,1.16,1.27,.68, .77,.19,1.7,true);
                case "marckscript":  return new Rhythm("333003",1.31,1.21,.51,3.8,16,1.10,1.22,1.5, .81,.11,2.0);
                case "neucha":       return new Rhythm("121111",1.42,.88,-.045,3.55,12,.91,1.05,.87, .94,.08,.8,true);
                case "badscript":    return new Rhythm("002202",1.43,.92,.24,3.95,13,1.0,1.29,1.02, .91,.09,1.25);
                case "playpensans":  return new Rhythm("113110",1.34,1.10,.05,4.15,15,1.05,1.14,1.4, .85,.1,1.35);
                case "comforter":    return new Rhythm("232301",1.33,1.06,.28,3.4,14,1.21,1.32,.65, .78,.17,1.75);
                case "yomogi":       return new Rhythm("011301",1.34,.98,.32,4,13,1.07,1.03,1.14, .9,.12,.8,true);
                case "shantellsans": return new Rhythm("300110",1.37,1.17,.13,4,16,1.19,1.12,1.45, .79,.14,2.1);
                case "greatvibes":   return new Rhythm("023202",1.38,.95,.54,3.75,13,.92,1.24,1.02, .87,.13,1.4);
                case "pangolin":     return new Rhythm("131111",1.33,1.05,-.16,3.8,14,1.03,1.15,1.3, .86,.1,1.12,true);
                case "amaticsc":     return new Rhythm("222022",1.49,.77,.19,3.45,12,.85,1.16,.65, .96,.07,.85);
                case "pacifico":     return new Rhythm("330313",1.34,1.05,.27,3.9,14,1.06,1.10,1.45, .85,.13,1.68);
                case "kleeone":      return new Rhythm("102011",1.26,.92,.04,4,13,.92,1.14,.9, .84,.09,1.15);
                case "comicrelief":  return new Rhythm("203103",1.37,1.05,.46,3.45,15,1.2,1.33,.76, .75,.18,1.8,true);
                case "hachimarupop": return new Rhythm("313311",1.41,1.17,.09,4.15,16,1.04,1.18,1.46, .82,.12,1.54,true);
                default: throw new ArgumentException(id);
            }
        }
    }
}
