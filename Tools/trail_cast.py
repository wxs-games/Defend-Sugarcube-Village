"""Art key, rig, enamel, trim, crest, stride (or wing Hz), lift, stance, tile."""
from pathlib import Path
root=Path('D:/GardenStride-DOUYIN')
roles={}
for row in """
Grunt shield 44768c e1be72 stud 1.67 .38 .63 120
Runner hound a54743 ffca54 ears 2.82 .63 .40 120
Heavy ram 626585 fbb86a curl 1.78 .43 .68 128
Boss giant 673454 ffb346 crown 1.56 .48 .66 208
Critter crab ce5d34 ffe290 dot 2.16 .42 .54 112
Colossus ram 413d74 e9bb64 tower 1.08 .42 .71 248
EmberRunner hound e7411b ffd235 flame 2.97 .71 .36 128
BoneOgre giant 624172 fff2c2 skull 1.93 .64 .58 144
BuildCarrier shield 287976 ffb533 parcel 1.65 .35 .69 168
Moonwing moth 5144a2 b9f3ff moon 3.5 .86 .5 112
Stonekin giant 596880 d2e2f8 rock 1.68 .55 .63 120
Jawcrab crab 71ae20 ffd739 saw 2.42 .54 .49 112
Spineshield shield be4938 ffb23e spike 1.46 .34 .71 120
FenWalker stilt 267f67 c6f23e reed 2.02 .73 .65 120
HuskMender crab 229c89 98ffcc sprout 1.81 .37 .66 120
GloamGlider moth 16567b 49caff fork 2.27 1.14 .5 128
AcidSpine stilt 977026 eff63b acid 1.86 .63 .61 120
BoulderMaw crab 914529 ffba62 rock 1.51 .29 .67 120
SilverStalker hound 426085 e3f8ff mask 3.14 .57 .36 120
MossHorn ram 39703e bbdf47 sprout 1.75 .51 .67 128
MistSpitter moth 217171 a5ffe1 pearl 4.18 .64 .5 120
IronHeel giant 3b526d f98844 iron 1.57 .77 .65 120
BoneRavager giant ad3825 ffe1ac tusk 2.41 .79 .49 136
StitchHunter hound 7d3874 f1bf83 stitch 2.55 .59 .49 120
AmberScythe moth ba521b ffc432 saw 2.96 .89 .5 128
SaltAcolyte stilt 536799 fff4bb salt 1.57 .66 .68 128
EmberRam ram b32e21 ffab2a flame 2.68 .67 .44 136
Tideback giant 18426a 56e0da fin 1.87 .53 .68 144
Stormhorn ram 583979 ff9230 fork 2.14 .69 .48 216
MossColossus giant 255957 abde40 tree 1.22 .52 .72 248
""".strip().splitlines():
    key,rig,base,accent,mark,rate,lift,duty,size=row.split()
    roles[key]=(rig,base,accent,mark,float(rate),float(lift),float(duty),int(size))
