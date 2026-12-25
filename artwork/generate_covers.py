#!/usr/bin/env python3
"""Original, editable retro cover illustrations for radioPod.
Requires Inkscape and Pillow for the offline JPEG bundle; SVG is the source.
No remote artwork, brand logos, or commercial recordings are used.
"""
from pathlib import Path
import argparse, html, io, math, os, random, struct, subprocess, tempfile, zipfile, gzip
from concurrent.futures import ThreadPoolExecutor

ROOT = Path(__file__).resolve().parents[1]
SVG_DIR = ROOT / "artwork" / "fallback-covers"
PACK = ROOT / "src" / "assets" / "fallback-covers.gz"
# key, slug, headline, subhead, dark / paper / accent / second accent
GENRES = [
 ("爵士","jazz","JAZZ","AFTER HOURS",("#101f37","#f3e4bd","#ce933e","#477a85")),
 ("古典","classical","CLASSICAL","CHAMBER SERIES",("#37242c","#f4e4c5","#b57755","#976b7d")),
 ("低保真","lofi","LO-FI","RAINY ROOM",("#3b354c","#e9c8b3","#8e8fb8","#d17b78")),
 ("氛围","ambient","AMBIENT","SOFT ORBITS",("#101e32","#dbe8dc","#537a84","#8baaab")),
 ("轻松","chill","CHILL","SLOW SUNSET",("#244a50","#f9e5bc","#f1a459","#93b6a0")),
 ("蓝调","blues","BLUES","BLUE HOUR",("#132943","#ecdec4","#5f8ca0","#c67b4f")),
 ("嘻哈","hiphop","HIP HOP","THE BREAKS",("#282438","#fff1cc","#eb773d","#867be9")),
 ("灵魂与 R&B","soul","SOUL / R&B","VELVET SOUNDS",("#48283a","#f2cf9d","#be6d49","#a02950")),
 ("金属","metal","METAL","IRON & THUNDER",("#171d23","#e4e0d5","#a63e36","#666f79")),
 ("独立与另类","indie","INDIE","CUT & PASTE",("#343e34","#f0e5c9","#a4b180","#d58362")),
 ("摇滚","rock","ROCK","AMPLIFIED",("#242427","#f1e4c5","#b5403a","#dd9d43")),
 ("浩室","house","HOUSE","AFTER DARK",("#1b2138","#f3e9c8","#a7d453","#df77ac")),
 ("电子","electronic","ELECTRONIC","CIRCUIT MUSIC",("#142a38","#e1ecdb","#42b4bb","#ef8199")),
 ("乡村","country","COUNTRY","OPEN HIGHWAY",("#56402f","#f6ddaf","#c47745","#6c9585")),
 ("民谣","folk","FOLK","FIELD NOTES",("#344639","#f5e7c8","#a3ad72","#c27b52")),
 ("雷鬼","reggae","REGGAE","ISLAND GROOVE",("#173e34","#f2e6b8","#d6a83f","#c85e4e")),
 ("拉丁","latin","LATIN","RITMO",("#352b45","#faebc7","#e87d56","#3ba8a0")),
 ("影视与游戏","soundtracks","SOUNDTRACKS","SCENES & WORLDS",("#162339","#d7e3e2","#7a8fbc","#efad69")),
 ("日韩流行","jkpop","J / K POP","NEON DAYS",("#4b4764","#f7e1e9","#ef99b7","#9bc9df")),
 ("华语流行","cpop","C-POP","CITY MOON",("#263c45","#f5e4ca","#c65750","#8fb5a3")),
 ("复古金曲","oldies","OLDIES","GOLDEN YEARS",("#344753","#f1dab1","#d08349","#9bb8ae")),
 ("世界音乐","world","WORLD","MANY HORIZONS",("#40364a","#f4dfb4","#d78f4d","#6da7a0")),
 ("节日","holiday","HOLIDAY","WINTER LIGHTS",("#21413c","#f6e5c9","#b94045","#d9ad63")),
 ("流行","pop","POP","BRIGHT SIGNALS",("#42384c","#f8e4c4","#e9866a","#679ecc")),
 ("福音与宗教","faith","FAITH","RAYS OF LIGHT",("#352f55","#f7e4c0","#d5a64c","#8f9ebd")),
 ("资讯与谈话","talk","ON AIR","RADIO & TALK",("#192e40","#e6e1cf","#bc534c","#688b9c")),
 ("综合音乐","variety","VARIETY","MIXED TAPE",("#3c4149","#f4e4c1","#d58b56","#85a59a")),
 ("其他 · 待标注","unclassified","RADIO","OPEN FREQUENCIES",("#24363b","#e5dabe","#86b1ab","#c88155")),
]
# The existing directory has 27 named classifications plus unclassified.
# All artwork uses a 512 px viewBox and keeps the main motif well inside the sleeve.
def rect(x,y,w,h,f,rx=0,opacity=1):
    return f'<rect x="{x}" y="{y}" width="{w}" height="{h}" rx="{rx}" fill="{f}" opacity="{opacity}"/>'
def circle(x,y,r,f,stroke="none",sw=1):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="{f}" stroke="{stroke}" stroke-width="{sw}"/>'
def ellipse(x,y,rx,ry,f,stroke="none",sw=1):
    return f'<ellipse cx="{x}" cy="{y}" rx="{rx}" ry="{ry}" fill="{f}" stroke="{stroke}" stroke-width="{sw}"/>'
def path(d,f="none",s="none",w=1):
    return f'<path d="{d}" fill="{f}" stroke="{s}" stroke-width="{w}" stroke-linecap="round" stroke-linejoin="round"/>'
def line(x1,y1,x2,y2,s,w=1):
    return path(f"M{x1} {y1}L{x2} {y2}","none",s,w)
def poly(points,f,s="none",w=1):return f'<polygon points="{points}" fill="{f}" stroke="{s}" stroke-width="{w}" stroke-linejoin="round"/>'
def group(body,transform="",opacity=1):return f'<g transform="{transform}" opacity="{opacity}">{body}</g>'
def text(x,y,label,color,size=20,font="DejaVu Sans",weight=600,spacing=1,anchor="start"):
    return f'<text x="{x}" y="{y}" font-family="{font}" font-size="{size}" font-weight="{weight}" letter-spacing="{spacing}" text-anchor="{anchor}" fill="{color}">{html.escape(label)}</text>'
def record(x,y,r,dark,paper,a,b):
    return circle(x,y,r,dark)+''.join(circle(x,y,r*i/11,"none",paper,1.1) for i in range(3,11))+circle(x,y,r*.30,a)+circle(x,y,r*.11,b)+circle(x,y,r*.035,dark)
def star(cx,cy,r,n,f,inner=.37):
    return poly(" ".join(f"{cx+math.cos(-math.pi/2+i*math.pi/n)*r*(1 if i%2==0 else inner):.2f},{cy+math.sin(-math.pi/2+i*math.pi/n)*r*(1 if i%2==0 else inner):.2f}" for i in range(n*2)),f)
def note(cx,cy,s,f):
    return group(ellipse(0,40,23,14,f)+path("M21 40V-38L65 -48V-29L29 -19V40",f)+ellipse(45,26,22,14,f)+rect(64,-48,9,75,f),f"translate({cx} {cy}) scale({s})")
def guitar(d,p,a,b,electric=False):
    # Stylized instrument body with neck, bridge and sound hole/pickups.
    body=path("M249 185C217 162 173 183 175 220C176 241 200 247 182 268C148 309 159 355 213 371C266 384 313 356 314 308C315 278 285 262 293 239C305 201 277 176 249 185Z",a,d,5)
    if electric:body=path("M246 205L206 172L191 235C143 243 147 312 182 343C216 373 276 365 297 329L313 274L278 253L287 207L261 224Z",a,d,5)
    body+=rect(236,92,18,172,b,4)+rect(230,71,30,50,b,6)
    body+=circle(246,270,26,d)+rect(218,321,55,11,d,3)
    if electric:body+=rect(229,250,36,12,p,2)+rect(229,281,36,12,p,2)
    for ix in range(6):
        body+=line(238+ix*2.5,85,225+ix*7,326,p,.9)
    for y in range(122,228,17):body+=line(236,y,254,y,d,1)
    return group(body,"rotate(26 245 220)")
def microphone(d,p,a,b):
    top=rect(216,115,80,135,a,40)+rect(226,125,60,108,d,30)
    top+=''.join(line(231,y,281,y,p,2.1) for y in range(143,218,12))
    return top+path("M196 203V223A60 60 0 0 0 316 223V203M256 283V351M208 351H304","none",b,13)
def landscape(d,p,a,b,sun=True):
    return (circle(358,151,64,a) if sun else "")+poly("0,327 102,173 208,311 297,213 416,319 512,256 512,512 0,512",b)+poly("0,386 123,282 249,388 328,303 512,392 512,512 0,512",d)

def motif(slug,d,p,a,b,v):
    # Each genre is separately composed, not a generic recolored waveform.
    if slug=="jazz":
        art=circle(332,222,114,a)+circle(332,222,82,d)+circle(332,222,59,b)
        art+=path("M198 112C198 171 172 182 170 217V296Q170 344 226 344Q284 344 282 285V228L242 227V284Q242 307 221 306Q202 304 203 286V216Q203 187 227 170L252 140", "none",p,26)
        art+=poly("229,218 294,218 310,251 217,251",p)
        art+=''.join(circle(199+i*5,202+i*18,5,d) for i in range(5))
        return art+line(98,310,395,98,b,5)+circle(98,310,9,a)
    if slug=="classical":
        art=ellipse(256,253,158,158,"none",a,2)+ellipse(256,253,143,143,"none",b,2)
        for x in (128,384):art+=path(f"M{x} 333Q{x-35} 240 {x} 152Q{x+36} 240 {x} 333","none",a,3)
        violin=path("M256 180C289 165 312 190 287 220C269 241 301 247 305 280C313 336 260 362 256 362C214 359 197 328 207 286C217 249 241 242 224 220C199 189 224 167 256 180Z",a,p,3)
        violin+=rect(245,83,22,170,b,4)+circle(256,81,19,a,p,3)+path("M251 264L245 320H267L261 264",d)+rect(227,280,58,8,p)
        violin+=path("M228 232Q212 251 226 270M284 232Q299 251 285 270","none",d,5)
        violin+=''.join(line(x,83,x,320,p,1.3) for x in (249,254,259,264))
        return art+group(violin,"rotate(-17 256 220)")+line(362,115,193,384,p,5)
    if slug=="lofi":
        art=rect(67,104,378,250,b,16)+rect(89,123,334,205,d,9)
        art+=circle(334,177,37,a)+poly("89,274 146,211 160,211 183,255 227,191 262,274 304,241 333,277 392,220 423,245 423,328 89,328",b)
        for x in range(111,420,44):art+=line(x,136,x-18,181,p,3)
        art+=line(256,125,256,328,a,10)+line(91,226,419,226,a,8)
        cassette=rect(145,267,222,107,a,8)+rect(165,287,182,54,d,8)+circle(198,314,20,p)+circle(310,314,20,p)+circle(198,314,8,b)+circle(310,314,8,b)+rect(225,307,58,13,p,2)+poly("206,349 308,349 319,367 195,367",b)
        return art+group(cassette,"rotate(-7 256 319)")
    if slug=="ambient":
        art=circle(298,196,100,b)+circle(298,196,76,a)+circle(298,196,55,p)
        art+=ellipse(295,198,175,42,"none",p,3)
        art+=group(ellipse(291,197,169,43,"none",b,4),"rotate(-28 291 197)")
        art+=landscape(d,p,a,b,False)
        for i in range(12):art+=circle(80+(i*79)%355,112+(i*37)%143,2+i%3,p)
        return art+path("M0 366Q150 270 290 367T512 366","none",a,3)
    if slug=="chill":
        art=circle(260,215,112,a)
        for i in range(6):art+=path(f"M48 {271+i*18}Q124 {254+i*18} 207 {271+i*18}T464 {271+i*18}","none",p,5)
        art+=path("M113 370Q183 242 178 159","none",d,15)
        for ang in (-68,-37,-8,26,62):
            art+=group(path("M178 159Q105 110 50 153Q108 122 178 159",d),f"rotate({ang} 178 159)")
        return art+circle(382,154,28,b)
    if slug=="blues":
        art=rect(83,119,346,248,b,9)+poly("83,367 260,224 429,367",d)
        art+=path("M373 365V142H302","none",p,9)+circle(299,152,21,a)
        art+=path("M180 141C152 188 154 264 152 329","none",a,5)
        return art+group(guitar(d,p,a,b),"translate(-20 10) scale(.93)")
    if slug=="hiphop":
        art=group(rect(73,120,366,248,a,15)+rect(88,136,336,216,d,11)+record(210,242,96,d,p,b,a)+rect(357,161,38,11,p,3)+path("M376 178V232L305 288","none",p,10)+circle(307,290,12,b),"rotate(-9 256 244)")
        art+=star(403,320,48,7,b)+rect(78,349,180,11,p,2)
        return art
    if slug=="soul":
        art=''.join(circle(256,235,r,"none",a,6) for r in (50,86,122,158))
        art+=star(125,139,27,4,p)+star(392,323,40,4,p)
        art+=group(microphone(d,p,a,b),"rotate(-12 256 240)")
        return art
    if slug=="metal":
        art=poly("64,378 159,159 203,224 257,101 303,220 350,147 448,378",b)
        art+=poly("130,378 206,237 240,283 286,188 370,378",d)
        art+=poly("306,69 203,235 273,224 215,385 367,189 293,203",a,p,3)
        art+=path("M90 371L421 371M126 350L391 350","none",p,3)
        return art
    if slug=="indie":
        art=group(rect(81,121,317,232,p,2),"rotate(-9 240 240)")
        art+=group(rect(130,134,238,245,b,2),"rotate(13 249 252)")
        art+=group(circle(239,242,99,a)+rect(181,180,117,117,d),"rotate(-17 239 242)")
        art+=group(guitar(d,p,a,b,True),"translate(68 52) scale(.69)")
        return art+rect(92,334,192,19,p,2)+line(113,344,258,344,b,3)
    if slug=="rock":
        art=star(256,248,194,12,a,.70)+star(256,248,128,12,b,.60)
        art+=guitar(d,p,a,b,True)
        art+=group(poly("51,92 128,128 105,140 148,197 63,161 85,150",p),"rotate(-7 100 145)")
        return art
    if slug=="house":
        art=''
        for y in range(4):
            for x in range(5):
                X=69+x*76;Y=115+y*63
                art+=rect(X,Y,64,52,(a,b,p,d)[(x+y*2+v)%4],7)
                if (x+y)%2==0:art+=circle(X+32,Y+26,16,d)
        art+=group(rect(168,193,176,110,d,6)+circle(212,249,28,a)+circle(300,249,28,b)+rect(245,230,22,38,p,4),"rotate(-8 256 248)")
        return art
    if slug=="electronic":
        art=rect(62,112,388,251,b,14)+rect(80,129,352,219,d,10)
        for x in range(111,431,53):art+=line(x,143,x,337,b,1.6)
        for y in range(154,337,38):art+=line(89,y,421,y,b,1.6)
        for i in range(24):
            x=92+i*14;h=17+int(abs(math.sin(i*.68+v)*math.cos(i*.24))*91)
            art+=rect(x,240-h,7,h*2,a,2)
        art+=path("M93 252L143 252L163 189L197 306L232 217L255 260L296 155L338 307L366 242L420 242","none",p,3)
        return art
    if slug=="country":
        art=circle(355,173,65,a)+poly("0,302 104,214 191,278 303,175 435,291 512,223 512,388 0,388",b)
        art+=poly("0,378 174,290 334,326 512,288 512,398 0,398",a)
        art+=poly("204,398 253,288 277,288 331,398",d)+path("M267 304L276 333M282 350L289 373","none",p,4)
        return art+group(guitar(d,p,b,a),"translate(-11 50) scale(.76)")
    if slug=="folk":
        art=circle(256,240,143,p)
        art+=group(guitar(d,p,a,b),"translate(20 36) scale(.82)")
        for side in (0,1):
            branch=path("M103 363Q98 237 132 135","none",b,5)
            for j in range(5):
                y=170+j*39;x=125-j*4
                branch+=ellipse(x-15,y,10,27,b)+group(ellipse(x+18,y+10,12,25,a),f"rotate(40 {x+18} {y+10})")
            art+=group(branch,"" if side==0 else "translate(512 0) scale(-1 1)")
        return art
    if slug=="reggae":
        art=rect(63,115,386,254,a,8)+rect(76,130,360,78,b,4)+rect(76,208,360,73,d)+rect(76,281,360,72,p,4)
        for x in (150,362):
            art+=rect(x-58,162,116,169,d,10)+circle(x,218,38,p)+circle(x,218,27,b)+circle(x,288,26,a)+circle(x,288,11,b)
        art+=path("M256 356Q257 242 282 161","none",d,8)
        for ang in (-75,-38,0,35,70):art+=group(path("M282 160Q211 129 178 164Q229 153 282 160",d),f"rotate({ang} 282 160)")
        return art
    if slug=="latin":
        art=star(256,246,175,13,a,.77)
        for x,y,scale,rot,color in [(160,180,.94,-12,b),(296,156,1.04,13,p)]:
            drum=path("M-58 0L-36 159Q0 179 36 159L58 0Z",color,d,5)+ellipse(0,0,58,20,a,d,5)+ellipse(0,0,42,12,p)
            for t in (-30,0,30):drum+=line(t,15,t*.64,151,d,3)
            art+=group(drum,f"translate({x} {y}) rotate({rot}) scale({scale})")
        return art+note(391,137,.56,p)
    if slug=="soundtracks":
        art=rect(61,111,390,258,d,9)+rect(85,135,342,210,b,2)
        art+=circle(344,181,34,a)+poly("85,316 165,194 230,278 282,216 427,328 427,345 85,345",d)
        art+=rect(253,243,30,33,p)+rect(242,276,52,37,p)+rect(234,271,12,24,a)+rect(294,271,12,24,a)
        for x in range(76,440,39):art+=rect(x,118,22,10,p,2)+rect(x,352,22,10,p,2)
        return art
    if slug=="jkpop":
        art=circle(260,245,138,b)+circle(260,245,110,a)
        heart=path("M256 321C166 267 154 215 184 184Q224 151 256 197Q289 151 329 184C358 215 346 267 256 321Z",p,d,4)
        art+=heart+star(109,162,39,4,p)+star(406,266,44,4,b)+star(377,133,21,4,p)+circle(122,315,21,a)
        return art+ellipse(256,241,171,51,"none",d,3)
    if slug=="cpop":
        art=circle(318,184,88,a)
        art+=poly("0,337 81,235 114,235 114,293 162,220 207,220 207,318 245,280 276,280 276,203 302,203 302,168 319,168 319,203 337,203 337,313 383,252 420,252 420,313 468,282 512,307 512,398 0,398",b)
        art+=path("M63 351Q149 309 250 351T449 351","none",p,3)+path("M76 365Q174 335 265 365T439 365","none",a,5)
        art+=path("M76 161Q134 124 196 161M98 178Q146 149 179 178","none",p,6)
        return art
    if slug=="oldies":
        art=group(rect(89,116,334,253,a,12)+rect(103,130,306,225,p,9)+record(210,243,97,d,p,a,b)+path("M386 154V226L305 272","none",d,12)+circle(306,272,12,a)+rect(345,308,45,19,b,3),"rotate(8 256 243)")
        art+=star(99,126,38,4,p)
        return art
    if slug=="world":
        art=circle(256,237,133,b,p,5)
        art+=ellipse(256,237,76,133,"none",d,4)+ellipse(256,237,30,133,"none",d,3)
        art+=''.join(ellipse(256,237,133,y,"none",d,3) for y in (37,83))
        for i in range(12):
            ang=math.pi*2*i/12;X=256+math.cos(ang)*171;Y=237+math.sin(ang)*171
            art+=group(poly("-14,0 0,-14 14,0 0,14",a),f"translate({X:.1f} {Y:.1f}) rotate({i*30})")
        return art+note(226,216,.65,p)
    if slug=="holiday":
        art=circle(347,163,63,a)
        art+=poly("256,99 177,225 212,225 141,303 195,303 123,367 389,367 315,303 371,303 300,225 335,225",b,p,4)
        art+=star(256,121,27,5,a,.47)
        for i in range(14):art+=circle(94+(i*83)%332,122+(i*53)%242,3+i%4,p)
        return art+''.join(circle(211+(i*47)%103,229+i*11,7,a if i%2 else p) for i in range(10))
    if slug=="pop":
        art=star(256,246,179,10,a,.63)+circle(256,246,103,b)+star(256,246,87,8,p,.60)
        art+=circle(256,246,39,d)+note(242,238,.55,p)
        art+=circle(100,134,25,b)+circle(411,349,30,a)+star(391,141,39,4,p)
        return art
    if slug=="faith":
        art=path("M118 370V230Q118 127 256 91Q394 127 394 230V370Z",b,p,5)
        for i in range(15):
            x=125+i*19
            art+=poly(f"256,233 {x},369 {x+12},369",a if i%2==0 else p)
        art+=circle(256,233,51,a,p,3)+star(256,233,34,8,p,.68)
        art+=path("M256 94V370M118 233H394","none",d,5)
        return art
    if slug=="talk":
        art=rect(68,117,376,248,b,9)
        art+=microphone(d,p,a,p)
        for r in (68,95,123):
            art+=path(f"M{256-r} 178A{r} {r} 0 0 0 {256-r} 294","none",a,4)+path(f"M{256+r} 178A{r} {r} 0 0 1 {256+r} 294","none",a,4)
        return art+line(95,337,175,337,d,4)+line(339,337,419,337,d,4)
    if slug=="variety":
        art=rect(68,110,376,260,p,8)
        art+=rect(79,121,176,113,a,3)+rect(258,121,175,113,b,3)+rect(79,237,176,122,b,3)+rect(258,237,175,122,a,3)
        art+=record(167,178,44,d,p,a,b)+note(337,172,.69,p)
        art+=group(microphone(d,p,a,b),"translate(50 205) scale(.46)")
        art+=star(345,299,57,7,p,.72)+circle(345,299,24,d)
        return art
    # Unclassified: distinct physical radio dial.
    art=rect(72,119,368,244,b,18)+rect(88,136,336,210,d,11)+rect(108,154,292,63,p,7)
    art+=line(124,185,385,185,b,4)
    for i in range(20):
        x=125+i*13
        art+=line(x,169,x,179 if i%4 else 181,d,2)
    art+=line(290,160,290,209,a,5)
    for y in range(241,333,14):art+=line(117,y,256,y,p,3)
    art+=circle(349,285,43,a,p,3)+circle(349,285,28,b)+line(349,285,366,265,d,4)
    return art

def make_svg(item,index,variant):
    key,slug,title,sub,colors=item;d,p,a,b=colors
    if variant:
        # coherent alternate sleeve, not a recolor of the finished JPEG.
        d,a,b=b,d,a
        # Guarantee a dark, legible header/sleeve field.
        def darken(c):
            vals=[int(c[i:i+2],16) for i in (1,3,5)]
            return "#"+"".join(f"{int(x*.57):02x}" for x in vals)
        d=darken(d)
    # Consistent editorial identity, distinct cover artwork. Texture is a small
    # deterministic screenprint pattern and does not bloat the vector.
    n=f"{index+1:02d}{'B' if variant else 'A'}"
    label_size=58 if len(title)<8 else 46 if len(title)<11 else 36
    body=rect(0,0,512,512,d)
    body+=rect(22,22,468,468,"none")+path("M22 95V22H490V490H22V410","none",p,2)
    body+=text(35,49,"RADIOPOD   /   SELECTED GENRES",p,12,"DejaVu Sans",700,2)
    body+=text(477,49,n,p,12,"DejaVu Sans",700,1,"end")
    body+=line(35,63,477,63,a,3)
    body+=motif(slug,d,p,a,b,variant)
    # Text is large enough at thumbnail scale. Leave a clear lower band.
    body+=rect(22,397,468,92,d)
    body+=line(35,409,477,409,b,3)
    body+=text(35,450,title,p,label_size,"DejaVu Sans",700,0.5)
    body+=text(37,474,sub,a if not variant else p,12,"DejaVu Sans",600,2)
    body+=circle(466,467,8,a)+circle(466,467,2,d)
    body+='<rect x="0" y="0" width="512" height="512" fill="url(#paper)" opacity=".15"/>'
    return f'''<svg xmlns="http://www.w3.org/2000/svg" width="512" height="512" viewBox="0 0 512 512">
<title>{html.escape(key)} · {html.escape(title)} · {n}</title>
<defs><pattern id="paper" width="11" height="13" patternUnits="userSpaceOnUse"><circle cx="1" cy="2" r=".65" fill="{p}"/><circle cx="7" cy="9" r=".55" fill="{d}"/><path d="M0 12h3" stroke="{p}" stroke-width=".6"/></pattern></defs>
{body}</svg>'''

def rasterize(path,size,outdir):
    from PIL import Image
    png=outdir/(path.stem+".png")
    env=dict(os.environ);env.setdefault("XDG_CACHE_HOME",str(outdir/"cache"));env.setdefault("XDG_CONFIG_HOME",str(outdir/"config"))
    subprocess.run(["inkscape",str(path),"--export-type=png",f"--export-filename={png}",f"--export-width={size}",f"--export-height={size}"],env=env,check=True,stdout=subprocess.DEVNULL,stderr=subprocess.DEVNULL)
    with Image.open(png) as img:
        buffer=io.BytesIO()
        img.convert("RGB").save(buffer,"JPEG",quality=87,optimize=True,subsampling=0)
        return buffer.getvalue()

def main():
    parser=argparse.ArgumentParser()
    parser.add_argument("--gallery",type=Path)
    parser.add_argument("--zip",type=Path)
    parser.add_argument("--svg-only",action="store_true")
    args=parser.parse_args()
    SVG_DIR.mkdir(parents=True,exist_ok=True)
    entries=[]
    for i,item in enumerate(GENRES):
        for v in range(2):
            name=f"{item[1]}-{'b' if v else 'a'}"
            svg=SVG_DIR/(name+".svg")
            svg.write_text(make_svg(item,i,v),encoding="utf-8")
            entries.append((name,svg))
    if args.svg_only:return
    from PIL import Image, ImageDraw, ImageFont
    with tempfile.TemporaryDirectory(prefix="radio-cover-") as temp:
        outdir=Path(temp)
        with ThreadPoolExecutor(max_workers=4) as pool:
            images=list(pool.map(lambda n:rasterize(n[1],192,outdir),entries))
    PACK.parent.mkdir(parents=True,exist_ok=True)
    # Deterministic gzip envelope: little-endian count and per-entry key+JPEG.
    with PACK.open("wb") as raw,gzip.GzipFile(fileobj=raw,mode="wb",mtime=0,filename="") as out:
        out.write(struct.pack("<i",len(entries)))
        for (name,_),blob in zip(entries,images):
            key=name.encode("ascii");out.write(struct.pack("<ii",len(key),len(blob)));out.write(key);out.write(blob)
    if args.gallery:
        cell=208;cols=7;rows=math.ceil(len(GENRES)/cols);gallery=Image.new("RGB",(cols*cell+24,rows*cell+110),"#191d24")
        draw=ImageDraw.Draw(gallery)
        font=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans-Bold.ttf",30)
        draw.text((20,22),"radioPod  /  fallback sleeve collection",font=font,fill="#e9e0ca")
        font2=ImageFont.truetype("/usr/share/fonts/truetype/dejavu/DejaVuSans.ttf",15)
        draw.text((22,66),f"{len(GENRES)} genre illustrations · two colorways each · original SVG",font=font2,fill="#a4b1bd")
        for i in range(len(GENRES)):
            x=12+(i%cols)*cell;y=98+(i//cols)*cell
            with Image.open(io.BytesIO(images[i*2])) as im:gallery.paste(im,(x+8,y+8))
        args.gallery.parent.mkdir(parents=True,exist_ok=True);gallery.save(args.gallery,quality=92,optimize=True)
    if args.zip:
        with zipfile.ZipFile(args.zip,"w",zipfile.ZIP_DEFLATED) as z:
            for (name,svg),blob in zip(entries,images):
                z.write(svg,"svg/"+svg.name);z.writestr("jpg/"+name+".jpg",blob)
    print(f"Generated {len(entries)} sleeves ({len(GENRES)} categories), bundle {PACK.stat().st_size:,} bytes.")

if __name__=="__main__":main()
