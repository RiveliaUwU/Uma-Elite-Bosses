# Execute the role selection part of the actual generated raid IL with mocked IsAvailable.
import struct,sys,itertools
blocks={}
def trace(frame,event,arg):
 global il
 if event=='return' and frame.f_code.co_name=='finish' and frame.f_locals.get('key') in ('raid','place','verifyWave'):
  blocks[frame.f_locals['key']]=frame.f_locals['a']
sys.setprofile(trace)
import build as b
sys.setprofile(None)
il=blocks['place']
raid=blocks['raid']
verify=blocks['verifyWave']
assert raid.c in (b.sd/'UmaBotAPI.dll').read_bytes()
pos=raid.labels['roll']
assert raid.c[pos-5:pos]==bytes([0x28])+struct.pack("<I",b.methods["reload"])
code=raid.c[pos:]
assert code[0]==0x73 and code[5:8]==bytes([31,100,111])
assert code[12]==0x28 and struct.unpack_from('<I',code,13)[0]==b.methods['passes'] and code[17]==0x3a
assert pos+22+struct.unpack_from('<i',code,18)[0]==raid.labels['won']
assert verify.c[verify.labels['try']:][:6]==bytes([0x7e])+struct.pack('<I',b.fields['selected'])+bytes([0x39])
assert bytes([0x28])+struct.pack('<I',b.methods['raid']) not in verify.c
assert bytes([0x28])+struct.pack('<I',b.methods['place']) in verify.c
print('SIC chance used, final retry gated and no reroll')
assert il.c in (b.sd/'UmaBotAPI.dll').read_bytes()
pairs=[('bossGluhar','followerGluharAssault'),('bossKolontay','followerKolontayAssault'),('bossBully','followerBully'),('bossSanitar','followerSanitar'),('bossKojaniy','followerKojaniy')]
def run(name,free):
 s=[];loc=[name,None,None,None];pc=il.labels['waves']
 for step in range(250):
  if pc==il.labels['ok']:assert not s;return tuple(loc[2:])
  if pc==il.labels['skip']:assert not s;return None
  op=il.c[pc];pc+=1
  if op in (6,7):s.append(loc[op-6]);continue
  if op in (12,13):loc[op-10]=s.pop();continue
  token=struct.unpack_from('<i',il.c,pc)[0];pc+=4
  if op==0x72:
   i=b.rid(token);h=b.H['#US'];n=h[i];assert n<128
   s.append(h[i+1:i+n].decode('utf-16le'))
  elif op==0x6f and token==b.starts:
   prefix=s.pop();s.append(s.pop().startswith(prefix))
  elif op==0x28 and token==b.methods['free']:
   guard=s.pop();lead=s.pop();s.pop();s.append((lead,guard) in free)
  elif op==0x28 and token==b.log:s.pop()
  elif op in (0x38,0x39):
   if op==0x38 or not s.pop():pc+=token
  else:raise ValueError((op,token))
 raise ValueError('loop')
for mask in range(32):
 available=[p for i,p in enumerate(pairs) if mask & (1<<i)]
 for name in ['sandbox','sandbox_high','woods','factory4_day','factory4_night','bigmap','interchange','shoreline','lighthouse','rezervbase','tarkovstreets','laboratory','labyrinth']:
  expected=next((p for p in available),None)
  assert run(name,{(a.lower(),g.lower()) for a,g in available})==expected
print('416 role selection cases OK')
