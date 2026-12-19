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

    // Writer-specific aspect, additional slant, letter gap, word gap,
    // movement amplitude and likelihood of joining suitable entry/exit strokes.
    internal sealed class Rhythm
    {
        internal readonly double Aspect, Lean, Gap, Space, Motion, Join;
        Rhythm(double aspect, double lean, double gap, double space, double motion, double join=0)
        {
            Aspect=aspect; Lean=lean; Gap=gap; Space=space; Motion=motion; Join=join;
        }
        internal static Rhythm For(string id)
        {
            switch (id)
            {
                case "pen":         return new Rhythm(.96,.015,3.2,10.2,.92,1);
                case "caveat":      return new Rhythm(1.03,.035,3.4,10.6,1.06,.19);
                case "marckscript": return new Rhythm(1.06,.03,2.3,11,.87,.94);
                case "neucha":      return new Rhythm(.9,-.10,4.05,9.6,1.18);
                case "badscript":   return new Rhythm(1.04,.015,3.3,10.4,.87,.41);
                case "playpensans": return new Rhythm(.94,.095,4.15,11.8,.92);
                case "comforter":   return new Rhythm(1.11,.075,3.6,11.4,.76,.28);
                case "yomogi":      return new Rhythm(.91,.215,3.7,10.8,1.18,.16);
                case "shantellsans":return new Rhythm(1.01,.13,3.9,10.3,1.04);
                case "greatvibes":  return new Rhythm(1.1,.0,2.25,10.8,.65,.98);
                case "pangolin":    return new Rhythm(1.09,-.075,4.15,10.9,1.09);
                case "amaticsc":    return new Rhythm(1.24,.05,4.4,10.6,.9);
                case "pacifico":    return new Rhythm(1.07,.055,2.35,11,.78,1);
                case "kleeone":     return new Rhythm(.88,.012,4.45,12,.75);
                case "comicrelief": return new Rhythm(.97,.145,3.8,10.4,1.19);
                case "hachimarupop":return new Rhythm(1.02,-.035,4.3,12,.88);
                default: throw new ArgumentException(id);
            }
        }
    }
}
