from pathlib import Path
import json,csv
rigs={'Commando':'5c0e9f2c86f77432297fe0a3','Commando Tan':'5b44c8ea86f7742d1627baf1','LBT-1961A':'5e9db13186f7742f845ee9d3','MPPV':'5df8a42886f77412640e2e75','MK3':'5ab8dab586f77441cd04f2a2','Azimut':'603648ff5a45383c122086ac'}
packs={'Dragon Egg':'656f198fb27298d6fd005466','Drawbridge':'60a272cc93ef783291411d8e','LBT-1476A':'618cfae774bb2d036a049e7c','LBT-8005A':'5e9dcf5986f7746c417435b3','Berkut':'5ca20d5986f774331e7c9602'}
# rig, bag, minimum spare magazines, approach threshold, sprint bonus, duration, recovery
spec={
'Oguri Cap':('MPPV','Dragon Egg',5,17,14,7,3),
'Tamamo Cross':('MK3','Berkut',4,13,24,6,2),
'Agnes Tachyon':('LBT-1961A','Dragon Egg',4,24,12,4,4),
'Inari One':('Azimut','LBT-8005A',5,12,22,5,2),
'Symboli Rudolf':('LBT-1961A','LBT-1476A',4,21,12,5,4),
'Gold Ship':('Azimut','Drawbridge',4,17,19,5,3),
'Stay Gold':('Commando','LBT-8005A',3,32,10,4,5),
'Orfevre':('MPPV','Drawbridge',5,14,21,6,2),
'Hishi Amazon':('MPPV','Dragon Egg',5,15,16,5,3),
'Daiwa Scarlet':('Commando Tan','Drawbridge',4,17,17,5,3),
'T.M. Opera O':('MPPV','LBT-1476A',5,23,11,6,4),
'Tokai Teio':('MK3','LBT-8005A',4,12,25,5,2),
'Narita Brian':('LBT-1961A','Berkut',3,27,13,5,4),
'Manhattan Cafe':('Commando','Berkut',3,34,10,4,5),
'Rice Shower':('Commando','LBT-8005A',3,28,14,3,5),
'Sakura Chiyono O':('MK3','Drawbridge',4,15,20,6,3)}
for p in Path("elite/db/bots/sharedTypes").glob("*.json"):
 d=json.loads(p.read_text());name=d['firstName'][0]
 rig,bag,n,dist,boost,duration,rest=spec[name]
 inv=d['inventory']['equipment']
 inv['Backpack']={packs[bag]:1};inv['TacticalVest']={rigs[rig]:1}
 d['generation']['items']['magazines']['weights']={str(n):65,str(n+1):35}
 for level in d['difficulty'].values():
  move=level['Move'];move['RUN_IF_GAOL_FAR_THEN']=dist;move['SEC_TO_CHANGE_TO_RUN']=1 if boost>=20 else 2 if boost>=14 else 3
  move['BASE_ROTATE_SPEED']=270+boost
  move['START_SLOW_DIST']=2 if boost>=20 else 1.5
 p.write_text(json.dumps(d,ensure_ascii=False,indent=2)+'\n')
with open('Mobilite.csv','w',encoding='utf-8-sig') as f:
 w=csv.writer(f,delimiter=';');w.writerow(['UMA','Gilet','Sac','Chargeurs visés','Distance de départ (m)','Bonus de sprint demandé (%)','Course de base (s)','Récupération de base (s)'])
 for name,(r,b,n,d,x,t,z) in spec.items():w.writerow([name,r,b,f'{n} à {n+1}',d,x,t,z])
Path('elite/Stride.cs').write_text('''namespace UmaSpacing;
public sealed partial class Driver {
 internal readonly record struct Stride(int Start,int Bonus,int Run,int Rest);
 internal static Stride StrideFor(string name)=>name switch{
'''+''.join(f'  "{name}"=>new({d},{x},{t},{z}),\n' for name,(r,b,n,d,x,t,z) in spec.items())+'''  _=>new(24,0,4,4)
 };
}
''')
