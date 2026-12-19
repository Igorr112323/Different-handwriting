using System;
using System.Collections.Generic;
using System.IO;
using System.Windows;
using System.Windows.Media;

namespace Pocherk
{
    internal sealed class Hand
    {
        internal readonly string Id, Name;
        internal readonly double Em;
        internal readonly bool Tight, Linked;
        internal readonly GlyphTypeface Font;
        internal readonly Rhythm Style;
        internal Dictionary<ushort, Point[][]> Trails;
        internal readonly Dictionary<string, ushort[]> Alternatives = new Dictionary<string, ushort[]>();
        internal static readonly List<Hand> All = new List<Hand>();

        static Uri Resource(string file)
        {
            return new Uri("pack://application:,,,/fonts/" + file);
        }

        Hand(string id, string name, double em, bool linked = false, bool tight = false)
        {
            Id = id;
            Style = Rhythm.For(id);
            Name = name;
            Em = em;
            Linked = linked;
            Tight = tight;
            Font = new GlyphTypeface(Resource((id == "pen" ? "badscript" : id) + ".ttf"));
            All.Add(this);
        }

        internal static void Load()
        {
            if (All.Count > 0) return;
            new Hand("pen", "Связный", 29, true);
            new Hand("caveat", "Беглый", 36);
            new Hand("marckscript", "Размашистый", 34, true);
            new Hand("neucha", "Прямой", 27);
            new Hand("badscript", "Дневник", 28);
            new Hand("playpensans", "Округлый", 26);
            new Hand("comforter", "Набросок", 36, true);
            new Hand("yomogi", "Заметки", 26, false, true);
            new Hand("shantellsans", "Свободный", 28);
            new Hand("greatvibes", "Наклонный", 34, true);
            new Hand("pangolin", "Левый наклон", 27);
            new Hand("amaticsc", "Узкий", 30);
            new Hand("pacifico", "Плавный", 29, true);
            new Hand("kleeone", "Мелкий", 28, false, true);
            new Hand("comicrelief", "Быстрый", 26);
            new Hand("hachimarupop", "Широкий", 24, false, true);

            Pocherk.Trails.Load();
            using (var stream = Application.GetResourceStream(Resource("variants.dat")).Stream)
            using (var reader = new StreamReader(stream))
            {
                string line;
                while ((line = reader.ReadLine()) != null)
                {
                    var parts = line.Split(' ');
                    var ids = new ushort[parts.Length - 3];
                    for (int i = 0; i < ids.Length; i++) ids[i] = ushort.Parse(parts[i + 3]);
                    var hand = All.Find(h => h.Id == parts[0]);
                    hand.Alternatives[parts[1] + parts[2]] = ids;
                }
            }
        }
    }
}
