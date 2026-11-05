"""Count actual scheduler wake events inside the recorded idle windows."""
import collections
import pathlib
import re
import sys

root=pathlib.Path(sys.argv[1]);windows={}
for line in (root/'performance.txt').read_text(encoding='utf-8').splitlines():
    fields=line.split('|')
    if fields[0]=='POWER_BEGIN':
        values=dict(item.split('=',1) for item in fields[2:]);windows[fields[1]]={'pid':int(values['pid']),'start':int(values['startElapsedMs'])/1000,'tids':set(),'counts':collections.Counter()}
    elif fields[0]=='IDLE':
        values=dict(item.split('=',1) for item in fields[2:]);windows[fields[1]]['end']=windows[fields[1]]['start']+int(values['elapsedMs'])/1000
    elif fields[0]=='POWER_TID':windows[fields[1]]['tids'].add(int(fields[2]))
event=re.compile(r'\[(\d{3})\]\s+\S+\s+(\d+\.\d+):\s+(sched_\w+):')
pid=re.compile(r'\bpid=(\d+)\b');first={};last={}
with (root/'sched.txt').open(encoding='utf-8') as stream:
    for line in stream:
        match=event.search(line)
        if not match:continue
        cpu=int(match[1]);timestamp=float(match[2]);kind=match[3]
        first[cpu]=min(first.get(cpu,timestamp),timestamp);last[cpu]=max(last.get(cpu,timestamp),timestamp)
        if kind not in ('sched_waking','sched_wakeup'):continue
        target=pid.search(line)
        if not target:continue
        tid=int(target[1])
        for window in windows.values():
            if window['start']<=timestamp<=window['end'] and tid in window['tids']:
                window['counts'][(kind,'known-process-threads')]+=1
                if tid==window['pid']:window['counts'][(kind,'main')]+=1
assert first,'No scheduler events'
for screen,window in windows.items():
    # Every CPU ring must still cover the beginning; an overwritten ring cannot
    # support an exact-window count even if another CPU retains older events.
    covered=all(start<=window['start'] for start in first.values()) and max(last.values())>=window['end']
    print(f"COVERAGE|{screen}|complete={covered}|window={window['start']:.3f}..{window['end']:.3f}|cpuFirst={first}|traceLast={max(last.values()):.6f}")
    assert covered,'Scheduler ring does not cover the complete measurement window'
    for (kind,scope),count in sorted(window['counts'].items()):print(f'WAKE|{screen}|{kind}|{scope}|count={count}')
print('LIMIT|threads alive at window end; sampled memory/CPU probe adds equal overhead in both cohorts; wake attempts are not battery consumption')
