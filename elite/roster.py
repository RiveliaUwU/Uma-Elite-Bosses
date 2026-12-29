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
# Native EFT template references, checked against installed templates before adding.
# name given for reporting; no actual item assets are included.
M4=('M4A1','5447a9cd4bdc2dbd208b4567')
HK=('HK416A5','5bb2475ed4351e00853264e3')
AUG=('AUG A3','63171672192e934b1c8b71c0')
SCARH=('SCAR-H / Mk17','6183afd850224f204c1da514')
SCARL=('SCAR-L / Mk16','6184055050224f204c1da540')
G28=('G28','6176aca650224f204c1da3fb')
MDR7=('MDR 7.62','5dcbd56fdbd3d91b3e5468d5')
MDR5=('MDR 5.56','5c488a752e221602b412af63')
VECTOR9=('Vector 9mm','5fc3f2d5900b1d5091531e57')
VECTOR45=('Vector .45','5fb64bc92b1b027b1f50bcf2')
MK18=('Mk-18 .338','5fc22d7c187fea44d52eda44')
AXMC=('AXMC .338','627e14b21713922ded6f2c15')
SR25=('SR-25','5df8ce05b11454561e39243b')
RSASS=('RSASS','5a367e5dc4a282000e49738f')
weapons={
 bosses[0][1]:[M4,HK,SCARH],
 bosses[1][1]:[HK,AUG,MDR5],
 bosses[2][1]:[G28,SR25,RSASS,SCARH],
 bosses[3][1]:[VECTOR9,VECTOR45,AUG,SCARL],
 bosses[4][1]:[MDR7,SCARH,MK18,G28],
 guards[0][1]:[M4,SCARL,MDR5],
 guards[1][1]:[M4,HK,AUG],
 guards[2][1]:[M4,SCARL,HK],
 guards[3][1]:[M4,MDR5,AUG],
 guards[4][1]:[M4,HK,MDR5],
}
weapons[guards[5][1]]=[M4,HK,AUG]
bosses.extend([(740106,'bossumagoldship','Gold Ship','Spear','All','',1725),(740107,'bossumastaygold','Stay Gold','MCX','All','',1440)])
roles=bosses+guards
weapons.update(bossumagoldship=[VECTOR45,SCARH,HK,G28],bossumastaygold=[SR25,G28,RSASS],bossumasupercreek=[HK,SCARL,AUG],followerumaoguri=[HK,SCARH],followerumatamamo=[AUG,MDR5],followerumasupercreek=[SCARL,HK],followerumainari=[VECTOR9,M4],followerumarudolf=[G28,SR25],followerumagoldship=[VECTOR45,HK,AUG])
