from pathlib import Path
import numpy as np, cv2
from PIL import Image


def measure(img,s):
    """Integrate coverage along the local normal, skipping bends and crossings."""
    cov=np.clip((255.-np.asarray(img)[:,:,0])/223,0,1).astype('float32')
    m=cv2.ximgproc.thinning((cov>.5).astype('uint8')*255)
    yy,xx=np.nonzero(m)
    keep=(yy>8)&(yy<m.shape[0]-8)&(xx>8)&(xx<m.shape[1]-8)
    yy=yy[keep]; xx=xx[keep]
    dx=cv2.Sobel(cov,cv2.CV_32F,1,0)
    dy=cv2.Sobel(cov,cv2.CV_32F,0,1)
    def local(f): return cv2.GaussianBlur(f,(0,0),1.25*s)[yy,xx]
    # Dominant eigenvector of the local structure tensor.
    a,b,c=local(dx*dx),local(dy*dy),local(dx*dy)
    theta=np.arctan2(2*c,a-b)*.5
    t=np.arange(-2.5*s,2.5*s+.1,.125)
    x=(xx[:,None]+np.cos(theta[:,None])*t).astype('float32')
    y=(yy[:,None]+np.sin(theta[:,None])*t).astype('float32')
    l=cv2.remap(cov,x,y,cv2.INTER_LINEAR)
    k=(np.sqrt((a-b)**2+4*c*c)>.73*(a+b)) & (l[:,0]<.12)&(l[:,-1]<.12)
    return np.median(l[k].sum(axis=1)*.125/s)
root=Path(__file__).resolve().parents[1]/"build"
print("Style / fully opaque pen pixels / median export (DIP) / median sheet (DIP)")
sheet=np.asarray(Image.open(root/'samples.png').convert('RGB'))
for i,p in enumerate(sorted((root/'proofs').glob('*.png'))):
    img=np.asarray(Image.open(p).convert('RGB'))
    print(p.stem, np.sum(np.all(img==[32,61,129],axis=2)),round(measure(img,2),3),round(measure(sheet[i*114+10:i*114+124,165:],1),3))
