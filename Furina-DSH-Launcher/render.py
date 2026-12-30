"""Render a silent, offline 8-second preview from the supplied illustration."""
import os, math, random, subprocess
from pathlib import Path
from PIL import Image, ImageDraw, ImageChops, ImageFilter
import numpy as np
os.chdir(Path(__file__).parent)
S=(1672,940)
W,H=S
fps=30
loop_start=5
period=6
def ease(a,b,t):
    v=max(0,min(1,(t-a)/(b-a)))
    return v*v*(3-2*v)
def ramp(v):
    v=np.clip(v,0,1)
    return v*v*(3-2*v)
def mono(v):
    return Image.fromarray(np.clip(v*255,0,255).astype(np.uint8))
def mask(v):
    return mono(v).resize(S,Image.Resampling.BILINEAR)
def shade(m,col):
    return Image.merge('RGB',tuple(m.point(lambda n:n*i/255) for i in col))
def blur(m,r):
    return m.filter(ImageFilter.GaussianBlur(r))
def stamp(im,src,xy,m,a):
    if a<.005:return
    if a<1:m=m.point(lambda n:n*a)
    x,y=map(round,xy)
    im.paste(src,(x,y,x+m.width,y+m.height),m)
src=Image.open('assets/furina.png').convert('RGB').crop((0,0,*S))
sea=src.copy()
# Separate the fixed lettering and progress indicator into timed overlays.
def restore_water(box,margin):
    x1,y1,x2,y2=box
    area=(x2-x1,y2-y1)
    upper=sea.crop((x1,y1-3,x2,y1)).resize((area[0],1))
    lower=sea.crop((x1,y2,x2,y2+3)).resize((area[0],1))
    field=Image.new('RGB',(area[0],2))
    field.paste(upper);field.paste(lower,(0,1))
    field=blur(field.resize(area,Image.Resampling.BILINEAR),5)
    alpha=Image.new('L',area,0)
    ImageDraw.Draw(alpha).rectangle((margin,margin,area[0]-margin,area[1]-margin),255)
    sea.paste(field,(x1,y1),blur(alpha,margin*.45))
restore_water((19,377,697,591),12)
restore_water((24,579,633,681),13)
logos=[]
for box in [(61,410,675,526),(65,526,482,575)]:
    crop=src.crop(box)
    alpha=crop.getchannel('G').point(lambda v:max(0,min(255,(v-47)*10)))
    logos.append((crop,alpha,box[:2]))
# A luminous line pass detects both dark ink and bright edges.
g=np.asarray(blur(sea.convert('L'),.72),dtype='f')
gy,gx=np.gradient(g)
line=mono((np.hypot(gx,gy)-2.2)/29)
ink=ImageChops.add(shade(line,(73,208,255)),shade(blur(line,5),(10,117,180)))
night=Image.new('RGB',S,(1,5,14))
ink=ImageChops.add(ink,night)
y,x=np.mgrid[0:H:4,0:W:4].astype('f')
x/=W;y/=H
dist=np.hypot(1.36*(x-.72),.92*(y-.43))
rip=.025*np.sin(24*x+9*y)+.021*np.sin(y*21-x*17)+.012*np.sin(72*x+39*y)
trace=np.minimum(.03+1.53*dist,.64+1.7*np.hypot(x-.12,y-.17))+1.6*rip
wash=1.5+1.15*(1-x)+1.09*y+3*rip
theta=(x-.26)/(.22+y)
beam=np.exp(-2.35*y-3.1*(x-.29)**2)
# Exclude the face and the text from foreground particles and bright caustics.
face=ramp((np.hypot((x-.71)*1.65,y-.46)-.135)/.10)
zone=face*ramp((x-.36)*4)
def flare(rad):
    yy,xx=np.mgrid[-rad:rad+1,-rad:rad+1]/rad
    return mono(.8*np.exp(-7*np.hypot(xx,yy))+np.exp(-4*abs(xx)-86*abs(yy))+.84*np.exp(-99*abs(xx)-6*abs(yy)))
stars=[flare(r) for r in (27,45,78)]
def spark(im,idx,px,py,a):
    f=stars[idx];r=f.width//2
    stamp(im,(210,249,255),(px-r,py-r),f,a)
def bubble(r):
    yy,xx=np.mgrid[-r:r+1,-r:r+1]/r
    d=np.hypot(xx,yy)
    v=np.exp(-((d-.74)*r*.76)**2)*(.42+.25*np.cos(2*np.arctan2(yy,xx)-1.65))
    v+=.16*np.exp(-2*d*d)+.93*np.exp(-((xx+.32)**2+(yy+.52)**2)*35)+.5*np.exp(-((xx-.42)**2+(yy-.41)**2)*62)
    return mono(v)
bubs=[None]+[bubble(r) for r in range(1,36)]
random.seed(42)
sprites=[(random.uniform(-20,W+20),random.uniform(0,H+100),random.random(),random.uniform(0,6.28)) for _ in range(146)]
def particles(im,t):
    d=ImageDraw.Draw(im,'RGBA')
    for i,(sx,sy,z,p) in enumerate(sprites):
        # Each particle drifts upward, fading out before its next birth.
        age=(t/period+p/math.tau)%1
        phase=math.tau*age
        bx=sx+(5+z*14)*math.sin(phase+p)+age*z*25
        by=(sy-(17+75*z*z)*period*(age-.5)+3*math.sin(p+2*phase))%(H+100)-50
        opacity=ease(.05,1.65,t)*(.57+.27*math.cos(p+2*phase))
        opacity*=ease(0,.14,age)*ease(1,.84,age)
        opacity*=ease(142,251,math.hypot(bx-1184,by-435))
        if bx<685:opacity*=ease(0,85,max(0,415-by,by-642))
        if opacity<.01:continue
        if i%8==0:
            r=round(4+19*z**2)
            stamp(im,(165,235,255),(bx-r,by-r),bubs[r],opacity)
        else:
            r=.55+z**3*1.56
            d.ellipse((bx-r,by-r,bx+r,by+r),fill=(107,224,255,int(225*opacity)))
            if i%13==1:spark(im,0,bx,by,.47*opacity)
def progress(im,t):
    for k,(crop,alpha,(px,py)) in enumerate(logos):
        v=ease(.44+.55*k,1.52+.58*k,t)
        stamp(im,crop,(px,py+round(14*(1-v))),alpha,v)
    q=ease(1.05,1.62,t)
    if q<=0:return
    p=.41*ease(1.13,3.64,t)+.30*ease(2.76,5.68,t)+.29*ease(4.94,7.08,t)
    end=78+round(p*505)
    bar=Image.new('L',(595,68))
    ImageDraw.Draw(bar).rounded_rectangle((35,31,41+end-78,37),3,255)
    stamp(im,(0,144,250),(40,594),blur(bar,8),.66*q)
    d=ImageDraw.Draw(im,'RGBA')
    d.rounded_rectangle((75,625,586,631),3,fill=(11,65,132,int(218*q)))
    d.rounded_rectangle((75,625,end+3,631),3,fill=(12,238,255,int(q*255)))
    spark(im,2,end,628,q)
    spark(im,0,end,628,q)
def frame(t, with_ui=True):
    if t<4.62:
        a=t-trace
        strength=ramp(a/.25)*(1-.51*ramp((a-.28)/.65))
        im=Image.composite(ink,night,mask(strength))
        delta=t-wash
        im=Image.composite(sea,im,mask(ramp(delta/.74)))
        rim=np.exp(-((delta-.29)/.155)**2)*.69+np.exp(-((a-.13)/.105)**2)*.13
        im=ImageChops.add(im,shade(mask(rim),(22,78,109)))
    else:im=sea.copy()
    phase=(t%period)*math.tau/period
    rays=(.5+.5*np.cos(theta*27+phase+np.sin(theta*8-2*phase)))**5
    rays+=.56*(.5+.5*np.cos(theta*60-2*phase+y))**6
    tide=np.sin(x*19+y*13+2*phase+np.sin(x*12-phase))+.73*np.cos(y*33-11*x+phase)
    shimmer=np.exp(-13*tide**2)*(.5+.5*np.sin(13*x+9*y-2*phase))**2
    light=beam*(rays+.22)*ease(1.81,3.42,t)+zone*(.28*shimmer+.14*(1+np.sin(14*x+8*y+2*phase)))*ease(2.3,3.78,t)
    im=ImageChops.add(im,shade(mask(light),(23,58,85)))
    for j,(px,py,b) in enumerate([(1481,104,2.36),(212,123,3.24),(858,85,3.74),(1476,599,4.22),(1330,778,4.86),(692,570,5.31),(1529,267,5.96),(278,239,6.37),(1410,815,6.94)]):
        delta=(t-b+period/2)%period-period/2
        spark(im,1+j%2,px,py,.93*math.exp(-(delta/.21)**2)*ease(1.7,2.35,t))
    particles(im,t)
    if with_ui:
        progress(im,t)
        if t>7.27:im=Image.blend(im,night,ease(7.27,7.96,t))
    return im
if __name__=='__main__':
    cmd=['ffmpeg','-v','error','-y','-f','rawvideo','-pixel_format','rgb24','-video_size','1672x940','-framerate',str(fps),'-i','pipe:0','-vf','scale=1600:900:flags=lanczos:out_color_matrix=bt709,setsar=1','-an','-c:v','libx264','-pix_fmt','yuv420p','-colorspace','bt709','-color_primaries','bt709','-color_trc','bt709','-preset','veryfast','-crf','15','-movflags','+faststart','DeepSeek-Furina.mp4']
    with subprocess.Popen(cmd,stdin=subprocess.PIPE) as proc:
        for i in range(8*fps):
            proc.stdin.write(frame(i/fps).tobytes())
            if i%60==0:print(i,flush=True)
        proc.stdin.close()
        if proc.wait():raise RuntimeError('ffmpeg failed')
