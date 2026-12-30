# Roles preserve v1 IDs. Groups have one leader and three escorts.
bosses=[
 (740101,'bossumaoguri','Oguri Cap','Spear','All','',1725),
 (740102,'bossumatamamo','Tamamo Cross','MCX','All','',1440),
 (740103,'bossumasupercreek','Agnes Tachyon','Spear','All','',1920),
 (740104,'bossumainari','Inari One','MCX','All','',1575),
 (740105,'bossumarudolf','Symboli Rudolf','Spear','All','',2100),
]
guards=[
 (740111,'followerumaoguri','Hishi Amazon','M4','All','',900),
 (740112,'followerumatamamo','Daiwa Scarlet','M4','All','',875),
 (740113,'followerumasupercreek','T.M. Opera O','M4','All','',1000),
 (740114,'followerumainari','Tokai Teio','M4','All','',900),
 (740115,'followerumarudolf','Narita Brian','M4','All','',1063),
]
guards.append((740116,'followerumagoldship','Gold Ship','M4','All','',900))
roles=bosses+guards
pairs={b[1]:g[1] for b,g in zip(bosses,guards)}

bosses.extend([(740106,'bossumagoldship','Gold Ship','Spear','All','',1725),(740107,'bossumastaygold','Stay Gold','MCX','All','',1440)])
roles=bosses+guards
bosses.append((740108,'bossumaorfevre','Orfevre','Spear','All','',1898))
guards.extend([(740117,'followerumacafe','Manhattan Cafe','G28','All','',1063),(740118,'followerumarice','Rice Shower','MCX','All','',900),(740119,'followerumasakura','Sakura Chiyono O','M4','All','',875)])
roles=bosses+guards
import json
from pathlib import Path
weapons=json.loads(Path(__file__).with_name('loadouts.json').read_text())
assert {r[1] for r in roles}==set(weapons)
