"""Build the embedded directory from Radio Browser JSON exports, in popularity order."""
import gzip, json, re, sys, urllib.parse, collections
styles = """爵士|jazz|爵士|swing|bebop
古典|classical|classique|klassik|古典|opera|symphon|baroque|clásica
低保真|lofi|lo-fi|lo fi
氛围|ambient|drone|space music|atmospheric
轻松|chill|lounge|relax|easy listening|downtempo|meditation|sleep|轻音乐
蓝调|blues|boogie
嘻哈|hip hop|rap|hip-hop|hiphop|trap|说唱
灵魂与 R&B|soul|funk|rnb|r&b|motown
金属|metal|grindcore
独立与另类|indie|alternative|shoegaze|grunge|punk
摇滚|rock|摇滚|рок
浩室|house
电子|electro|techno|trance|edm|drum and bass|dubstep|electronica|电子|synth|disco|dance|dnb
乡村|country|bluegrass|americana
民谣|folk|acoustic|民谣|singer songwriter
雷鬼|reggae|ska|dub|dancehall
拉丁|latin|salsa|bachata|cumbia|reggaeton|samba|bossa|tango|merengue
影视与游戏|soundtrack|anime|game|cinema|ost|film music|动漫
日韩流行|k-pop|j-pop|kpop|jpop
华语流行|mandopop|cantopop|华语|中文流行|国语|c-pop
复古金曲|oldies|retro|decades|nostalgia|goldies|经典老歌|[5-9]0s|00s
世界音乐|world|ethnic|bollywood|afro|traditional|schlager|regional|turkish|arabic|balkan
节日|christmas|xmas|holiday
流行|pop|top 40|top40|adult contemporary|contemporary hit|top40|charts|hits|流行
福音与宗教|gospel|christian|religious|islam|catholic|worship
资讯与谈话|talk|news|sport|新闻|noticias|actualidad|public radio|politic|speech
综合音乐|music|música|musica|musik|音乐|музыка|variety|mixed|variedades|entretenimiento"""
rules=[(a,re.compile(r'(?<![a-z])(?:'+b+r')(?![a-z])',re.I)) for a,b in (s.split('|',1) for s in styles.splitlines())]
seen=set()
counts=collections.Counter()
with gzip.open('stations.gz','wt',encoding='utf8') as f:
 for path in sys.argv[1:]:
  for x in json.load(open(path,encoding='utf8')):
   name=' '.join(x['name'].split())[:90]
   url=(x['url_resolved'] or x['url']).strip()
   try: u=urllib.parse.urlsplit(url)
   except ValueError: continue
   if not name or not x['lastcheckok'] or x['hls'] or x['codec'] not in ('MP3','AAC','AAC+','WMA') or u.scheme not in ('http','https') or not u.hostname or u.username or re.search(r'[\x00-\x20]',url) or '.m3u8' in url.lower() or url in seen: continue
   seen.add(url)
   tags=x['tags'].lower().split(',')
   style=next((a for tag in tags[:20]+[name,u.path.replace("_"," ")] for a,r in rules if r.search(tag)),'其他 · 待标注')
   counts[style]+=1
   print(name,style,x['countrycode'] or '--',x['codec'],str(x['bitrate']),url,sep='\t',file=f)
print(len(seen),counts)

from browse import build
build(sys.argv[1:])
