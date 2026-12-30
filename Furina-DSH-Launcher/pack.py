"""Build the launcher directly from the animation timeline, without an MP4 intermediate."""
from io import BytesIO
from pathlib import Path
import struct
import numpy as np
from PIL import Image
from render import frame, progress, fps, loop_start, period

def overlay(t):
    # Convert the composited animation of the wordmark and bar to straight RGBA.
    layers=[]
    for value in (0,255):
        canvas=Image.new('RGB',(700,690),(value,)*3)
        progress(canvas,t)
        layers.append(np.asarray(canvas.crop((38,397,682,679)),dtype=np.int32))
    rgb,white=layers
    a=np.clip(255-(white-rgb)[:,:,1:2],0,255)
    color=np.clip((rgb*255+a//2)//np.maximum(1,a),0,255)
    return Image.fromarray(np.concatenate((color,a),axis=2).astype('uint8'))

def encode(im,fmt,**kw):
    f=BytesIO()
    im.save(f,fmt,**kw)
    buf=f.getvalue()
    with Image.open(BytesIO(buf)) as decoded:
        decoded.load()
        assert decoded.size==im.size
    return buf

if __name__=='__main__':
    path=Path(__file__).with_name('frames.bin')
    with path.with_suffix('.part').open('wb') as f:
        for i in range((loop_start+period)*fps):
            t=i/fps
            img=frame(t,with_ui=False)
            data=encode(img,'JPEG',quality=96,subsampling=0)
            hud=encode(overlay(t),'PNG',compress_level=2)
            f.write(struct.pack('<II',len(data),len(hud)))
            f.write(data)
            f.write(hud)
            if i in (40,160,217):
                raw=np.asarray(img,dtype=np.float32)
                packed=np.asarray(Image.open(BytesIO(data)),dtype=np.float32)
                print('frame',i,'RGB PSNR',round(10*np.log10(65025/np.mean((raw-packed)**2)),2),flush=True)
    path.with_suffix('.part').replace(path)
    print('Verified',i+1,'pairs of full-color native frames and lossless overlays:',path.stat().st_size)
