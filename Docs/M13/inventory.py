"""Generate source and Unity importer inventory from the checkout."""
from pathlib import Path
import csv, re, hashlib, wave, struct
rows=[]
for f in sorted(Path('Assets/_Project').rglob('*')):
    if f.suffix.lower() not in ('.png','.wav'): continue
    data=f.read_bytes()
    meta=Path(str(f)+'.meta').read_text()
    def value(key,block=meta):
        hit=re.search(r'(?m)^\s*'+key+r': ([^\r\n]+)',block)
        return hit[1] if hit else ''
    group=f.parent.name
    if group=='Art': group='Placeholder'
    row=dict(asset=f.as_posix(),group=group,resources=int('Resources' in f.parts),source_bytes=len(data),sha256=hashlib.sha256(data).hexdigest())
    if f.suffix=='.png':
        w,h=struct.unpack('>II',data[16:24])
        blocks=meta.split('buildTarget: ')
        default=next((s for s in blocks if s.startswith('DefaultTexturePlatform')),meta)
        android=next((s for s in blocks if s.startswith('Android')), '')
        row.update(width=w,height=h,max_size=value('maxTextureSize',default),mips=value('enableMipMap'),
                   compression=value('textureCompression',default),readable=value('isReadable'),
                   android_override=value('overridden',android),texture_type=value('textureType'))
    else:
        with wave.open(str(f)) as clip:
            row.update(seconds=round(clip.getnframes()/clip.getframerate(),4),hz=clip.getframerate(),
                       channels=clip.getnchannels(),sample_bits=clip.getsampwidth()*8)
        for key in ('loadType','compressionFormat','quality','preloadAudioData','loadInBackground'):
            row[key]=value(key)
    rows.append(row)
with Path('Docs/M13/assets.csv').open('w',newline='') as output:
    w=csv.DictWriter(output,fieldnames=list(dict.fromkeys(k for r in rows for k in r)),lineterminator='\n')
    w.writeheader()
    w.writerows(rows)
for group in sorted({r['group'] for r in rows}):
    part=[r for r in rows if r['group']==group]
    print(group,len(part),sum(r['source_bytes'] for r in part),max(max(r.get('width',0),r.get('height',0)) for r in part),
          sorted({(r.get('max_size'),r.get('compression'),r.get('mips'),r.get('android_override'),r.get('loadType'),r.get('compressionFormat')) for r in part}))
print('Duplicates', len(rows)-len(set(r['sha256'] for r in rows)))
