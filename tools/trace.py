"""Trace the bundled OFL outlines into single-pen paths. Only for asset preparation."""
from pathlib import Path
from collections import defaultdict
from struct import pack
import string
import numpy as np
import cv2
import freetype

ROOT = Path(__file__).resolve().parents[1] / 'fonts'
EM = 256
CHARS = (string.ascii_letters + string.digits + string.punctuation +
         ''.join(map(chr,range(0x410,0x450))) + '—–‑«»“”„…№₽€£©°±×÷’‘•')
cv2.setNumThreads(1)


def graph(image):
    """Walk each centreline edge once. Diagonal shortcuts create false loops."""
    nodes = {tuple(p):set() for p in np.argwhere(image).tolist()}
    for p, edges in nodes.items():
        y, x = p
        for dy, dx in [(0,1),(1,0),(1,1),(1,-1)]:
            q = y+dy, x+dx
            if q in nodes and (not dy*dx or ((y,x+dx) not in nodes and (y+dy,x) not in nodes)):
                edges.add(q)
                nodes[q].add(p)
    deg = {p:len(e) for p,e in nodes.items()}
    for p in sorted(nodes,key=lambda k:deg[k]==2):
        if not deg[p]:
            yield [p], 0, 0
        while nodes[p]:
            seq = [p]
            here = p
            while nodes[here]:
                nxt = min(nodes[here])
                nodes[here].remove(nxt)
                nodes[nxt].remove(here)
                seq.append(nxt)
                here = nxt
                if deg[here] != 2:
                    break
            yield seq, deg[p], deg[here]


def trace(face, gid):
    face.load_glyph(gid, freetype.FT_LOAD_RENDER | freetype.FT_LOAD_NO_HINTING)
    g = face.glyph
    bm = g.bitmap
    pixels = np.array(bm.buffer,dtype='uint8').reshape(bm.rows,bm.width)
    if not pixels.size:
        return []
    mask = np.pad((pixels >= 110).astype('uint8')*255, 4)
    distance = cv2.distanceTransform(mask, cv2.DIST_L2, 5)
    center = cv2.ximgproc.thinning(mask, thinningType=cv2.ximgproc.THINNING_GUOHALL)
    paths = []
    for seq, a, b in graph(center):
        # Discard short branches pointing to corners of a broad stroke.
        if a == 1 and b > 2 or b == 1 and a > 2:
            radius = distance[seq[0 if a > 2 else -1]]
            if len(seq) < radius*1.22:
                continue
        v = np.array(seq,dtype=np.float32)[:,::-1].copy()
        if len(v) > 4:
            loop = seq[0] == seq[-1]
            k = min(12,(len(v)-1)//2)
            # Smooth quantisation while keeping every junction at its original point.
            u = np.pad(v[:-1] if loop else v,((k,k),(0,0)), mode='wrap' if loop else 'edge')
            sm = cv2.GaussianBlur(u,(1,k*2+1),0,sigmaY=k*.44)[k:-k]
            if loop:
                sm = np.vstack((sm,sm[0]))
            if not loop or a > 2:
                sm[0], sm[-1] = v[0], v[-1]
            v = cv2.approxPolyDP(sm, .6, False).reshape(-1,2)
        if len(v)==1:
            v = np.array([v[0]+[0,-1.75],v[0]+[0,1.75]])
        v += [g.bitmap_left-3.5, -g.bitmap_top-3.5]
        paths.append(v)
    return paths


def main():
    ids = defaultdict(set)
    for line in (ROOT/'variants.dat').read_text(encoding='utf8').splitlines():
        name, letter, mode, *numbers = line.split()
        ids[name].update(map(int,numbers))
    with (ROOT/'strokes.dat').open('wb') as out:
        out.write(b'INK1')
        for font in sorted(ROOT.glob('*.ttf')):
            face = freetype.Face(str(font))
            face.set_pixel_sizes(0,EM)
            ids[font.stem].update(face.get_char_index(ord(c)) for c in CHARS)
            glyphs = {}
            for gid in sorted(ids[font.stem] - {0}):
                paths = trace(face,gid)
                if paths:
                    glyphs[gid] = paths
            print(font.stem,len(glyphs),flush=True)
            out.write(pack('<B',len(font.stem))+font.stem.encode('ascii')+pack('<H',len(glyphs)))
            for gid, paths in glyphs.items():
                out.write(pack('<HH',gid,len(paths)))
                for v in paths:
                    out.write(pack('<H',len(v)))
                    out.write(np.rint(v*(4096/EM)).astype('<i2').tobytes())
        out.write(b'\0')


if __name__ == '__main__':
    main()
