"""Export the full-resolution measurements from the local M13 audit run."""
import csv, statistics as st, math
from pathlib import Path
here=Path(__file__).parent
def read(key):
    with Path('M13A_Results',key+'.csv').open(encoding='utf-8-sig') as f:
        return list(csv.DictReader(f))
def write(key,rows):
    with (here/(key+'.csv')).open('w',newline='') as f:
        w=csv.DictWriter(f,list(rows[0]),lineterminator='\n')
        w.writeheader()
        w.writerows(rows)
def pct(xs,p):
    return sorted(xs)[math.ceil(p*len(xs))-1]
def summary(rows,time):
    ms=[float(r[time]) for r in rows]
    return dict(samples=len(ms),total_ms=round(sum(ms),3),avg_ms=round(st.mean(ms),5),p50_ms=round(st.median(ms),5),
                p95_ms=round(pct(ms,.95),5),p99_ms=round(pct(ms,.99),5),max_ms=round(max(ms),5))
def groups(rows,field):
    for name in dict.fromkeys(r[field] for r in rows):
        yield name,[r for r in rows if r[field]==name]
for name in ('hardware','frames','stream','scopes','layout','pointers','switches','loops','loaded','memory','view_peaks','input','miss','offsets','alloc','rates','scene_gc','tails'):
    rows=read(name)
    # The thread API failed the allocation control. Same-frame UnityStats were stale.
    for row in rows:
        for key in ('thread_api_bytes','inclusive_bytes','managed_delta_bytes','request_bytes'):
            row.pop(key,None)
        if name=='frames': row.pop('bytes')
        if name=='alloc':
            row.pop('bytes')
            row.pop('events')
        if name=='layout':
            for key in ('batches','draws','setpass'): row.pop(key)
    if rows: write(name,rows)
results=[]
for name,rows in groups(read('frames'),'scenario'):
    if name.startswith('init'):continue
    def vals(k):return [int(r[k]) for r in rows]
    x=rows[0]
    ticks=sum(vals('ticks'))
    result=dict(scenario=name,speed=x['speed'],warm_frames=x['warmup_frames'],input_s=round(float(x['step_s'])*len(rows),4),
        ticks=ticks,**summary(rows,'ms'),
        avg_enemies=round(st.mean(vals('enemies')),2),**{'max_'+k:max(vals(k)) for k in ['enemies','towers','projectiles','enemy_capacity','projectile_capacity','voices']})
    results.append(result)
write('summary',results)
results=[]
for name,rows in groups(read('stream'),'scenario'):
    for field in ('editor_interval_ms','canvas_sync_ms','camera_submit_ms'):
        results.append(dict(scenario=name,field=field,**summary(rows,field)))
write('render_summary',results)
results=[]
for op,rows in groups(read('rates'),'operation'):
    delta=[(int(r['sample_bytes'])-(int(r['before_bytes'])+int(r['after_bytes']))/2)/int(r['repetitions']) for r in rows]
    results.append(dict(operation=op,repetitions=rows[0]['repetitions'],cold_or_first_bytes=round(delta[0],2),
                        warm_median_bytes=round(st.median(delta[1:]),2),warm_min_bytes=round(min(delta[1:]),2),warm_max_bytes=round(max(delta[1:]),2)))
write('alloc_summary',results)
