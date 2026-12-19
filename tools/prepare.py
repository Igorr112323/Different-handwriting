"""Optional maintainer tool. Recreate subsets and contextual lookup tables from Google Fonts."""
from pathlib import Path
from shutil import copyfile
from sys import argv
from string import ascii_letters, digits
from fontTools import subset
from fontTools.ttLib import TTFont

source = Path(argv[1])
root = Path(__file__).resolve().parents[1] / 'fonts'
root.mkdir(exist_ok=True)
abc = ascii_letters + digits + 'Ёё' + ''.join(map(chr, range(0x410, 0x450)))
tables = []
links = []
families = """badscript caveat marckscript comforter greatvibes pacifico playpensans
shantellsans neucha pangolin amaticsc comicrelief yomogi hachimarupop kleeone""".split()
for family in families:
    folder = source / family
    path = next(folder.glob('*.ttf'))
    font = TTFont(path, recalcTimestamp=False)
    target = root / (family + '.ttf')
    copyfile(folder / 'OFL.txt', root / (family + '.txt'))
    links.append('- [' + font['name'].getDebugName(1) + '](https://github.com/google/fonts/tree/main/ofl/' +
                 family + ') · [OFL](fonts/' + family + '.txt)')
    if family in ('kleeone', 'yomogi', 'hachimarupop'):
        options = subset.Options()
        options.name_IDs += [13, 14]
        part = subset.Subsetter(options)
        part.populate(unicodes=[*range(0x530), *range(0x2000, 0x2300), 0xfffd])
        part.subset(font)
        # Embedded subsets have new family names and keep the original license.
        for entry in font['name'].names:
            if entry.nameID in (1, 3, 4, 6, 16):
                entry.string = ('InkSubset-' + family).encode(entry.getEncoding())
        font.save(target)
    else:
        copyfile(path, target)

    cmap = font.getBestCmap()
    names = set(font.getGlyphOrder())
    for char in abc:
        name = cmap[ord(char)]
        variants = []
        if family == 'playpensans':
            # Alternate pools for Latin and Cyrillic in this version of Playpen.
            for idx in [44,45,46,47,49,51,52,61,62,63,64,65,66]:
                sub = font['GSUB'].table.LookupList.Lookup[idx].SubTable[0]
                alt = getattr(sub, 'ExtSubTable', sub).mapping.get(name)
                if alt and alt not in variants:
                    variants.append(alt)
        if family == 'shantellsans':
            for idx in [58,60,61]:
                sub = font['GSUB'].table.LookupList.Lookup[idx].SubTable[0]
                alt = sub.mapping.get(name if idx != 61 or not variants else variants[0])
                if alt and alt not in variants:
                    variants.append(alt)
        if family in ('badscript', 'caveat', 'comforter', 'pacifico', 'greatvibes'):
            for suffix in ['.ss01', '.ss02', '.alt', '.ALT', '.alt0', '.alt1', '.alt2']:
                if name+suffix in names:
                    variants.append(name+suffix)
        for mode, choices in [('any', variants), ('end', [name+'.fina']), ('start', [name+'.init'])]:
            ids = [str(font.getGlyphID(g)) for g in choices if g in names]
            if ids:
                tables.append(' '.join([family, char, mode] + ids))

(root / 'variants.dat').write_text('\n'.join(tables)+'\n', encoding='utf8')
print('\n'.join(links))
