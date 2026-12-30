from pathlib import Path
import struct as S,uuid
VERSION="1.6.3"
ASSEMBLY_VERSION=(1,6,3,0)
out=Path(__file__).parent/"dist"
out.mkdir(exist_ok=True,parents=True)
# ECMA-335 metadata heaps, table references and method signatures.
def ci(x):
 return bytes([x]) if x<128 else bytes([0x80|x>>8,x&255]) if x<16384 else bytes([0xc0|x>>24,(x>>16)&255,(x>>8)&255,x&255])
def heap(h,b):
 i=len(H[h]);H[h]+=b;return i
def st(s):return heap('#Strings',s.encode()+b'\0') if s else 0
def bl(b):return heap('#Blob',ci(len(b))+b) if b else 0
def us(s):
 b=s.encode('utf-16le')+b'\x00';return 0x70000000|heap('#US',ci(len(b))+b)
def row(t,*v):
 T.setdefault(t,[]).append(list(v));return len(T[t])
def tok(t,i):return t<<24|i
def rid(t):return t&0xffffff
def ar(n,vers=(0,0,0,0),pkt=''):
 return row(35,*vers,0,bl(bytes.fromhex(pkt)),st(n),0,0)
def tr(a,full):
 ns,_,n=full.rpartition('.');return tok(1,row(1,(a<<2)|2,st(n),st(ns)))
def coded(t):return ci((rid(t)<<2)|({1:1,2:0,27:2}[t>>24]))
def cl(t):return b'\x12'+coded(t)
def vt(t):return b'\x11'+coded(t)
def gen(t,*args):return b'\x15'+cl(t)+ci(len(args))+b''.join(args)
def ts(s):return tok(27,row(27,bl(s)))
def mr(p,n,sg):return tok(10,row(10,(rid(p)<<3)|{1:1,2:0,27:4}[p>>24],st(n),bl(sg)))
V=b'\x01';B=b'\x02';I=b'\x08';F=b'\x0c';STR=b'\x0e';OBJ=b'\x1c';PTR=b'\x18';VAR=b'\x13\x00';MVAR=b'\x1e\x00'
def sig(ret,*args,instance=True):return bytes([0x20 if instance else 0])+ci(len(args))+ret+b''.join(args)
def mem(p,n,ret,*args,instance=True):return mr(p,n,sig(ret,*args,instance=instance))
def spec(m,arg):return tok(43,row(43,(rid(m)<<1)|1,bl(b'\x0a\x01'+arg)))
class IL:
 def __init__(self):self.c=bytearray();self.labels={};self.fix=[];self.eh=[]
 def b(self,*x):self.c.extend(x);return self
 def op(self,o,t):self.b(o);self.c+=S.pack('<I',t);return self
 def i(self,n):
  if -1<=n<=8:return self.b(n+0x16)
  if -128<=n<128:return self.b(0x1f,n&255)
  self.b(0x20);self.c+=S.pack('<i',n);return self
 def f(self,n):self.b(0x22);self.c+=S.pack('<f',n);return self
 def s(self,s):return self.op(0x72,us(s))
 def call(self,t):return self.op(0x28,t)
 def cv(self,t):return self.op(0x6f,t)
 def new(self,t):return self.op(0x73,t)
 def sf(self,n):return self.op(0x80,fields[n])
 def lf(self,n):return self.op(0x7e,fields[n])
 def arg(self,n):return self.b(0x02+n) if n<4 else self.b(0x0e,n)
 def ld(self,n):return self.b(0x06+n) if n<4 else self.b(0x11,n)
 def store(self,n):return self.b(0x0a+n) if n<4 else self.b(0x13,n)
 def branch(self,o,l):self.b(o);self.fix.append((len(self.c),l));self.c+=bytes(4);return self
 def lab(self,l):assert l not in self.labels;self.labels[l]=len(self.c);return self
 def ret(self):return self.b(0x2a)
def start(name):
 global T,H,methods,bodies,fields,params
 T={};H={'#Strings':bytearray(b'\0'),'#US':bytearray(b'\0'),'#Blob':bytearray(b'\0'),'#GUID':bytearray(uuid.uuid5(uuid.NAMESPACE_DNS,name+'-sic-metadata-'+VERSION).bytes_le)}
 methods={};bodies={};fields={};params={}
 row(0,0,st(name+'.dll'),1,0,0);row(32,0x8004,*ASSEMBLY_VERSION,0,0,st(name),0)
 row(2,0,st('<Module>'),0,0,1,1)
def typedef(n,base,flags=0x100101):
 ns,_,nm=n.rpartition('.');return tok(2,row(2,flags,st(nm),st(ns),(rid(base)<<2)|1,len(T.get(4,[]))+1,len(T.get(6,[]))+1))
def field(n,sg):
 t=tok(4,row(4,1,st(n),bl(b'\x06'+sg)));fields[n]=t;return t
def md(key,n,ret,*args,flags=0x86,instance=True,names=None):
 i=row(6,0,0,flags,st(n),bl(sig(ret,*args,instance=instance)),1);methods[key]=tok(6,i);params[i]=names or ['arg'+str(k) for k in range(len(args))];return methods[key]
def ca(parent,tag,ctor,val):row(12,(rid(parent)<<5)|tag,(rid(ctor)<<3)|3,bl(val))
def impl(typ,iface):row(9,rid(typ),(rid(iface)<<2)|1)
def ser(s):b=s.encode();return ci(len(b))+b
def generic(t,*args,value=False):return b'\x15'+(vt(t) if value else cl(t))+ci(len(args))+b''.join(args)
def finish(a,key,loc=(),stack=16):
 for off,label in a.fix:S.pack_into('<i',a.c,off,a.labels[label]-off-4)
 sigtok=tok(17,row(17,bl(b'\x07'+ci(len(loc))+b''.join(loc)))) if loc else 0
 body=bytearray(S.pack('<HHII',(0x3013 if loc else 0x3003)|(8 if a.eh else 0),stack,len(a.c),sigtok)+a.c)
 if a.eh:
  body+=bytes(-len(body)%4);size=4+24*len(a.eh);body+=b'\x41'+size.to_bytes(3,'little')
  for start,end,handler,hend,typ in a.eh:
   st0,en,ha,he=(a.labels[x] for x in (start,end,handler,hend))
   body+=S.pack('<IIIIII',0,st0,en-st0,ha,he-ha,typ)
 bodies[rid(methods[key])]=body
def write(name,out):
 for i,rec in enumerate(T[6],1):
  rec[5]=len(T.get(8,[]))+1
  for j,nm in enumerate(params[i],1):row(8,0,j,st(nm))
 sc={0:[2,2,2,2,2],1:[2,2,2],2:[4,2,2,2,2,2],4:[2,2,2],6:[4,2,2,2,2,2],8:[2,2,2],9:[2,2],10:[2,2,2],12:[2,2,2],17:[2],21:[2,2],23:[2,2,2],24:[2,2,2],27:[2],32:[4,2,2,2,2,4,2,2,2],35:[2,2,2,2,4,2,2,2,2],43:[2,2]}
 for k,col in [(9,0),(12,0),(21,0),(24,2)]:
  if k in T:T[k].sort(key=lambda x:x[col])
 assert all(len(h)<65536 for h in H.values());section=bytearray();RVA=0x2050
 for i in range(1,len(T[6])+1):
  section+=bytes(-len(section)%4);T[6][i-1][0]=RVA+len(section);section+=bodies[i]
 valid=sum(1<<t for t in T);table=bytearray(S.pack('<IBBBBQQ',0,2,0,0,1,valid,0x000016003301fa00))
 for t in sorted(T):table+=S.pack('<I',len(T[t]))
 for t in sorted(T):
  for r in T[t]:
   assert len(r)==len(sc[t]),(t,r,sc[t]);table+=b''.join(v.to_bytes(sz,'little') for v,sz in zip(r,sc[t],strict=True))
 streams={'#~':table,**H};streams={k:v+bytes(-len(v)%4) for k,v in streams.items()};version=b'v4.0.30319\0\0';root=bytearray(S.pack('<IHHII',0x424a5342,1,1,0,len(version))+version+S.pack('<HH',0,len(streams)))
 headers=[]
 for n,b in streams.items():
  nb=n.encode()+b'\0';nb+=bytes(-len(nb)%4);headers.append((len(root),n));root+=bytes(8)+nb
 for p,n in headers:
  root+=bytes(-len(root)%4);S.pack_into('<II',root,p,len(root),len(streams[n]));root+=streams[n]
 section+=bytes(-len(section)%4);meta_rva=RVA+len(section);section+=root
 # Standard PE32 wrapper, constructed without external template files.
 # Preserve the historical COFF timestamp and layout for byte-for-byte reproduction.
 newimp=((RVA+len(section)+0x100+3)//4)*4+3
 oldentry=newimp+83
 stub=bytearray(89)
 S.pack_into('<5I',stub,0,newimp+40,0,0,newimp+66,0x2000)
 S.pack_into('<I',stub,40,newimp+52)
 stub[54:66]=b'_CorDllMain\0'
 stub[66:78]=b'mscoree.dll\0'
 stub[83:]=b'\xff\x25'+S.pack('<I',0x10002000)
 tsz=((newimp-0x2000+len(stub)+0x1fff)//0x2000)*0x2000
 text=bytearray(tsz);rsrc=0x2000+tsz;rel=rsrc+0x2000
 S.pack_into('<II',text,0,newimp+52,0)
 S.pack_into('<IHHIII',text,8,72,2,5,meta_rva,len(root),1)
 text[RVA-0x2000:RVA-0x2000+len(section)]=section
 text[newimp-0x2000:newimp-0x2000+len(stub)]=stub
 header=bytearray(512)
 S.pack_into('<14H',header,0,0x5a4d,144,3,0,4,0,65535,0,184,0,0,0,64,0)
 S.pack_into('<I',header,60,128)
 dos=bytes.fromhex('0e 1f ba 0e 00 b4 09 cd 21 b8 01 4c cd 21')+b'This program cannot be run in DOS mode.\r\r\n$'
 header[64:64+len(dos)]=dos
 S.pack_into('<4sHHIIIHH',header,128,b'PE\0\0',0x14c,3,0xbdfad046,0,0,224,0x2022)
 opt=152
 S.pack_into('<HBB9I',header,opt,0x10b,48,0,tsz,0x600,0,oldentry,0x2000,rsrc,0x10000000,8192,512)
 S.pack_into('<6H4I2H6I',header,opt+40,4,0,0,0,4,0,0,rel+8192,512,0,3,0x8560,1048576,4096,1048576,4096,0,16)
 for i,addr,size in [(1,newimp,79),(5,rel,12),(12,8192,8),(14,8200,72)]:
  S.pack_into('<II',header,opt+96+i*8,addr,size)
 for i,(label,vsize,va,rawsize,raw,flags) in enumerate([
  (b'.text',newimp-8192+len(stub),8192,tsz,512,0x60000020),
  (b'.rsrc',0x344,rsrc,1024,512+tsz,0x40000040),
  (b'.reloc',12,rel,512,1536+tsz,0x42000040)]):
  S.pack_into('<8sIIIIIIHHI',header,376+i*40,label,vsize,va,rawsize,raw,0,0,0,0,flags)
 reloc=bytearray(512);entry=oldentry+2
 S.pack_into('<IIHH',reloc,0,entry&~0xfff,12,0x3000|(entry&0xfff),0)
 out.write_bytes(header+text+bytes(1024)+reloc)
# IL helpers (no dependencies).
def ret(a,key,loc=()):a.ret();finish(a,key,loc)
def getf(a,f):return a.op(0x7b,f)
def setf(a,f):return a.op(0x7d,f)
def arr(a,t):return a.op(0x8d,t)
def db(a,x):a.b(0x23);a.c+=S.pack('<d',x);return a

from roster import bosses,guards,roles,pairs,weapons
sd=out/'SPT_Runtime/user/mods/UmaBotAPI';sd.mkdir(parents=True,exist_ok=True)
# SERVER
start('UmaBotAPI')
rt=ar('System.Runtime',(10,0,0,0),'b03f5f7f11d50a3a');co=ar('System.Collections',(10,0,0,0),'b03f5f7f11d50a3a');core=ar('SPTarkov.Server.Core',(5,0,0,0));di=ar('SPTarkov.DI',(5,0,0,0));sem=ar('SemanticVersioning',(3,0,0,0),'a89bb7dc6f7a145c')
O=tr(rt,'System.Object');SList=tr(co,'System.Collections.Generic.List`1');Dict=tr(co,'System.Collections.Generic.Dictionary`2');Enum=tr(rt,'System.Collections.Generic.IEnumerable`1');Null=tr(rt,'System.Nullable`1');Init=tr(rt,'System.Runtime.CompilerServices.IsExternalInit');Task=tr(rt,'System.Threading.Tasks.Task');Cancel=tr(rt,'System.Threading.CancellationToken');Asm=tr(rt,'System.Reflection.Assembly');Console=tr(ar('System.Console',(10,0,0,0),'b03f5f7f11d50a3a'),'System.Console')
Version=tr(sem,'SemanticVersioning.Version');Range=tr(sem,'SemanticVersioning.Range');Meta=tr(core,'SPTarkov.Server.Core.Models.Spt.Mod.IModMetadata');Load=tr(core,'SPTarkov.Server.Core.DI.IOnLoad');Inject=tr(di,'SPTarkov.DI.Annotations.Injectable');Injection=tr(di,'SPTarkov.DI.Annotations.InjectionType')
Loc=tr(core,'SPTarkov.Server.Core.Models.Spt.Tables.LocationTable');Location=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Location');LB=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.LocationBase');Boss=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.BossLocationSpawn');Support=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.BossSupport')
D=b'\x0d';objctor=mem(O,'.ctor',V);ls=gen(SList,STR);lsT=ts(ls);lc=mem(lsT,'.ctor',V);la=mem(lsT,'Add',V,VAR)
def liststr(a,items):
 a.new(lc)
 for item in items:a.b(0x25).s(item).cv(la)
 return a
def gdict(k,v):return gen(Dict,k,v)
def dictrefs(k,v):
 t=ts(gdict(k,v));return mem(t,'.ctor',V),mem(t,'Add',V,VAR,b'\x13\x01')
mc,ma=dictrefs(I,STR);dc,da=dictrefs(STR,cl(Range))
vctor=mem(Version,'.ctor',V,STR,B);rctor=mem(Range,'.ctor',V,STR,B)
MetaType=typedef('UmaBotAPI.ModMetadata',O);impl(MetaType,Meta)
props=[('ModGuid',STR,'rivalia.umabotapi'),('Name',STR,'Uma Elite Bosses'),('Author',STR,'Rivalia'),('Contributors',ls,None),('Version',cl(Version),VERSION),('SptVersion',cl(Range),'~5.0.0'),('HasPrepatcher',B,False),('Incompatibilities',ls,None),('ModDependencies',gdict(STR,cl(Range)),'deps'),('Url',STR,None),('License',STR,'MIT')]
# Emit standard auto-property backing fields for IModMetadata readers.
for n,t,val in props:fields[n]=field('<'+n+'>k__BackingField',t)
md('metactor','.ctor',V,flags=0x1886)
row(21,rid(MetaType),1)
for n,t,val in props:
 g=md('get'+n,'get_'+n,t,flags=0x9e6)
 setter=md('set'+n,'set_'+n,b'\x1f'+coded(Init)+V,t,flags=0x9e6,names=['value'])
 p=row(23,0,st(n),bl(b'\x28\x00'+t));row(24,2,rid(g),(p<<1)|1);row(24,1,rid(setter),(p<<1)|1)
 a=IL().arg(0);getf(a,fields[n]);ret(a,'get'+n)
 a=IL().arg(0).arg(1);setf(a,fields[n]);ret(a,'set'+n)
a=IL().arg(0).call(objctor)
for n,t,val in props:
 a.arg(0)
 if n in ['Version','SptVersion']:a.s(val).i(0).new(vctor if n=='Version' else rctor)
 elif n=='ModDependencies':a.new(dc).b(0x25).s('rivalia.umamusumeskin').s('>=1.6.0 <2.0.0').i(0).new(rctor).cv(da)
 elif val is None:a.b(0x14)
 elif isinstance(val,bool):a.i(int(val))
 else:a.s(val)
 setf(a,fields[n])
ret(a,'metactor')
BotTable=tr(core,'SPTarkov.Server.Core.Models.Spt.Tables.BotTable')
TemplateTable=tr(core,'SPTarkov.Server.Core.Models.Spt.Tables.TemplateTable')
PresetHelper=tr(core,'SPTarkov.Server.Core.Helpers.Items.PresetHelper')
BotType=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.BotType')
Inventory=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.BotTypeInventory')
ItemBuild=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.BotItemBuild')
Item=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.Item')
Template=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItem')
Properties=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.TemplateItemProperties')
Preset=tr(core,'SPTarkov.Server.Core.Models.Spt.Tables.Preset')
Mongo=tr(core,'SPTarkov.Server.Core.Models.Common.MongoId')
EquipSlot=tr(core,'SPTarkov.Server.Core.Models.Enums.EquipmentSlots')
LC=tr(core,'SPTarkov.Server.Core.Models.Spt.Config.LocationConfig')

JU=tr(core,'SPTarkov.Server.Core.Utils.JsonUtil')
MH=tr(core,'SPTarkov.Server.Core.Helpers.Server.ModHelper')
Type=tr(rt,'System.Type');Handle=tr(rt,'System.RuntimeTypeHandle')
HLib=ar('0Harmony',(2,16,1,0))
Harmony=tr(HLib,'HarmonyLib.Harmony')
HP=tr(HLib,'HarmonyLib.HarmonyPatch')
def staticfield(n,tp):
 fields[n]=tok(4,row(4,0x16,st(n),bl(b'\x06'+tp)))
Settings=typedef('UmaBotAPI.SpawnSettings',O)
field('chance',I)
md('cfgCtor','.ctor',V,flags=0x1886)
ret(setf(IL().arg(0).call(objctor).arg(0).i(80),fields['chance']),'cfgCtor')
row(21,rid(Settings),len(T[23])+1)
g=md('getChance','get_SpawnChancePercent',I,flags=0x886)
setter=md('setChance','set_SpawnChancePercent',V,I,flags=0x886,names=['value'])
p=row(23,0,st('SpawnChancePercent'),bl(b'\x28\x00'+I))
row(24,2,rid(g),(p<<1)|1);row(24,1,rid(setter),(p<<1)|1)
ret(getf(IL().arg(0),fields['chance']),'getChance')
clamp=mem(tr(rt,'System.Math'),'Clamp',I,I,I,I,instance=False)
ret(setf(IL().arg(0).arg(1).i(0).i(100).call(clamp),fields['chance']),'setChance')
jsonAsm=ar('System.Text.Json',(10,0,0,0),'cc7b13ffcd2ddd51')
ca(tok(23,p),9,mem(tr(jsonAsm,'System.Text.Json.Serialization.JsonPropertyNameAttribute'),'.ctor',V,STR),bytes([1,0])+ser('spawnChancePercent')+bytes(2))
Main=typedef('UmaBotAPI.ServerMain',O);impl(Main,Load)
for n,t in [('json',JU),('helper',MH),('bots',BotTable),('templates',TemplateTable),('presets',PresetHelper)]:field(n,cl(t))
# Mirror the actual DI attribute signature and singleton configuration, with own priority.
injectctor=mem(Inject,'.ctor',V,vt(Injection),I)
val=bytes.fromhex('010002000000ffffff7f020054556953505461726b6f762e44492e416e6e6f746174696f6e732e496e6a656374696f6e547970652c2053505461726b6f762e44492c2056657273696f6e3d352e302e302e302c2043756c747572653d6e65757472616c2c205075626c69634b6579546f6b656e3d6e756c6c0d496e6a656374696f6e547970650100000054080c547970655072696f72697479eb930400')
ca(Main,3,injectctor,val)
sicInject=val
md('mainctor','.ctor',V,cl(JU),cl(MH),cl(BotTable),cl(TemplateTable),cl(PresetHelper),flags=0x1886,names=['json','helper','bots','templates','presets']);a=IL().arg(0).call(objctor)
for i,n in enumerate(['json','helper','bots','templates','presets'],1):a.arg(0).arg(i);setf(a,fields[n])
ret(a,'mainctor')
md('load','OnLoadAsync',cl(Task),vt(Cancel),flags=0x1e6,names=['cancellationToken'])
md('score','ScoreBuild',D,gen(SList,cl(Item)),STR,STR,flags=0x81,names=['items','role','kind'])
md('addweapon','AddWeapon',V,STR,STR,STR,I,I,flags=0x81,names=['role','template','label','slot','weight'])
md('barrett','DiscoverBarrett',V,STR,flags=0x81,names=['role'])
md('upgradeammo','PremiumNativeAmmo',gdict(vt(Mongo),D),gdict(vt(Mongo),D),flags=0x81,names=['nativePool'])
md('safeadd','SafeAddWeapon',V,STR,STR,STR,I,I,flags=0x81,names=['role','template','label','slot','weight'])
md('safebarrett','SafeDiscoverBarrett',V,STR,flags=0x81,names=['role'])
getasm=mem(Asm,'GetExecutingAssembly',cl(Asm),instance=False);wait=mem(Task,'Wait',V);completed=mem(Task,'get_CompletedTask',cl(Task),instance=False)
getbase=mem(Location,'get_Base',cl(LB));bsp=gen(SList,cl(Boss));getsp=mem(LB,'get_BossLocationSpawn',bsp);addsp=mem(ts(bsp),'Add',V,VAR);bctor=mem(Boss,'.ctor',V)
nd=generic(Null,D,value=True);nb=generic(Null,B,value=True);ndc=mem(ts(nd),'.ctor',V,VAR);nbc=mem(ts(nb),'.ctor',V,VAR)
log=mem(Console,'WriteLine',V,STR,instance=False)
# The runtime works exclusively from existing template and preset IDs in the user's game.
# Never add a new weapon unless both a valid installed build and ammo pool were located.
M=vt(Mongo);itemls=gen(SList,cl(Item));buildls=gen(SList,cl(ItemBuild));presetls=gen(SList,cl(Preset))
prdict=gdict(M,D);typdict=gdict(STR,cl(BotType));tdict=gdict(M,cl(Template));amdict=gdict(STR,prdict);bdict=gdict(M,buildls);eqdict=gdict(vt(EquipSlot),prdict)
def refdict(sg,n,ret,*args):return mem(ts(sg),n,ret,*args)
def tryget(sg):return refdict(sg,'TryGetValue',B,VAR,b'\x10\x13\x01')
def getitem(sg):return refdict(sg,'get_Item',b'\x13\x01',VAR)
def setitem(sg):return refdict(sg,'set_Item',V,VAR,b'\x13\x01')
def listcount(sg):return mem(ts(sg),'get_Count',I)
def listitem(sg):return mem(ts(sg),'get_Item',VAR,I)
def newlist(sg):return mem(ts(sg),'.ctor',V)
def listadd(sg):return mem(ts(sg),'Add',V,VAR)
gettypes=mem(BotTable,'get_Types',typdict)
staticfield('profiles',typdict)
gettemplates=mem(TemplateTable,'get_Items',tdict)
getprices=mem(TemplateTable,'get_Prices',prdict)
getinventory=mem(BotType,'get_BotInventory',cl(Inventory))
getammo=mem(Inventory,'get_Ammo',amdict)
getbuilds=mem(Inventory,'get_WeaponBuilds',bdict)
setbuilds=mem(Inventory,'set_WeaponBuilds',V,bdict)
getequipment=mem(Inventory,'get_Equipment',eqdict)
getprop=mem(Template,'get_Properties',cl(Properties))
getcal=mem(Properties,'get_AmmoCaliber',STR);getcalnative=mem(Properties,'get_Caliber',STR)
getstat=mem(ts(nd),'GetValueOrDefault',VAR)
getergo=mem(Properties,'get_Ergonomics',nd);getrecoil=mem(Properties,'get_Recoil',nd)
getitems=mem(ItemBuild,'get_Items',itemls)
gettpl=mem(Item,'get_Template',M)
getpresets=mem(PresetHelper,'GetPresets',presetls,M)
presetitems=mem(Preset,'get_Items',itemls)
mongo=mem(Mongo,'op_Implicit',M,STR,instance=False)
emptystr=mem(tr(rt,'System.String'),'IsNullOrEmpty',B,STR,instance=False)
# Score a complete native build by installed component count and catalogue value.
a=IL().arg(1).branch(0x39,'none').arg(1).cv(listcount(itemls)).i(2).branch(0x3f,'none')
a.arg(1).cv(listcount(itemls)).b(0x6c);db(a,15000).b(0x5a).store(1)
a.i(0).store(0).branch(0x38,'test').lab('loop')
a.arg(0);getf(a,fields['templates']);a.cv(getprices).branch(0x39,'stats')
a.arg(0);getf(a,fields['templates']);a.cv(getprices).arg(1).ld(0).cv(listitem(itemls)).cv(gettpl).b(0x12,2).cv(tryget(prdict)).branch(0x39,'stats')
a.ld(1).ld(2).b(0x58).store(1)
a.lab('stats').arg(0);getf(a,fields['templates']);a.cv(gettemplates).arg(1).ld(0).cv(listitem(itemls)).cv(gettpl).b(0x12,3).cv(tryget(tdict)).branch(0x39,'next')

# Rank only existing SPT builds. Give each accessory category at most one bonus.
kind=mem(Properties,'get_WeapClass',STR)
parent=mem(Template,'get_Parent',M)
classes=tr(core,'SPTarkov.Server.Core.Models.Enums.BaseClasses')
sameClass=mem(Mongo,'op_Equality',B,M,M,instance=False)
equals=mem(tr(rt,'System.String'),'op_Equality',B,STR,STR,instance=False)
a.ld(0).branch(0x39,'mods')
for flag,terms,types,bonus in [
 (6,['SILENCER'],None,650000),
 (7,['ASSAULT_SCOPE','OPTIC_SCOPE'],['sniperRifle','marksmanRifle','sniper','dmr'],520000),
 (8,['COLLIMATOR','COMPACT_COLLIMATOR'],['pistol','smg','assaultRifle','assaultCarbine','submachineGun'],310000)]:
 tag='bonus'+str(flag)
 a.ld(flag).branch(0x3a,tag+'end')
 for term in terms:a.ld(3).cv(parent).op(0x7e,mr(classes,term,b'\x06'+M)).call(sameClass).branch(0x3a,tag+'found')
 a.branch(0x38,tag+'end').lab(tag+'found')
 for val in types or ['bossumastaygold','followerumacafe','followerumarice','followerumarudolf']:
  a.arg(3 if types else 2).s(val).call(equals).branch(0x3a,tag+'yes')
 a.branch(0x38,tag+'end').lab(tag+'yes').i(1).store(flag).ld(1);db(a,bonus).b(0x58).store(1).lab(tag+'end')
a.lab('mods')
a.ld(3).cv(getprop).store(4).ld(4).branch(0x39,'next')
# In-game component stat modifiers, on top of price and completeness.
a.ld(4).cv(getergo).store(5).ld(1).b(0x12,5).call(getstat);db(a,1100).b(0x5a,0x58).store(1)
a.ld(4).cv(getrecoil).store(5).ld(1).b(0x12,5).call(getstat);db(a,1600).b(0x5a,0x59).store(1)
a.lab('next').ld(0).i(1).b(0x58).store(0).lab('test').ld(0).arg(1).cv(listcount(itemls)).branch(0x3f,'loop').ld(1).ret().lab('none');db(a,-1);ret(a,'score',[I,D,D,cl(Template),cl(Properties),nd,I,I,I])
# AddWeapon(role,tpl,label)
# Locals: 0 MongoId; 1 Template; 2 target; 3 inventory; 4 caliber;
# 5 ammo pool; 6 best item list; 7 best score; 8 source bot; 9 source inventory;
# 10 native builds map; 11 native build list; 12 index; 13 candidate items;
# 14 candidate score; 15 presets; 16 target builds; 17 target weapon pool;
# 18 native ammo map; 19 all item templates; 20 target ammo map.
a=IL().arg(2).call(mongo).store(0)
a.arg(0);getf(a,fields['templates']);a.cv(gettemplates).store(19).ld(19).ld(0).b(0x12,1).cv(tryget(tdict)).branch(0x39,'skip')
a.ld(1).cv(getprop).branch(0x39,'skip').ld(1).cv(getprop).cv(getcalnative).store(4).ld(4).call(emptystr).branch(0x39,'caliber_ready')
a.ld(1).cv(getprop).cv(getcal).store(4).lab('caliber_ready').ld(4).call(emptystr).branch(0x3a,'skip')
a.arg(0);a.b(0x26).lf('profiles').arg(1).b(0x12,2).cv(tryget(typdict)).branch(0x39,'skip')
a.ld(2).cv(getinventory).store(3).ld(3).branch(0x39,'skip')
a.ld(3).cv(getammo).store(20).ld(20).branch(0x39,'skip')
# Retain known premium ammo if already supplied by our JSON.
a.ld(20).ld(4).b(0x12,5).cv(tryget(amdict)).b(0x26)
db(a,-1);a.store(7)
# Use the actual 5.0 bot build database; choose the most valuable complete build.
for role in ['pmcusec','pmcbear','pmcbot','exusec','bossknight','followerbigpipe','followerbirdeye','bossgluhar','followersanitar','bosskilla','bossbully','assault']:
 p='source_'+role
 a.arg(0);getf(a,fields['bots']);a.cv(gettypes).s(role).b(0x12,8).cv(tryget(typdict)).branch(0x39,p+'end')
 a.ld(8).cv(getinventory).store(9).ld(9).branch(0x39,p+'end')
 # Ammo fallback: copy a native pool only, not a fictional cartridge ID.
 a.ld(5).branch(0x3a,p+'build').ld(9).cv(getammo).store(18).ld(18).branch(0x39,p+'build')
 a.ld(18).ld(4).b(0x12,5).cv(tryget(amdict)).b(0x26)
 a.lab(p+'build').ld(9).cv(getbuilds).store(10).ld(10).branch(0x39,p+'end')
 a.ld(10).ld(0).b(0x12,11).cv(tryget(bdict)).branch(0x39,p+'end').ld(11).branch(0x39,p+'end')
 a.i(0).store(12).branch(0x38,p+'test').lab(p+'loop')
 a.ld(11).ld(12).cv(listitem(buildls)).cv(getitems).store(13)
 a.arg(0).ld(13).arg(1).ld(1).cv(getprop).cv(kind).call(methods['score']).store(14).ld(14).ld(7).branch(0x3e,p+'next')
 a.ld(13).store(6).ld(14).store(7)
 a.lab(p+'next').ld(12).i(1).b(0x58).store(12).lab(p+'test').ld(12).ld(11).cv(listcount(buildls)).branch(0x3f,p+'loop').lab(p+'end')
# A weapon is eligible only when its ammo is available through the installed data.
a.ld(5).branch(0x39,'skip').ld(5).cv(refdict(prdict,'get_Count',I)).branch(0x39,'skip')
# Prefer modded native NPC builds. If absent, consult installed presets.
a.ld(6).branch(0x3a,'choose')
a.arg(0);getf(a,fields['presets']);a.ld(0).cv(getpresets).store(15).ld(15).branch(0x39,'choose')
a.i(0).store(12).branch(0x38,'ptest').lab('ploop')
a.ld(15).ld(12).cv(listitem(presetls)).cv(presetitems).store(13).arg(0).ld(13).arg(1).ld(1).cv(getprop).cv(kind).call(methods['score']).store(14).ld(14).ld(7).branch(0x3e,'pnext')
a.ld(13).store(6).ld(14).store(7)
a.lab('pnext').ld(12).i(1).b(0x58).store(12).lab('ptest').ld(12).ld(15).cv(listcount(presetls)).branch(0x3f,'ploop')
a.lab('choose').ld(6).branch(0x39,'skip')
# Build dictionary and target weapon list must exist; add only to our custom inventory.
a.ld(3).cv(getequipment).arg(4).b(0x12,17).cv(tryget(eqdict)).branch(0x39,'skip').ld(17).branch(0x39,'skip')
a.ld(3).cv(getbuilds).store(16).ld(16).branch(0x3a,'havebuilds')
a.new(refdict(bdict,'.ctor',V)).store(16).ld(3).ld(16).cv(setbuilds)
a.lab('havebuilds')
a.ld(16).ld(0).new(newlist(buildls)).b(0x25).new(mem(ItemBuild,'.ctor',V)).b(0x25);db(a,1).cv(mem(ItemBuild,'set_Weight',V,D)).b(0x25).ld(6).cv(mem(ItemBuild,'set_Items',V,itemls)).cv(listadd(buildls)).cv(setitem(bdict))
# Keep a premium ammo pool available for chosen caliber; reference only, no mutation.
a.ld(20).ld(4).arg(0).ld(5).call(methods['upgradeammo']).cv(setitem(amdict))
a.ld(17).ld(0).arg(5).b(0x6c).cv(setitem(prdict))
# Enable holsters only after registration of a real build and ammunition.
chanceType=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.Chances')
a.arg(4).i(12).branch(0x40,'registered')
a.ld(2).cv(mem(BotType,'get_BotChances',cl(chanceType))).cv(mem(chanceType,'get_EquipmentChances',gdict(STR,D))).s('Holster')
db(a,100).cv(setitem(gdict(STR,D))).lab('registered')
a.s('[UmaBotAPI] loadout added: ').arg(3).call(mem(tr(rt,'System.String'),'Concat',STR,STR,STR,instance=False)).call(log).ret()
a.lab('skip').s('[UmaBotAPI] absent or no compatible native build/ammo: ').arg(3).call(mem(tr(rt,'System.String'),'Concat',STR,STR,STR,instance=False)).call(log)
ret(a,'addweapon',[M,cl(Template),cl(BotType),cl(Inventory),STR,prdict,itemls,D,cl(BotType),cl(Inventory),bdict,buildls,I,itemls,D,presetls,bdict,prdict,amdict,tdict,amdict])
# Optional Barrett family: discover a real installed weapon template by name,
# then enforce the same validity checks as any other weapon. No guessed item IDs.
KVP=tr(rt,'System.Collections.Generic.KeyValuePair`2')
IE=tr(rt,'System.Collections.Generic.IEnumerator`1')
IE0=tr(rt,'System.Collections.IEnumerator')
Disposable=tr(rt,'System.IDisposable')
Compare=tr(rt,'System.StringComparison')
kvp=generic(KVP,M,cl(Template),value=True)
enumerable=gen(Enum,kvp);enumerator=gen(IE,kvp)
iterref=mem(ts(enumerable),'GetEnumerator',gen(IE,VAR))
current=mem(ts(enumerator),'get_Current',VAR)
getvalue=mem(ts(kvp),'get_Value',b'\x13\x01')
move=mem(IE0,'MoveNext',B)
dispose=mem(Disposable,'Dispose',V)
templname=mem(Template,'get_Name',STR);templid=mem(Template,'get_Id',M)
idxof=mem(tr(rt,'System.String'),'IndexOf',I,STR,vt(Compare))
tostring=mem(Mongo,'op_Implicit',STR,M,instance=False)
a=IL().arg(0);getf(a,fields['templates']);a.cv(gettemplates).cv(iterref).store(0).branch(0x38,'test').lab('loop')
a.ld(0).cv(current).store(1).b(0x12,1).call(getvalue).store(2)
a.ld(2).cv(templname).store(3).ld(3).call(emptystr).branch(0x3a,'test')
a.ld(3).s('barrett').i(5).cv(idxof).i(0).branch(0x3f,'test') # OrdinalIgnoreCase
a.ld(2).cv(getprop).branch(0x39,'test').ld(2).cv(getprop).cv(mem(Properties,'get_WeapClass',STR)).call(emptystr).branch(0x3a,'test')
a.arg(0).arg(1).ld(2).cv(templid).call(tostring).ld(3).i(10).i(120).call(methods['addweapon'])
a.lab('test').ld(0).cv(move).branch(0x3a,'loop').ld(0).cv(dispose)
ret(a,'barrett',[enumerator,kvp,cl(Template),STR])
# Optional equipment failures must not abort registration or spawn setup.
Exception=tr(rt,'System.Exception')
exmessage=mem(Exception,'get_Message',STR)
concat3=mem(tr(rt,'System.String'),'Concat',STR,STR,STR,STR,instance=False)
for key,method,args,labelarg in [('safeadd','addweapon',5,3),('safebarrett','barrett',1,1)]:
 a=IL().lab('try').arg(0)
 for idx in range(1,args+1):a.arg(idx)
 a.call(methods[method]).branch(0xdd,'done').lab('tryend').lab('catch').store(0)
 a.s('[UmaBotAPI] optional loadout skipped: ').arg(labelarg).ld(0).cv(exmessage).call(concat3).call(log).branch(0xdd,'done').lab('catchend').lab('done')
 a.eh.append(('try','tryend','catch','catchend',Exception))
 ret(a,key,[cl(Exception)])
# Copy the installed game's ammo pool (never mutate vanilla); favor the entry
# with the highest in-game penetration stat. Other candidates remain available.
akvp=generic(KVP,M,D,value=True);aenum=gen(IE,akvp)
aiter=mem(ts(gen(Enum,akvp)),'GetEnumerator',gen(IE,VAR))
acur=mem(ts(aenum),'get_Current',VAR)
akey=mem(ts(akvp),'get_Key',VAR);aval=mem(ts(akvp),'get_Value',b'\x13\x01')
ni=generic(Null,I,value=True);nidefault=mem(ts(ni),'GetValueOrDefault',VAR)
pen=mem(Properties,'get_PenetrationPower',ni)
a=IL().new(refdict(prdict,'.ctor',V)).store(0).arg(1).cv(aiter).store(1).i(-1).store(6).branch(0x38,'test').lab('loop')
a.ld(1).cv(acur).store(2).b(0x12,2).call(akey).store(3)
a.ld(0).ld(3).b(0x12,2).call(aval).cv(setitem(prdict))
a.arg(0);getf(a,fields['templates']);a.cv(gettemplates).ld(3).b(0x12,4).cv(tryget(tdict)).branch(0x39,'test')
a.ld(4).cv(getprop).branch(0x39,'test').ld(4).cv(getprop).cv(pen).store(5).b(0x12,5).call(nidefault).store(7)
a.ld(7).ld(6).branch(0x3e,'test').ld(7).store(6).ld(3).store(8)
a.lab('test').ld(1).cv(move).branch(0x3a,'loop').ld(1).cv(dispose)
a.ld(6).i(0).branch(0x3e,'return').ld(0).ld(8);db(a,1000).cv(setitem(prdict))
a.lab('return').ld(0);ret(a,'upgradeammo',[prdict,aenum,akvp,M,cl(Template),ni,I,I,M])

import itertools
String=tr(rt,'System.String')
lower=mem(String,'ToLowerInvariant',STR)
equals=mem(String,'op_Equality',B,STR,STR,instance=False)
cat=mem(String,'Concat',STR,STR,STR,instance=False)
Tier=tr(core,'SPTarkov.Server.Core.Utils.Json.ListOrT`1')
tier=gen(Tier,STR)
suplist=gen(SList,cl(Support))
groups=gen(SList,bsp)
rolls=gdict(STR,groups)
def newobj(s):return mem(ts(s),'.ctor',V)
def append(s):return mem(ts(s),'Add',V,VAR)
def iterable(s):return mem(ts(gen(Enum,s)),'GetEnumerator',gen(IE,VAR))
def currentof(s):return mem(ts(gen(IE,s)),'get_Current',VAR)

staticfield('native',typdict)
staticfield('leader',cl(BotType));staticfield('escort',cl(BotType))
for slot in ['chosen','one','two','three']:staticfield(slot,cl(BotType))
staticfield('nextGuard',I)
staticfield('festival',B)
extraSlots=['racer'+str(i) for i in range(4,16)]
for slot in extraSlots:staticfield(slot,cl(BotType))
staticfield('escortSlot',I)
ca(fields['escortSlot'],1,mem(tr(rt,'System.ThreadStaticAttribute'),'.ctor',V),bytes([1,0,0,0]))
Point=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.SpawnPointParam')
rnd=tr(rt,'System.Random')
md('squad','MakeSquad',cl(Boss),STR,STR,STR,B,flags=0x86,names=['leader','zone','primary','forceSpawn'])
a=IL().new(bctor)
for key,arg in [('BossName',1),('BossZone',2),('BossEscortType',3)]:
 a.b(0x25).arg(arg).cv(mem(Boss,'set_'+key,V,STR))
for key,value in [('BossDifficulty','impossible'),('BossEscortAmount','3'),('BossEscortDifficulty','impossible'),('TriggerId',''),('TriggerName','')]:
 a.b(0x25).s(value).cv(mem(Boss,'set_'+key,V,STR))
for key,value in [('BossChance',100.),('Time',-1.)]:
 a.b(0x25);db(a,value).new(ndc).cv(mem(Boss,'set_'+key,V,nd))
for key in ['IsBossPlayer','ForceSpawn','IgnoreMaxBots','IsRandomTimeSpawn']:
 a.b(0x25)
 if key in ['ForceSpawn','IgnoreMaxBots']:a.arg(4)
 else:a.i(0)
 a.new(nbc).cv(mem(Boss,'set_'+key,V,nb))
a.b(0x25);liststr(a,['regular','pve']);a.cv(mem(Boss,'set_SpawnMode',V,gen(Enum,STR)))
ret(a,'squad')
Hash=tr(co,'System.Collections.Generic.HashSet`1')
ms=gen(Hash,M);pieces=gdict(STR,ms);mods=gdict(M,pieces)
getmods=mem(Inventory,'get_Mods',mods)
slotname=mem(Item,'get_SlotId',STR)
getdefault=mem(PresetHelper,'GetDefaultPreset',cl(Preset),M)
md('gear','EquipArmor',V,STR,STR,flags=0x81,names=['role','template'])
a=IL().arg(2).call(mongo).store(0).arg(0);a.b(0x26)
a.lf('profiles').arg(1).cv(getitem(typdict)).cv(getinventory).cv(getmods).ld(0).b(0x12,1).cv(tryget(mods)).b(0x26)
a.ld(1).branch(0x3a,'have').new(newobj(pieces)).store(1).arg(0);a.b(0x26)
a.lf('profiles').arg(1).cv(getitem(typdict)).cv(getinventory).cv(getmods).ld(0).ld(1).cv(setitem(mods)).lab('have')
a.arg(0);getf(a,fields['presets']);a.ld(0).cv(getdefault).store(2)
a.ld(2).branch(0x39,'missing').ld(2).cv(presetitems).store(3)
a.ld(3).branch(0x39,'missing').i(0).store(4).branch(0x38,'test').lab('loop')
a.ld(3).ld(4).cv(listitem(itemls)).store(5).ld(5).cv(slotname).store(6)
a.ld(6).call(emptystr).branch(0x3a,'next')
a.ld(6).cv(lower).store(7)
for skip in ['front_plate','back_plate','mod_equipment','mod_equipment_000','mod_equipment_001','mod_nvg','mod_mount','mod_mount_000','mod_flashlight']:
 a.ld(7).s(skip).call(equals).branch(0x3a,'next')
a.ld(7).s('mod_').cv(mem(String,'StartsWith',B,STR)).branch(0x3a,'next')
a.ld(1).ld(6).new(newobj(ms)).b(0x25).ld(5).cv(gettpl).cv(mem(ts(ms),'Add',B,VAR)).b(0x26).cv(setitem(pieces))
a.lab('next').ld(4).i(1).b(0x58).store(4).lab('test').ld(4).ld(3).cv(listcount(itemls)).branch(0x3f,'loop').ret()
a.lab('missing').s('[UmaBotAPI] No default armor preset: ').arg(2).call(cat).call(log)
ret(a,'gear',[M,pieces,cl(Preset),itemls,I,cl(Item),STR,STR])
md('safegear','TryEquipArmor',V,STR,STR,flags=0x81)
a=IL().lab('start').arg(0).arg(1).arg(2).call(methods['gear']).branch(0xdd,'done').lab('catch').b(0x26)
a.s('[UmaBotAPI] Armor preset unavailable for ').arg(1).call(cat).call(log).branch(0xdd,'done').lab('done')
a.eh.append(('start','catch','catch','done',Exception));ret(a,'safegear')
# Keep profiles private, changing only the template passed to the native cloning routine.
staticfield('self',cl(Main))
staticfield('ticketPath',STR)
staticfield('wave',cl(Boss));staticfield('mapKey',STR);staticfield('selected',B)
getpath=mem(MH,'GetAbsolutePathToModFolder',STR,cl(Asm))
path=tr(rt,'System.IO.Path')
combine=mem(path,'Combine',STR,STR,STR,instance=False)
deserialize=mem(JU,'DeserializeFromFile',OBJ,STR,cl(Type))
astype=mem(Type,'GetTypeFromHandle',cl(Type),vt(Handle),instance=False)
# Shared instance for SIC and the location patch.
staticfield('settings',cl(Settings));staticfield('settingsPath',STR)
opts=tr(jsonAsm,'System.Text.Json.JsonSerializerOptions')
serializer=tr(jsonAsm,'System.Text.Json.JsonSerializer')
fileType=tr(rt,'System.IO.File')
md('repair','RecoverConfig',V,flags=0x91,instance=False)
a=IL().lab('try').lf('settingsPath').call(mem(fileType,'Exists',B,STR,instance=False)).branch(0x39,'new')
# Keep the original and never overwrite a backup.
a.lf('settingsPath').lf('settingsPath').s('.invalid-').call(cat).call(mem(path,'GetRandomFileName',STR,instance=False)).call(cat)
a.call(mem(fileType,'Move',V,STR,STR,instance=False))
a.lab('new').lf('settingsPath').s('{"spawnChancePercent": 80}').call(mem(fileType,'WriteAllText',V,STR,STR,instance=False))
a.branch(0xdd,'done').lab('catch').b(0x26).s('[UmaBotAPI] Cannot recreate config.json. Check file permissions.').call(log).branch(0xdd,'done').lab('done')
a.eh.append(('try','catch','catch','done',Exception))
ret(a,'repair')
# A saved change updates the existing SIC object before the next location roll.
dateType=tr(rt,'System.DateTime')
staticfield('lastWrite',vt(dateType))
mtime=mem(fileType,'GetLastWriteTimeUtc',vt(dateType),STR,instance=False)
same=mem(dateType,'op_Equality',B,vt(dateType),vt(dateType),instance=False)
md('reload','RefreshFromDisk',V,flags=0x96,instance=False)
a=IL().lab('try').lf('settingsPath').call(mtime).store(0).ld(0).lf('lastWrite').call(same).branch(0x3a,'ok')
a.lf('settingsPath').call(mem(fileType,'ReadAllText',STR,STR,instance=False)).op(0xd0,Settings).call(astype)
a.new(mem(opts,'.ctor',V)).b(0x25).i(1).cv(mem(opts,'set_PropertyNameCaseInsensitive',V,B))
a.call(mem(serializer,'Deserialize',OBJ,STR,cl(Type),cl(opts),instance=False)).op(0x74,Settings).store(1)
a.lf('settings').ld(1).cv(methods['getChance']).cv(methods['setChance']).ld(0).sf('lastWrite')
a.lab('ok').branch(0xdd,'done').lab('catch').b(0x26).s('[UmaBotAPI] Config unavailable, keeping current chance.').call(log).branch(0xdd,'done').lab('done')
a.eh.append(('try','catch','catch','done',Exception))
ret(a,'reload',[vt(dateType),cl(Settings)])
md('initcfg','.cctor',V,flags=0x1891,instance=False)
a=IL().new(methods['cfgCtor']).sf('settings').lab('try').call(getasm).cv(mem(Asm,'get_Location',STR))
a.call(mem(path,'GetDirectoryName',STR,STR,instance=False)).s('config.json').call(combine).sf('settingsPath')
a.lf('settingsPath').call(mtime).sf('lastWrite')
a.lf('settingsPath').call(mem(tr(rt,'System.IO.File'),'ReadAllText',STR,STR,instance=False)).op(0xd0,Settings).call(astype)
a.new(mem(opts,'.ctor',V)).b(0x25).i(1).cv(mem(opts,'set_PropertyNameCaseInsensitive',V,B))
a.call(mem(serializer,'Deserialize',OBJ,STR,cl(Type),cl(opts),instance=False)).op(0x74,Settings).store(0)
a.ld(0).branch(0x3a,'loaded').call(methods['repair']).branch(0xdd,'done').lab('loaded').ld(0).sf('settings').lab('ok').branch(0xdd,'done')
a.lab('catch').b(0x26).call(methods['repair']).s('[UmaBotAPI] Missing or invalid config.json, using 80%.').call(log).branch(0xdd,'done')
a.lab('missing').b(0x26).call(methods['repair']).branch(0xdd,'done')
a.lab('other').b(0x26).s('[UmaBotAPI] Config read error, using 80%.').call(log).branch(0xdd,'done').lab('done')
a.eh.append(('try','catch','catch','missing',tr(jsonAsm,'System.Text.Json.JsonException')))
a.eh.append(('try','catch','missing','other',tr(rt,'System.IO.FileNotFoundException')))
a.eh.append(('try','catch','other','done',Exception))
a.call(methods['reload'])
ret(a,'initcfg',[cl(Settings)])
# Independent percentage conditional on the usual UMA spawn roll. Missing file = classic.
md('grandChance','GrandPrixChance',I,flags=0x96,instance=False)
a=IL().i(0).store(0).lab('try').lf('settingsPath').call(mem(path,'GetDirectoryName',STR,STR,instance=False)).s('GrandPrix.txt').call(combine).store(1)
a.ld(1).call(mem(fileType,'Exists',B,STR,instance=False)).branch(0x39,'none')
a.ld(1).call(mem(fileType,'ReadAllText',STR,STR,instance=False)).call(mem(tr(rt,'System.Int32'),'Parse',I,STR,instance=False)).i(0).i(100).call(clamp).store(0)
a.lab('none').branch(0xdd,'done').lab('catch').b(0x26).s('[UmaBotAPI] Invalid GrandPrix.txt, classic raid').call(log).branch(0xdd,'done').lab('done').ld(0)
a.eh.append(('try','catch','catch','done',Exception))
ret(a,'grandChance',[I,STR])
md('passes','PassesSpawnRoll',B,I,flags=0x96,instance=False,names=['roll'])
ret(IL().arg(0).lf('settings').cv(methods['getChance']).b(0xfe,0x04),'passes')
percentToString=mem(tr(rt,'System.Convert'),'ToString',STR,I,instance=False)
md('ticket','PublishLocalWave',V,STR,flags=0x96,instance=False)
save=mem(tr(rt,'System.IO.File'),'WriteAllText',V,STR,STR,instance=False)
a=IL().lab('try').lf('ticketPath').arg(0).call(save).branch(0xdd,'done').lab('catch').store(0)
a.s('[UmaBotAPI] local handoff failed: ').ld(0).cv(exmessage).call(cat).call(log).branch(0xdd,'done').lab('done')
a.eh.append(('try','catch','catch','done',Exception))
ret(a,'ticket',[cl(Exception)])
md('install','Install',V,flags=0x81)
a=IL().s('[UmaBotAPI] Uma Elite Bosses 1.6.3 startup').call(log).lab('try').arg(0).call(methods['install']).branch(0xdd,'done').lab('tryend').lab('catch').store(0)
a.s('[UmaBotAPI] Installation failed: ').ld(0).cv(exmessage).call(cat).call(log).branch(0xdd,'done').lab('catchend').lab('done')
a.eh.append(('try','tryend','catch','catchend',Exception))
a.call(completed);ret(a,'load',[cl(Exception)])
a=IL().arg(0).sf('self').arg(0);getf(a,fields['bots']);a.cv(gettypes).sf('native')
a.new(newobj(typdict)).sf('profiles').arg(0);getf(a,fields['helper']);a.call(getasm).cv(getpath).store(0)
a.ld(0).s('uma-local-wave.txt').call(combine).sf('ticketPath').s('').call(methods['ticket'])
for _,name,*_ in roles:
 a.arg(0);getf(a,fields['json']);a.ld(0).s('db/bots/sharedTypes/'+name+'.json').call(combine).op(0xd0,BotType).call(astype).cv(deserialize).op(0x74,BotType).store(1)
 a.ld(1).branch(0x39,'missing').ld(1).cv(getinventory).branch(0x39,'missing')
 a.lf('profiles').s(name).ld(1).cv(setitem(typdict))
for _,name,*_ in roles:
 for label,tpl,slot,weight in weapons[name]:a.arg(0).s(name).s(tpl).s(name+' '+label).i(slot).i(weight).call(methods['safeadd'])
 if name=='bossumarudolf':a.arg(0).s(name).call(methods['safebarrett'])
 for template in ('5b44cd8b86f774503d30cba2','5ca20ee186f774799474abc2' if name.startswith('boss') else '5aa7e276e5b5b000171d0647'):
  a.arg(0).s(name).s(template).call(methods['safegear'])
a.s('[UmaBotAPI] Profiles loaded; installing server hooks').call(log)
a.s('rivalia.umabotapi').new(mem(Harmony,'.ctor',V,STR)).call(getasm).cv(mem(Harmony,'PatchAll',V,cl(Asm)))
a.s('[UmaBotAPI] Uma Elite Bosses 1.6.3 ready: 17 private profiles / native AI').call(log).branch(0x38,'done')
a.lab('missing').s('[UmaBotAPI] Incomplete profile - disabled').call(log)
a.lab('done');ret(a,'install',[STR,cl(BotType)])
# Is a native boss role already referenced on this map?
md('free','IsAvailable',B,bsp,STR,STR,flags=0x96,instance=False)
a=IL().i(0).store(0).branch(0x38,'test').lab('loop').arg(0).ld(0).cv(listitem(bsp)).store(1)
a.ld(1).branch(0x39,'next')
for prop,num in [('BossName',1),('BossEscortType',2)]:
 get=mem(Boss,'get_'+prop,STR)
 a.ld(1).cv(get).call(emptystr).branch(0x3a,prop).ld(1).cv(get).cv(lower).arg(num).call(equals).branch(0x3a,'busy').lab(prop)
a.lab('next').ld(0).i(1).b(0x58).store(0).lab('test').ld(0).arg(0).cv(listcount(bsp)).branch(0x3f,'loop')
for num in (1,2):
 a.lf('native').arg(num).cv(mem(ts(typdict),'ContainsKey',B,VAR)).branch(0x3a,'key'+str(num))
 a.s('[UmaBotAPI] Missing native template: ').arg(num).call(cat).call(log).i(0).ret().lab('key'+str(num))
a.i(1).ret().lab('busy').s('[UmaBotAPI] Existing wave uses role pair: ').arg(1).call(cat).call(log).i(0);ret(a,'free',[I,cl(Boss)])
def patchclass(name,kind,target):
 typ=typedef('UmaBotAPI.'+name,O)
 ca(typ,3,mem(HP,'.ctor',V,cl(Type),STR),b'\x01\x00'+ser(kind+', SPTarkov.Server.Core')+ser(target)+b'\x00\x00')
patchclass('RaidPatch','SPTarkov.Server.Core.Services.InRaid.LocationLifecycleService','GenerateLocationAndLoot')
md('raid','Postfix',V,STR,cl(LB),flags=0x96,instance=False,names=['__1','__result'])
ca(methods['raid'],0,mem(tr(HLib,'HarmonyLib.HarmonyPostfix'),'.ctor',V),bytes([1,0,0,0]))
md('place','PlaceSquad',V,STR,cl(LB),flags=0x96,instance=False,names=['map','location'])
a=IL().i(0).sf('festival').i(0).sf('selected').b(0x14).sf('wave').s('').call(methods['ticket'])
a.arg(0).call(emptystr).branch(0x3a,'exit').arg(1).branch(0x39,'exit').arg(0).cv(lower).store(0)
for key in ['hideout','privatearea','develop']:a.ld(0).s(key).call(equals).branch(0x3a,'exit')
a.ld(0).sf('mapKey')
nextnum=mem(rnd,'Next',I,I)
# One roll per location generation. The final response may retry placement only.
a.call(methods['reload']).lab('roll').new(mem(rnd,'.ctor',V)).i(100).cv(nextnum).call(methods['passes']).branch(0x3a,'won')
a.s('[UmaBotAPI] ').lf('settings').cv(methods['getChance']).call(percentToString).call(cat).s('% roll missed on ').ld(0).call(cat).call(cat).call(log).ret()
a.lab('won').i(1).sf('selected').s('[UmaBotAPI] ').lf('settings').cv(methods['getChance']).call(percentToString).call(cat).s('% roll passed on ').ld(0).call(cat).call(cat).call(log)
a.ld(0).arg(1).call(methods['place'])
ret(a.lab('exit'),'raid',[STR])
a=IL().arg(0).store(0)
a.b(0x14).sf('leader').b(0x14).sf('escort').arg(1).cv(getsp).store(1).ld(1).branch(0x3a,'waves')
starts=mem(String,'StartsWith',B,STR)
a.new(newobj(bsp)).store(1).arg(1).ld(1).cv(mem(LB,'set_BossLocationSpawn',V,bsp))
a.s('[UmaBotAPI] Created missing wave list').call(log).lab('waves')
# Prefer combat roles on any raid map.
pairs_gz=[('bossGluhar','followerGluharAssault'),('bossKolontay','followerKolontayAssault')]
common=[('bossBully','followerBully'),('bossSanitar','followerSanitar')]
for leader,guard in pairs_gz+common+[('bossKojaniy','followerKojaniy')]:
 a.ld(1).s(leader.lower()).s(guard.lower()).call(methods['free']).branch(0x39,leader)
 a.s(leader).store(2).s(guard).store(3).branch(0x38,'ok').lab(leader)
 a.s('[UmaBotAPI] '+leader+' pair occupied or unavailable').call(log)
a.branch(0x38,'skip').lab('ok')
a.ld(0).s('sandbox').cv(mem(String,'StartsWith',B,STR)).branch(0x39,'points').s('ZoneSandbox').store(4).branch(0x38,'choose')
points=mem(LB,'get_SpawnPointParams',gen(Enum,cl(Point)))
a.lab('points').new(lc).store(5).arg(1).cv(points).branch(0x39,'default').arg(1).cv(points).cv(iterable(cl(Point))).store(6).branch(0x38,'test')
a.lab('loop').ld(6).cv(currentof(cl(Point))).cv(mem(Point,'get_BotZoneName',STR)).store(4)
a.ld(4).call(emptystr).branch(0x3a,'test').ld(5).ld(4).cv(mem(lsT,'Contains',B,VAR)).branch(0x3a,'test')
a.ld(5).ld(4).cv(la).lab('test').ld(6).cv(move).branch(0x3a,'loop').ld(6).cv(dispose)
a.ld(5).cv(listcount(ls)).branch(0x39,'default').s(',').ld(5).cv(mem(lsT,'ToArray',b'\x1d'+VAR)).call(mem(String,'Join',STR,STR,b'\x1d'+STR,instance=False)).store(4).branch(0x38,'choose')
a.lab('default').arg(1).cv(mem(LB,'get_OpenZones',STR)).store(4).ld(4).call(emptystr).branch(0x3a,'skip')
a.lab('choose').new(mem(rnd,'.ctor',V)).store(7)
nextnum=mem(rnd,'Next',I,I)
# Grand Prix: shuffle all sixteen identities once. Gold Ship has two roles.
a.ld(7).i(100).cv(nextnum).call(methods['grandChance']).b(0xfe,0x04).sf('festival')
a.lf('festival').branch(0x39,'classic')
unique=[r for r in roles if r[1]!='followerumagoldship']
assert len(unique)==len(set(r[2] for r in unique))==16
liststr(a,[r[1] for r in unique]);a.store(5)
for slot in ['chosen','one','two','three']+extraSlots:
 a.ld(7).ld(5).cv(listcount(ls)).cv(nextnum).store(8)
 a.ld(5).ld(8).cv(listitem(ls)).store(9)
 if slot!='chosen':
  a.ld(9).s('bossumagoldship').call(equals).branch(0x39,slot+'ready').s('followerumagoldship').store(9).lab(slot+'ready')
 a.lf('profiles').ld(9).cv(getitem(typdict)).sf(slot)
 a.ld(5).ld(8).cv(mem(lsT,'RemoveAt',V,I))
 a.s('[UmaBotAPI] Grand Prix '+slot+' = ').ld(9).call(cat).call(log)
a.branch(0x38,'picked').lab('classic')
# Independent draws without replacement among guards.
for pool,slots in [(bosses,['chosen']),(guards,['one','two','three'])]:
 liststr(a,[x[1] for x in pool]);a.store(5)
 if pool is guards:
  a.ld(9).s('bossumagoldship').call(equals).branch(0x39,'guardsReady')
  a.ld(5).s('followerumagoldship').cv(mem(lsT,'Remove',B,VAR)).b(0x26).lab('guardsReady')
 for slot in slots:
  a.ld(7).ld(5).cv(listcount(ls)).cv(nextnum).store(8)
  a.ld(5).ld(8).cv(listitem(ls)).store(9).lf('profiles').ld(9).cv(getitem(typdict)).sf(slot)
  a.ld(5).ld(8).cv(mem(lsT,'RemoveAt',V,I))
  a.s('[UmaBotAPI] '+slot+' = ').ld(9).call(cat).call(log)
a.lab('picked').i(0).sf('nextGuard')
a.lf('native').ld(2).cv(lower).cv(getitem(typdict)).sf('leader')
a.lf('native').ld(3).cv(lower).cv(getitem(typdict)).sf('escort')
a.ld(1).lf('self').ld(2).ld(4).ld(3).i(1).cv(methods['squad']).b(0x25).sf('wave').cv(addsp)
a.lf('festival').branch(0x39,'publish').lf('wave').s('15').cv(mem(Boss,'set_BossEscortAmount',V,STR))
a.lab('publish').ld(0).s('|').call(cat).ld(2).call(cat).s('|').call(cat).ld(3).call(cat).s('|').call(cat).ld(4).call(cat)
a.lf('festival').branch(0x39,'basic').s('|15').call(cat).call(methods['ticket']).s('[UmaBotAPI] Grand Prix 1+15 on ').branch(0x38,'maplog')
a.lab('basic').call(methods['ticket'])
a.s('[UmaBotAPI] 1+3 on ').lab('maplog').ld(0).call(cat).s(' as ').call(cat).ld(2).call(cat).s(' zone=').call(cat).ld(4).call(cat).call(log).ret()
a.lab('skip').s('[UmaBotAPI] Skipped: missing zones or native pair unavailable on ').ld(0).call(cat).call(log)
ret(a.lab('exit'),'place',[STR,bsp,STR,STR,STR,ls,gen(IE,cl(Point)),cl(rnd),I,STR])
# Return the selected profile by role name, before the generator makes its private copy.
patchclass('TemplatePatch','SPTarkov.Server.Core.Helpers.Bot.BotHelper','GetBotTemplate')
md('swap','Postfix',V,STR,b'\x10'+cl(BotType),flags=0x96,instance=False,names=['__0','__result'])
ca(methods['swap'],0,mem(tr(HLib,'HarmonyLib.HarmonyPostfix'),'.ctor',V),bytes([1,0,0,0]))
inc=mem(tr(ar('System.Threading',(10,0,0,0),'b03f5f7f11d50a3a'),'System.Threading.Interlocked'),'Increment',I,b'\x10'+I,instance=False)
a=IL().lf('wave').branch(0x39,'exit').arg(0).call(emptystr).branch(0x3a,'exit').arg(1).b(0x50).branch(0x39,'exit')
a.arg(0).cv(lower).store(1)
for prop,dest in [('BossName','leader'),('BossEscortType','guard')]:
 a.ld(1).lf('wave').cv(mem(Boss,'get_'+prop,STR)).cv(lower).call(equals).branch(0x3a,dest)
# Use the native role's actual voice bank for Stay Gold.
appearance=tr(core,'SPTarkov.Server.Core.Models.Eft.Common.Tables.Appearance')
look=mem(BotType,'get_BotAppearance',cl(appearance))
voice=mem(appearance,'get_Voice',prdict)
a.ret().lab('leader').lf('chosen').lf('profiles').s('bossumastaygold').cv(getitem(typdict)).branch(0x40,'readyLeader')
a.arg(1).b(0x50).cv(look).branch(0x39,'readyLeader')
a.arg(1).b(0x50).cv(look).cv(voice).branch(0x39,'readyLeader')
a.lf('chosen').cv(look).arg(1).b(0x50).cv(look).cv(voice).cv(mem(appearance,'set_Voice',V,prdict))
a.lab('readyLeader').arg(1).lf('chosen').b(0x51).s('[UmaBotAPI] leader template applied').call(log).ret()
a.lab('guard').lf('escortSlot').branch(0x39,'fallbackIndex')
a.lf('escortSlot').branch(0x38,'slotIndex')
a.lab('fallbackIndex').op(0x7f,fields['nextGuard']).call(inc)
a.lab('slotIndex').lf('festival').branch(0x39,'classicGuard').i(1).b(0x59).i(15).b(0x5e).store(0)
for num,slot in enumerate(['one','two','three']+extraSlots):
 a.ld(0).i(num).branch(0x40,'gp'+slot).arg(1).lf(slot).b(0x51).ret().lab('gp'+slot)
a.ret().lab('classicGuard').i(3).b(0x5e).store(0)
for num,slot in [(1,'one'),(2,'two'),(0,'three')]:
 a.ld(0).i(num).branch(0x40,slot).arg(1).lf(slot).b(0x51).s('[UmaBotAPI] guard '+slot+' template applied').call(log).ret().lab(slot)
ret(a.lab('exit'),'swap',[I,STR])
# Keep the reserved escort pool at three and select by the parallel worker's
# assigned index. GetBotTemplate can be called several times per profile.
details=tr(core,'SPTarkov.Server.Core.Models.Spt.Bots.BotGenerationDetails')
ctrl='SPTarkov.Server.Core.Controllers.BotController'
def prefix(key,name,*types):
 md(key,'Prefix',V,*types,flags=0x96,instance=False,names=name)
 ca(methods[key],0,mem(tr(HLib,'HarmonyLib.HarmonyPrefix'),'.ctor',V),bytes([1,0,0,0]))
def escortOnly(a):
 getRole=mem(details,'get_Role',STR)
 a.lf('wave').branch(0x39,'end').arg(0).branch(0x39,'end')
 a.arg(0).cv(getRole).call(emptystr).branch(0x3a,'end')
 a.arg(0).cv(getRole).cv(lower).lf('wave').cv(mem(Boss,'get_BossEscortType',STR)).cv(lower).call(equals).branch(0x39,'end')
patchclass('EscortBatchPatch',ctrl,'GenerateBotWave')
prefix('batch',['__2'],cl(details))
a=IL();escortOnly(a)
a.arg(0).lf('festival').branch(0x39,'small').i(15).branch(0x38,'count').lab('small').i(3).lab('count').cv(mem(details,'set_BotCountToGenerate',V,I))
ret(a.lab('end'),'batch')
patchclass('EscortIndexPatch',ctrl,'TryGenerateSingleBot')
prefix('indexed',['__1','__2','__state'],cl(details),I,b'\x10'+I)
a=IL().arg(2).lf('escortSlot').b(0x54).i(0).sf('escortSlot');escortOnly(a)
a.arg(1).i(1).b(0x58).sf('escortSlot')
ret(a.lab('end'),'indexed')
md('clearSlot','Finalizer',V,I,flags=0x96,instance=False,names=['__state'])
ca(methods['clearSlot'],0,mem(tr(HLib,'HarmonyLib.HarmonyFinalizer'),'.ctor',V),bytes([1,0,0,0]))
ret(IL().arg(0).sf('escortSlot'),'clearSlot')
# Recheck the completed controller response without blocking the server thread.
patchclass('FinalWavePatch','SPTarkov.Server.Core.Controllers.MatchController','StartLocalRaidAsync')
Response=tr(core,'SPTarkov.Server.Core.Models.Eft.Match.StartLocalRaidResponseData')
TaskOf=tr(rt,'System.Threading.Tasks.Task`1')
FuncOf=tr(rt,'System.Func`2')
Scheduler=tr(rt,'System.Threading.Tasks.TaskScheduler')
response=cl(Response); rtTask=gen(TaskOf,response); delegate=gen(FuncOf,rtTask,response)
md('verifyWave','VerifyWave',response,rtTask,flags=0x96,instance=False,names=['completedRaid'])
a=IL().arg(0).cv(mem(ts(rtTask),'get_Result',VAR)).store(0)
a.lab('try').lf('selected').branch(0x39,'end').ld(0).branch(0x39,'end')
a.ld(0).cv(mem(Response,'get_LocationLoot',cl(LB))).store(1).ld(1).branch(0x39,'end')
a.ld(1).cv(mem(LB,'get_Id',STR)).store(2).ld(2).call(emptystr).branch(0x3a,'end')
a.ld(2).cv(lower).lf('mapKey').call(equals).branch(0x39,'different')
a.lf('wave').branch(0x3a,'verify')
a.s('[UmaBotAPI] FINAL retry with current waves').call(log)
a.ld(2).cv(lower).ld(1).call(methods['place']).lf('wave').branch(0x39,'failed')
a.s('[UmaBotAPI] FINAL added 1+3 on retry').call(log).branch(0x38,'end')
a.lab('failed').s('[UmaBotAPI] FINAL no free native pair, no other boss replaced').call(log).branch(0x38,'end')
a.lab('verify').ld(1).cv(getsp).store(3).ld(3).branch(0x3a,'list')
a.new(newobj(bsp)).store(3).ld(1).ld(3).cv(mem(LB,'set_BossLocationSpawn',V,bsp))
a.lab('list').ld(3).lf('wave').cv(mem(Boss,'get_BossName',STR)).cv(lower).lf('wave').cv(mem(Boss,'get_BossEscortType',STR)).cv(lower).call(methods['free']).branch(0x39,'exists')
a.ld(3).lf('wave').cv(addsp).s('[UmaBotAPI] FINAL restored missing wave: ').ld(2).call(cat).call(log).branch(0x38,'end')
a.lab('exists').s('[UmaBotAPI] FINAL role already present or unavailable, no duplicate: ').ld(2).call(cat).call(log).branch(0x38,'end')
a.lab('different').s('[UmaBotAPI] FINAL different map, skipped: ').ld(2).call(cat).call(log)
a.lab('end').branch(0xdd,'done').lab('catch').store(4)
a.s('[UmaBotAPI] FINAL check failed: ').ld(4).cv(exmessage).call(cat).call(log).branch(0xdd,'done').lab('done').ld(0)
a.eh.append(('try','catch','catch','done',Exception))
ret(a,'verifyWave',[response,cl(LB),STR,bsp,cl(Exception)])
md('late','Postfix',V,b'\x10'+rtTask,flags=0x96,instance=False,names=['__result'])
ca(methods['late'],0,mem(tr(HLib,'HarmonyLib.HarmonyPostfix'),'.ctor',V),bytes([1,0,0,0]))
# Task<T>.ContinueWith<U>(Func<Task<T>,U>, TaskScheduler)
cont=mr(ts(rtTask),'ContinueWith',bytes([0x30,1,2])+gen(TaskOf,MVAR)+gen(FuncOf,gen(TaskOf,VAR),MVAR)+cl(Scheduler))
a=IL().arg(0).b(0x50).branch(0x39,'end')
a.arg(0).arg(0).b(0x50).b(0x14).b(0xfe).op(0x06,methods['verifyWave']).new(mem(ts(delegate),'.ctor',V,OBJ,PTR))
a.call(mem(Scheduler,'get_Default',cl(Scheduler),instance=False)).cv(spec(cont,response)).b(0x51)
ret(a.lab('end'),'late')
patchclass('RequestPatch','SPTarkov.Server.Core.Callbacks.BotCallbacks','GenerateBots')
Req=tr(core,'SPTarkov.Server.Core.Models.Eft.Bot.GenerateBotsRequestData')
Cond=tr(core,'SPTarkov.Server.Core.Models.Eft.Bot.GenerateCondition')
conditions=gen(SList,cl(Cond))
md('requested','Prefix',V,cl(Req),flags=0x96,instance=False,names=['__1'])
ca(methods['requested'],0,mem(tr(HLib,'HarmonyLib.HarmonyPrefix'),'.ctor',V),bytes([1,0,0,0]))
a=IL().lf('wave').branch(0x39,'exit').arg(0).branch(0x39,'exit').arg(0).cv(mem(Req,'get_Conditions',conditions)).store(0).ld(0).branch(0x39,'exit')
a.i(0).store(1).branch(0x38,'test').lab('loop').ld(0).ld(1).cv(listitem(conditions)).store(2)
a.ld(2).branch(0x39,'next').s('[UmaBotAPI] REQUEST role=').ld(2).cv(mem(Cond,'get_Role',STR)).call(cat).call(log)
a.lab('next').ld(1).i(1).b(0x58).store(1).lab('test').ld(1).ld(0).cv(listcount(conditions)).branch(0x3f,'loop')
ret(a.lab('exit'),'requested',[conditions,I,cl(Cond)])
# Optional APBS interop. Resolve the loaded type without loading another mod.
# The shared GetEnabledBotGroup(string) returns a nullable group. A skipped
# original returns null, the same value as APBS's disabled category.
ap=typedef('UmaBotAPI.ApbsCompatibility',O)
emptyattr=bytes([1,0,0,0])
ca(ap,3,mem(HP,'.ctor',V),emptyattr)
domain=tr(rt,'System.AppDomain')
mb=tr(rt,'System.Reflection.MethodBase')
mi=tr(rt,'System.Reflection.MethodInfo')
asms=b'\x1d'+cl(Asm)
types=b'\x1d'+cl(Type)
def marker(key,name):
 ca(methods[key],0,mem(tr(HLib,'HarmonyLib.Harmony'+name),'.ctor',V),emptyattr)
md('aptarget','TargetMethod',cl(mb),flags=0x96,instance=False)
marker('aptarget','TargetMethod')
a=IL().call(mem(domain,'get_CurrentDomain',cl(domain),instance=False)).cv(mem(domain,'GetAssemblies',asms)).store(0)
a.i(0).store(1).branch(0x38,'test').lab('loop')
a.ld(0).ld(1).b(0x9a).s('ProgressiveBotSystem.Helpers.BotActivityHelper').cv(mem(Asm,'GetType',cl(Type),STR)).store(2)
a.ld(2).branch(0x39,'next')
a.ld(2).s('GetEnabledBotGroup').i(1).op(0x8d,Type).b(0x25).i(0).op(0xd0,String).call(astype).b(0xa2)
a.cv(mem(Type,'GetMethod',cl(mi),STR,types)).store(3)
a.ld(3).branch(0x39,'next')
# Do not intercept a future API returning a non-nullable type.
a.ld(3).cv(mem(mi,'get_ReturnType',cl(Type))).call(mem(tr(rt,'System.Nullable'),'GetUnderlyingType',cl(Type),cl(Type),instance=False)).branch(0x39,'next')
a.ld(3).ret()
a.lab('next').ld(1).i(1).b(0x58).store(1).lab('test').ld(1).ld(0).b(0x8e,0x69).branch(0x3f,'loop')
ret(a.b(0x14),'aptarget',[asms,I,cl(Type),cl(mi)])
md('apprep','Prepare',B,flags=0x96,instance=False)
marker('apprep','Prepare')
a=IL().call(methods['aptarget']).branch(0x39,'absent')
a.s('[UmaBotAPI] APBS detected - enabling UMA role filter').call(log).i(1).ret()
ret(a.lab('absent').s('[UmaBotAPI] APBS helper unavailable - filter skipped').call(log).i(0),'apprep')
md('apfilter','Prefix',B,STR,flags=0x96,instance=False,names=['__0'])
marker('apfilter','Prefix')
# Match the same per-raid role reservation as TemplatePatch, not all bosses.
a=IL().lf('wave').store(0).ld(0).branch(0x39,'allow').arg(0).call(emptystr).branch(0x3a,'allow')
a.arg(0).cv(lower).store(1)
for prop in ['BossName','BossEscortType']:
 a.ld(0).cv(mem(Boss,'get_'+prop,STR)).store(2).ld(2).call(emptystr).branch(0x3a,'next'+prop)
 a.ld(1).ld(2).cv(lower).call(equals).branch(0x3a,'skip').lab('next'+prop)
a.lab('allow').i(1).ret()
ret(a.lab('skip').i(0),'apfilter',[cl(Boss),STR,STR])
web=ar('SPTarkov.Server.Web',(5,0,0,0))
prov=tr(web,'SPTarkov.Server.Web.Services.IConfigEditorConfigProvider')
reg=tr(web,'SPTarkov.Server.Web.Models.Configs.ConfigEditorConfigRegistration')
C=typedef('UmaBotAPI.SicProvider',O);impl(C,prov);ca(C,3,injectctor,sicInject)
md('sicCtor','.ctor',V,flags=0x1886);ret(IL().arg(0).call(objctor),'sicCtor')
md('getconfigs','GetConfigs',gen(Enum,cl(reg)),flags=0x1e6)
create=mr(reg,'Create',b'\x10\x01\x04'+cl(reg)+STR+STR+MVAR+STR)
a=IL().i(1).op(0x8d,reg).b(0x25).i(0).s('rivalia.umabotapi').s('Uma Elite Bosses')
a.lf('settings').lf('settingsPath').call(spec(create,cl(Settings))).b(0xa2)
ret(a,'getconfigs')
(sd/'config.json').write_text('{\n  "spawnChancePercent": 80\n}\n')
write('UmaBotAPI',sd/'UmaBotAPI.dll')
