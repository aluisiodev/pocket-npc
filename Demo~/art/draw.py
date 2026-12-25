"""Draws the inn, Mira and the fire of the demo: python3 draw.py ../wwwroot (needs Pillow)."""
from PIL import Image, ImageDraw
import random, math
W,H=256,116
def C(h): return tuple(int(h[i:i+2],16) for i in(1,3,5))+(255,)
OUT=C('#1c1016')
def back():
    im=Image.new('RGBA',(W,H),C('#4a2c22')); d=ImageDraw.Draw(im); r=random.Random(4)
    # plank wall
    for x in range(0,W,16):
        c=['#4b2d23','#472a21','#503126'][ (x//16)%3 ]
        d.rectangle((x,0,x+15,H),fill=C(c)); d.line((x,0,x,H),fill=C('#33201a')); d.line((x+1,0,x+1,H),fill=C('#5a382b'))
        for _ in range(7):
            y=r.randrange(H); l=r.randrange(5,16); gx=x+r.randrange(4,14); d.line((gx,y,gx,y+l),fill=C('#3f251d'))
        if r.random()<.5:
            y=r.randrange(20,70); d.ellipse((x+6,y,x+10,y+5),outline=C('#36211a'))
    # ceiling beam
    d.rectangle((0,0,W,11),fill=C('#2b1914')); d.line((0,11,W,11),fill=OUT); d.line((0,2,W,2),fill=C('#3b241c'))
    for x in(0,90,170,248):
        d.rectangle((x,12,x+8,H),fill=C('#33201a')); d.line((x,12,x,H),fill=OUT); d.line((x+8,12,x+8,H),fill=OUT); d.line((x+2,12,x+2,H),fill=C('#452b21'))
    # window: night, mountain, moon
    wx,wy=192,20
    d.rectangle((wx-3,wy-3,wx+47,wy+43),fill=OUT); d.rectangle((wx-2,wy-2,wx+46,wy+42),fill=C('#6d4530'))
    d.rectangle((wx,wy,wx+44,wy+40),fill=C('#1b2547')); d.rectangle((wx,wy+20,wx+44,wy+40),fill=C('#263462'))
    for _ in range(16): im.putpixel((wx+r.randrange(45),wy+r.randrange(18)),C('#c9d6f2'))
    d.ellipse((wx+31,wy+4,wx+39,wy+12),fill=C('#f3e3b0')); d.ellipse((wx+29,wy+3,wx+36,wy+10),fill=C('#1b2547'))
    d.polygon([(wx,wy+36),(wx+10,wy+22),(wx+16,wy+27),(wx+25,wy+13),(wx+36,wy+30),(wx+44,wy+25),(wx+44,wy+40),(wx,wy+40)],fill=C('#111a33'))
    d.polygon([(wx+25,wy+13),(wx+21,wy+19),(wx+24,wy+18),(wx+26,wy+20),(wx+29,wy+19)],fill=C('#a9b9d6'))
    for i,(x,y) in enumerate(((26,11),(27,9),(26,7),(28,5),(29,4))): im.putpixel((wx+x,wy+y),C('#6b5a78'))
    im.putpixel((wx+25,wy+12),C('#ff9b54')); im.putpixel((wx+26,wy+12),C('#ffd27a'))
    d.rectangle((wx+21,wy,wx+23,wy+40),fill=C('#6d4530')); d.rectangle((wx,wy+19,wx+44,wy+21),fill=C('#6d4530'))
    d.line((wx+21,wy,wx+21,wy+40),fill=C('#8a5a3c')); d.line((wx,wy+19,wx+44,wy+19),fill=C('#8a5a3c'))
    d.rectangle((wx-6,wy+43,wx+50,wy+46),fill=C('#8a5a3c')); d.rectangle((wx-6,wy+46,wx+50,wy+46),fill=OUT)
    # candle on the sill
    d.rectangle((wx+4,wy+36,wx+7,wy+42),fill=C('#f0e2c0')); im.putpixel((wx+5,wy+35),OUT); d.rectangle((wx+5,wy+32,wx+6,wy+34),fill=C('#ffd27a'))
    # shelves with bottles behind Mira
    cols=['#5fa06a','#b5523f','#c9913f','#5877a8','#8a5a86','#d8c08a']
    for sy in(38,62):
        x=100
        while x<164:
            k=r.randrange(4); c=C(cols[r.randrange(6)]); 
            if k==0: # bottle
                d.rectangle((x,sy-11,x+5,sy-1),fill=c); d.rectangle((x+2,sy-15,x+3,sy-11),fill=c); d.rectangle((x+2,sy-16,x+3,sy-16),fill=C('#d8b98a')); d.line((x+1,sy-9,x+1,sy-4),fill=C('#ffffff')[:3]+(255,)); x+=8
            elif k==1: # jar
                d.rectangle((x,sy-8,x+7,sy-1),fill=c); d.rectangle((x-0,sy-10,x+7,sy-9),fill=C('#d8b98a')); d.line((x+1,sy-6,x+1,sy-3),fill=C('#f4ead0')); x+=10
            elif k==2: # mug
                d.rectangle((x,sy-7,x+5,sy-1),fill=C('#a9764c')); d.line((x,sy-5,x+5,sy-5),fill=C('#6a6e78')); d.rectangle((x+6,sy-6,x+7,sy-3),outline=C('#a9764c')); x+=10
            else: # plate
                d.ellipse((x,sy-11,x+9,sy-1),fill=C('#cdbfa4'),outline=C('#8f8068')); x+=12
        d.rectangle((99,sy,169,sy+2),fill=C('#8a5a3c')); d.line((99,sy+3,169,sy+3),fill=OUT); d.line((99,sy,169,sy),fill=C('#a8744c'))
    # fireplace on the left
    d.rectangle((14,30,82,H),fill=OUT)
    for y in range(31,H,8):
        off=(y//8%2)*7
        for x in range(8+off-14,82,14):
            a=max(15,x);b=min(81,x+12)
            if b>a: d.rectangle((a,y,b,y+6),fill=C(['#7b7480','#6d6672','#878090','#746d7a'][r.randrange(4)])); d.line((a,y,b,y),fill=C('#98919f'))
    d.rectangle((10,26,86,31),fill=C('#8a5a3c'),outline=OUT); d.line((11,27,85,27),fill=C('#a8744c'))
    d.pieslice((25,50,71,96),180,360,fill=OUT); d.rectangle((25,73,71,H),fill=OUT)
    d.pieslice((27,52,69,94),180,360,fill=C('#2a1210')); d.rectangle((27,73,69,H),fill=C('#2a1210'))
    # mantel things
    d.rectangle((18,17,24,25),fill=C('#5877a8'),outline=OUT); d.ellipse((66,13,78,25),fill=C('#c9913f'),outline=OUT); d.ellipse((69,16,75,22),fill=C('#f3e3b0')); d.line((72,19,72,17),fill=OUT); d.line((72,19,74,19),fill=OUT)
    d.rectangle((40,20,48,25),fill=C('#b5523f'),outline=OUT); d.rectangle((41,15,50,19),fill=C('#5fa06a'),outline=OUT)
    # pot hanging
    d.line((48,53,48,66),fill=C('#6a6e78')); d.arc((38,62,58,80),180,360,fill=C('#6a6e78'))
    d.chord((37,62,59,86),0,180,fill=C('#33343f'),outline=OUT); d.rectangle((36,72,60,75),fill=C('#4a4b58'),outline=OUT)
    # lantern (the Last Lantern)
    x=182
    d.line((x,12,x,20),fill=C('#6a6e78')); d.polygon([(x-5,25),(x+5,25),(x+2,20),(x-2,20)],fill=C('#c9913f'),outline=OUT)
    d.rectangle((x-5,25,x+5,37),fill=C('#ffd27a'),outline=OUT); d.rectangle((x-2,28,x+2,35),fill=C('#fff4c8')); d.rectangle((x-6,37,x+6,39),fill=C('#c9913f'),outline=OUT)
    return im
def glow(im,cx,cy,R,col,a):
    px=im.load()
    for y in range(H):
        for x in range(W):
            t=1-math.hypot(x-cx,(y-cy)*1.1)/R
            if t<=0: continue
            lv=t*4+((x+y)%2)*.5   # steps with dither, like old games
            k=int(lv)/4*a
            p=px[x,y]; px[x,y]=tuple(int(p[i]*(1-k)+min(255,p[i]*1.1+col[i]*.55)*k) for i in range(3))+(255,)
def mira(im,m):
    d=ImageDraw.Draw(im); X=134
    sk,sh,hi=C('#e8b48c'),C('#c98a66'),C('#f6cfa8'); hr,hd,hl=C('#9c4526'),C('#6e2c1c'),C('#c2633a')
    dr,dd=C('#3f7a5a'),C('#2c5a44'); ap,as_=C('#efe3c6'),C('#cdbb95')
    def E(x0,y0,x1,y1,f,o=None): d.ellipse((X+x0,y0,X+x1,y1),fill=f,outline=o)
    def Rr(x0,y0,x1,y1,f,o=None): d.rectangle((X+x0,y0,X+x1,y1),fill=f,outline=o)
    # body
    d.polygon([(X-9,66),(X+9,66),(X+22,72),(X+27,100),(X-27,100),(X-22,72)],fill=dr,outline=OUT)
    d.polygon([(X-22,73),(X-16,72),(X-14,100),(X-26,100)],fill=dd)
    d.line((X-23,72,X-27,100),fill=OUT)
    Rr(-11,76,11,100,ap); Rr(-11,76,-8,100,as_); d.line((X-10,75,X-7,67),fill=ap,width=2); d.line((X+10,75,X+7,67),fill=ap,width=2)
    # neck, collar
    Rr(-4,58,4,68,sh); d.polygon([(X-8,66),(X-3,66),(X,71),(X+3,66),(X+8,66),(X+3,74),(X-3,74)],fill=C('#f7efd9'),outline=C('#cdbb95'))
    # bun and hair behind
    E(-8,15,8,29,hr,OUT); E(-5,17,2,22,hl)
    E(-19,23,19,64,OUT); E(-18,24,18,63,hr)
    # face
    E(-14,29,14,63,sk); E(-14,31,-9,59,sh); E(-12,31,14,62,sk)
    # ears + earrings
    Rr(-16,45,-14,50,sh); Rr(14,45,16,50,sk); Rr(-16,51,-15,52,C('#ffd27a')); Rr(15,51,16,52,C('#ffd27a'))
    # fringe parted in the middle
    d.polygon([(X-17,46),(X-17,33),(X-9,25),(X+2,26),(X-5,35),(X-12,39),(X-14,47)],fill=hr); d.polygon([(X+17,46),(X+17,33),(X+9,25),(X-1,26),(X+5,34),(X+12,39),(X+14,47)],fill=hr)
    d.line((X-12,30,X-4,27),fill=hl); d.line((X+6,28,X+13,34),fill=hl); d.line((X+1,27,X-3,33),fill=hd)
    # headscarf
    d.polygon([(X-18,34),(X-14,25),(X-6,21),(X+6,21),(X+14,25),(X+18,34),(X+13,29),(X+5,26),(X-5,26),(X-13,29)],fill=C('#c8553d'),outline=OUT)
    for x,y in((-11,26),(-4,23),(4,23),(11,26)): d.point((X+x,y),fill=C('#f3e3b0'))
    # brows, eyes
    ey=45
    if m=='happy':
        for s in(-1,1):
            for a,b in((-3,1),(-2,0),(-1,-1),(0,-1),(1,-1),(2,0),(3,1)): d.point((X+s*7+a,ey+b),fill=OUT)
    elif m=='blink':
        for s in(-1,1): d.line((X+s*7-3,ey+1,X+s*7+3,ey+1),fill=OUT)
    else:
        for s in(-1,1):
            x=s*7; Rr(x-3,ey-3,x+3,ey+3,C('#fbf6ea')); d.line((X+x-3,ey-4,X+x+3,ey-4),fill=OUT)
            Rr(x-1,ey-3,x+2,ey+3,C('#4f7a43')); Rr(x,ey-1,x+1,ey+2,OUT); d.point((X+x-1,ey-2),fill=C('#ffffff')); d.point((X+x+s*4,ey-3),fill=OUT)
    by=38
    if m in('normal','blink'): d.line((X-10,by+1,X-5,by),fill=hd);d.line((X+5,by,X+10,by+1),fill=hd)
    if m=='happy': d.line((X-10,by,X-5,by-1),fill=hd);d.line((X+5,by-1,X+10,by),fill=hd)
    if m in('sad','worried'): d.line((X-10,by+2,X-5,by-1),fill=hd);d.line((X+5,by-1,X+10,by+2),fill=hd)
    if m=='angry': d.line((X-10,by-1,X-4,by+2),fill=hd,width=2);d.line((X+4,by+2,X+10,by-1),fill=hd,width=2)
    # nose, cheeks, freckles
    d.line((X+1,48,X+1,51),fill=sh); d.point((X,52),fill=sh); d.point((X+1,52),fill=sh)
    for s in(-1,1): Rr(s*10-2,51,s*10+1,53,C('#e8937a'))
    for x,y in((-6,51),(-4,52),(5,51),(7,52)): d.point((X+x,y),fill=sh)
    lip=C('#a8402f')
    if m in('normal','blink'): d.line((X-3,57,X+3,57),fill=lip);d.point((X-4,56),fill=lip);d.point((X+4,56),fill=lip)
    if m=='happy': d.chord((X-5,52,X+5,60),0,180,fill=lip); d.line((X-3,57,X+3,57),fill=C('#fbf6ea'))
    if m=='sad': d.line((X-3,57,X+3,57),fill=lip);d.point((X-4,58),fill=lip);d.point((X+4,58),fill=lip)
    if m=='worried': Rr(-2,56,2,58,lip)
    if m=='angry': d.line((X-3,57,X+4,56),fill=lip)
    # arm with the soup spoon
    d.polygon([(X+20,72),(X+27,76),(X+33,90),(X+27,94),(X+18,84)],fill=dr,outline=OUT)
    d.polygon([(X+27,93),(X+33,89),(X+36,83),(X+32,80),(X+28,84)],fill=sk,outline=OUT)
    d.line((X+34,86,X+34,56),fill=OUT,width=3); d.line((X+34,86,X+34,56),fill=C('#b98455')); E(30,46,38,58,C('#b98455'),OUT); E(32,48,36,55,C('#8a5a3c')); Rr(32,81,36,85,sk)
def front(im):
    d=ImageDraw.Draw(im); y=94
    d.rectangle((0,y,W,H),fill=C('#5f3a27')); d.rectangle((0,y,W,y+5),fill=C('#a8744c')); d.line((0,y,W,y),fill=C('#c99364')); d.line((0,y-1,W,y-1),fill=OUT); d.line((0,y+6,W,y+6),fill=OUT)
    for x in range(-6,W,32): d.rectangle((x+3,y+10,x+28,H),outline=C('#472a1d')); d.line((x+4,y+11,x+27,y+11),fill=C('#7a4d35')); d.line((x+4,y+11,x+4,H),fill=C('#7a4d35'))
    # soup bowl
    d.chord((86,82,108,102),0,180,fill=C('#c9b48c'),outline=OUT); d.ellipse((86,88,108,95),fill=C('#d98a3d'),outline=OUT); d.point((94,91),fill=C('#7bbf6a')); d.point((100,92),fill=C('#7bbf6a')); d.point((97,90),fill=C('#f3e3b0'))
    # mugs
    for x in(207,):
        d.rectangle((x,82,x+11,97),fill=C('#a9764c'),outline=OUT); d.line((x+3,83,x+3,96),fill=C('#8a5a3c')); d.line((x+7,83,x+7,96),fill=C('#8a5a3c')); d.rectangle((x+1,87,x+10,88),fill=C('#8d93a3')); d.rectangle((x+11,86,x+15,93),outline=OUT); d.ellipse((x-1,78,x+12,85),fill=C('#f7efd9'),outline=OUT)
    # bread
    d.ellipse((222,86,248,99),fill=C('#c98a45'),outline=OUT); d.rectangle((222,95,248,99),fill=C('#a8744c')); d.line((222,94,248,94),fill=OUT)
    d.arc((224,87,246,99),200,340,fill=C('#e6b26a'))
    for x in(229,235,241): d.line((x,88,x-2,92),fill=C('#f0cf95'))
def fire(k):
    im=Image.new('RGBA',(44,30),(0,0,0,0)); d=ImageDraw.Draw(im); r=random.Random(k*7+1)
    for c,s in(('#c8452f',1.),('#ff9b54',.72),('#ffd27a',.42)):
        for x in range(44):
            u=(x-21.5)/21; h=(1-u*u)*22*s*(.72+.28*math.sin(x*.9+k*2.1)+r.random()*.18)*(1 if abs(u)<s else 0)
            if h>1: d.line((x,24-int(h),x,25),fill=C(c))
    d.rounded_rectangle((5,23,38,28),2,fill=C('#5f3a27'),outline=OUT); d.line((8,25,34,25),fill=C('#a8744c'))
    return im
B=back(); glow(B,48,88,120,(255,140,60),.55); glow(B,182,31,62,(255,190,90),.5); glow(B,197,54,22,(255,190,90),.35)
import sys
o=sys.argv[1]
for m in('normal','happy','sad','worried','angry','blink'):
    im=B.copy(); mira(im,m); front(im); im.convert('RGB').save(f'{o}/mira-{m}.png',optimize=True)
st=Image.new('RGBA',(44*4,30))
for k in range(4): st.paste(fire(k),(44*k,0))
st.save(f'{o}/fire.png')
