from readmesh import read
from PIL import Image,ImageDraw,ImageFont,ImageFilter
from functools import lru_cache
from pathlib import Path
import numpy as np,ctypes as ct,math,sys,subprocess
folder=Path(sys.argv[1])
lib=ct.CDLL('./render.so')
def ptr(a):return ct.c_void_p(a.ctypes.data)
W,H=1080,1920
navy='#091321'; panel='#142338'; ink='#edf6ff';soft='#a2bad3';orange='#ffb05b';blue='#5ed4ff';mint='#65e6bc'
@lru_cache(None)
def font(size,b):
 return ImageFont.truetype('/usr/share/fonts/opentype/noto/NotoSansCJK-'+('Bold' if b else 'Regular')+'.ttc',size,index=2)
def frame(i,slow):
 im=Image.new('RGB',(W,H),navy);d=ImageDraw.Draw(im)
 def label(x,y,txt,size,col=ink,b=False,anchor='lm'):
  d.text((x,y),txt,col,font=font(size,b),anchor=anchor)
 label(42,42,'KINEVANCE    /    STARTER ARMATURE',25,soft,True)
 label(1038,42,'F %02d   /   71'%i,26,soft,True,'rm')
 label(40,111,title+'  ·  轻击 01',54,ink,True)
 label(1038,111,('斜前方   ·   0.5×' if slow else '侧面   ·   1×'),32,ink,True,'rm')
 deg=-43 if slow else -7
 b=math.radians(deg);s=math.sin(b);c=math.cos(b)
 rot=np.array([[s,0,c],[.06*c,-.998,-.06*s],[.998*c,.06,-.998*s]],np.float32).T
 for j in range(3):
  y=172+j*542
  d.rounded_rectangle((32,y,1048,y+525),23,panel if j<2 else '#122c36')
  for x in range(90,1000,100):d.line((x,y+75,x,y+467),'#213549')
  for k in range(5):
   yy=y+467-95*k;d.line((60,yy,1020,yy),'#63788e' if k==0 else '#23384b',2)
  d.ellipse((328,y+453,752,y+480),'#091522')
  label(64,y+50,['A   '+title,'B   K125  轻击','A + B   混合'][j],33,[blue,orange,mint][j],True)
  stage='准备' if i<12 else '轻击' if i<=55 else '末帧'
  weight='底层' if i<12 or i>=62 else '淡入' if i<15 else '叠加' if i<56 else '淡出'
  label(1012,y+50,['基础动作',stage,weight][j],26,soft,False,'rm')
  vs=np.ascontiguousarray(data[j][i]@rot*(scale*.5)+[450,440,0],np.float32)
  assert vs[:,0].min()>0 and vs[:,0].max()<1800 and vs[:,1].min()>0 and vs[:,1].max()<980
  out=np.zeros((490,900,4),np.uint8)
  lib.paint(900,490,len(t),ptr(vs),ptr(t),ptr(cols[j]),ptr(out))
  obj=Image.fromarray(out)
  im.paste(obj,(90,y+27),obj)
 label(44,1835,'MASK-02   /   头颈随移动',30,ink,True)
 label(1036,1835,'橙  动作     蓝  移动',26,soft,False,'rm')
 d.rounded_rectangle((42,1880,1038,1889),4,'#263950')
 d.rounded_rectangle((42,1880,42+int(996*(i+1)/72),1889),4,mint)
 return im
for key,title,name in [('F','前跑','ForwardRun'),('B','后跑','BackwardRun'),('Jump','跳跃','Jump')]:
 parts=[read(folder/(key+str(j)+'.bin')) for j in range(3)]
 data=[x[0] for x in parts]
 t=np.ascontiguousarray(parts[0][1],np.int32)
 assert all(np.array_equal(t,x[1]) for x in parts)
 y=max(v[:,:,1].max() for v in data)
 scale=min(458,798/(y+.15))
 print(parts[0][2],flush=True)
 for v in data:
  for deg in (-43,-7):
   sn=np.sin(np.radians(deg)); cs=np.cos(np.radians(deg))
   h=v[:,:,1]*.998-.06*(v[:,:,0]*cs-v[:,:,2]*sn)
   scale=min(scale,855/(h.max()+.01),96/max(-h.min(),.01),875/np.max(np.abs(v[:,:,0]*sn+v[:,:,2]*cs)))
 print(key,y,scale,[(round(float(v[:,:,1].min(axis=1).min()),3),round(float(v[:,:,1].min(axis=1).max()),3)) for v in data],flush=True)
 regions=np.fromfile(folder/'regions.bin',np.uint8)
 nt=sum(parts[0][2][:3])
 uv=np.loadtxt(folder/'uv.csv',delimiter=',')
 tex=np.array(Image.open('T_Longsword_Knight.png').convert('RGB'))
 assert len(t)-nt==272
 sample=uv[t[nt:]-len(regions)].mean(1)
 prop=tex[((1-sample[:,1])*len(tex)).astype(int)%len(tex),(sample[:,0]*tex.shape[1]).astype(int)%tex.shape[1]]
 active=np.isin(regions,[1,3])[t[:nt]].sum(axis=1)>=2
 cols=[]
 for act in [np.zeros(nt,bool),np.ones(nt,bool),active]:
  body=np.where(act[:,None],[255,142,48],[62,170,255])
  cols.append(np.ascontiguousarray(np.vstack([body,prop]),np.uint8))
 file='KV-'+name+'-Knight-LightAttack01'
 frame(28,True).resize((405,720),1).save(file+'.png')
 if len(sys.argv)<3:continue
 p=subprocess.Popen(['ffmpeg','-v','error','-y','-f','rawvideo','-s','1080x1920','-r','30','-pix_fmt','rgb24','-i','-','-an','-c:v','libx264','-threads','3','-crf','19','-preset','veryfast','-pix_fmt','yuv420p','-movflags','+faststart',file+'.mp4'],stdin=subprocess.PIPE)
 for slow in (False,True):
  for i in range(72):p.stdin.write(frame(i,slow).tobytes()*(2 if slow else 1))
 p.stdin.close();assert p.wait()==0
