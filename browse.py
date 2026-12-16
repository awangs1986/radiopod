"""Index the current stations.gz by region and reported languages, in stream order."""
import collections
import gzip
import json
from pathlib import Path
import re
import struct
import sys
import unicodedata

# Preserve the station's own language metadata, independent of its location.
ALIASES = dict(zip(
    "afr ara deu eng eus fre ger gre heb hin ita jpn ori per pol por roh rum rus san spa tur gr cz".split(),
    "af ar de en eu fr de el he hi it ja or fa pl pt rm ro ru sa es tr el cs".split()))
ALIASES.update({
    "cmn":"zh", "mandarin":"zh", "mandarin chinese":"zh", "中文":"zh", "粤语":"yue",
    "hokkien":"nan", "american english":"en", "british english":"en", "pt-br":"pt",
    "brazilian portuguese":"pt", "es-419":"es", "es-mx":"es", "espanish":"es",
    "romana":"ro", "romania":"ro", "francaise":"fr", "язык: русскии":"ru",
    "ukranian":"uk", "turkisch":"tr", "bahasa indonesia":"id", "deutch":"de",
    "bangla":"bn", "luganda":"lg", "uyghur":"ug", "dari":"prs", "punjabi":"pa",
})

def languages(station, labels):
    codes = set()
    for field in ('languagecodes', 'language'):
        for raw in (station.get(field) or '').split(','):
            tag = ''.join(c for c in unicodedata.normalize('NFKD',raw.strip().lower())
                          if not unicodedata.combining(c))
            if re.search(r'\b(espanol|castellano)\b',tag): tag = 'es'
            if re.match(r'portugues\b',tag): tag = 'pt'
            if re.match(r'deutsch\b',tag): tag = 'de'
            code = ALIASES.get(tag,tag)
            if code in labels: codes.add(code)
    return codes

def build(paths):
    labels = {'region':{}, 'language':{}}
    for line in Path('locales.tsv').read_text(encoding='utf8').splitlines():
        kind,code,en,zh = line.split('\t')
        labels[kind][code] = (en,zh)
    for code,(en,_) in labels['language'].items():
        ALIASES.setdefault(en.lower(), code)
    streams = {}
    for path in paths:
        with open(path,encoding='utf8') as source:
            for station in json.load(source):
                address = (station['url_resolved'] or station['url']).strip()
                streams.setdefault(address,set()).update(languages(station,labels['language']))
    groups = {kind:collections.defaultdict(list) for kind in labels}
    with gzip.open('stations.gz','rt',encoding='utf8') as stations:
        for i,line in enumerate(stations):
            row = line.rstrip('\n').split('\t')
            country = row[2] if row[2] in labels['region'] else '--'
            groups['region'][country].append(i)
            for code in streams[row[5]] or ['--']:
                groups['language'][code].append(i)
    # Each record stores bilingual labels followed by a packed list of station IDs.
    with gzip.open('browse.gz','wb') as out:
        for kind,entries in groups.items():
            print(kind, len(entries)-int('--' in entries),'named groups,',len(entries.get('--',[])),'unknown')
            out.write(struct.pack('<i',len(entries)))
            for key in sorted(entries,key=lambda k:(k=='--',-len(entries[k]),k)):
                ids = entries[key]
                en,zh = labels[kind].get(key,('Unknown','未标注'))
                title = (kind+'/'+key+'\t'+en+'\t'+zh).encode('utf8')
                out.write(struct.pack('<ii',len(title),len(ids)))
                out.write(title)
                out.write(struct.pack('<%di'%len(ids),*ids))

if __name__ == '__main__':
    build(sys.argv[1:])
