import csv,sys,os
base='/Users/rafaallendes/orca/workspaces/squash-clash/sc-rival-reach/Logs/experiments/rival-styles-calibration/'
def load(n):
    p=base+n+'/cells.tsv'
    if not os.path.exists(p):return None
    return {(r['phase'],r['level'],r['style'],r['reference']):float(r['share'])*100 for r in csv.DictReader(open(p),delimiter='\t')}
runs={k:load(v) for k,v in [('main','y2-n2-main'),('lob','y2-n2-lob'),('stack','y2-n2-stack')]}
tgt={'Easy':60,'Medium':40,'Hard':20}
for ref in('newcomer','bot30'):
  for lv in('Easy','Medium','Hard'):
    for st in('Fondista','Definidor','Completo'):
      k=('confirm',lv,st,ref);v={n:(r[k] if r and k in r else None) for n,r in runs.items()}
      f=lambda x:'  -  ' if x is None else '%5.1f'%x
      d=lambda a,b:'' if a is None or b is None else '%+.2f'%(a-b)
      print(ref,lv,st,'main',f(v['main']),'lob',f(v['lob']),'stack',f(v['stack']),'lob-main',d(v['lob'],v['main']),'stack-main',d(v['stack'],v['main']),'stack-lob',d(v['stack'],v['lob']))
    if ref=='newcomer':
      for n,r in runs.items():
        if r:
          a=sum(r[('confirm',lv,s,ref)] for s in('Fondista','Definidor','Completo'))/3
          print('   avg',n,lv,'%.1f'%a,'vs target',tgt[lv],'dev %+.1f'%(a-tgt[lv]),'max style dev %.1f'%max(abs(r[('confirm',lv,s,ref)]-tgt[lv]) for s in('Fondista','Definidor','Completo')))
