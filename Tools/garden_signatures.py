"""Original transparent cel effects. pip install --target Library/WatchEncoder resvg-py==0.5.0"""
import sys
sys.path.insert(0,'Library/WatchEncoder')
import resvg_py
from atelier_sheets import dest,import_settings
ink='763627';cream='fff7ca';sun='ffc634';teal='116054'
def path(d,c,edge=None,w=2):
    return f'<path d="{d}" fill="#{c}" stroke="#{edge}" stroke-width="{w}"/>' if edge else f'<path fill="#{c}" d="{d}"/>'
def disk(x,y,r,c):
    return f'<circle cx="{x}" cy="{y}" r="{r}" fill="#{c}"/>'
def line(d,c,w):
    return f'<path d="{d}" fill="none" stroke="#{c}" stroke-width="{w}"/>'
def repeat(p,n):
    return ''.join(f'<g transform="rotate({360*j/n} 50 50)">{p}</g>' for j in range(n))
tiles=[]
# Milo: curling husk and two-tone oak leaf
tiles.append(path('M3 73 Q28 11 94 42 Q48 31 30 58 L40 43 Q19 52 3 73','ed8618')+path('M5 65 Q40 7 97 44 Q47 24 5 65',cream)+path('M26 69 Q48 38 89 46 Q50 45 26 69',sun))
tiles.append(path('M17 82 Q4 57 24 55 Q10 31 42 36 Q36 18 81 13 Q87 51 66 52 Q73 74 47 67 Q41 88 17 82','7cbf34','386c2e',3)+path('M17 80 Q15 61 31 59 Q16 39 47 42 Q42 24 77 17Z','dafa6c')+line('M9 91 Q28 62 73 22 M37 58 L57 58 M49 44 L49 31',cream,3))
# Duke: hot metal and forge-scale flakes
tiles.append(repeat(path('M42 45 L34 22 L47 32 L53 3 L58 37 L67 29 L59 50Z','f46b1e'),5)+repeat(path('M41 48 L49 17 L54 37 L60 28 L58 49Z',sun),6)+repeat(path('M41 52 L51 28 L57 52Z',cream),6)+disk(50,50,14,'fffdeb'))
tiles.append(path('M8 88 L34 41 L88 7 L60 62Z','ea491a')+path('M13 84 L39 43 L82 13 L53 60Z',sun)+path('M17 79 L45 46 L71 23Z',cream))
# Bram: copper-bound oak and cord
tiles.append(path('M10 20 L50 6 L90 20 L87 57 Q82 77 50 94 Q18 77 13 57Z','ffcc55',ink,4)+path('M18 26 L50 15 L82 26 L79 54 Q75 73 50 84 Q25 73 21 54Z','258777',ink,2)+path('M21 28 L48 18 V80 Q22 65 21 49Z','46b699')+path('M29 50 L50 32 L71 50 L68 60 L50 47 L32 60Z',cream)+line('M16 21 L50 10 L83 21',cream,3)+disk(50,68,4,sun))
tiles.append(path('M18 15 L82 15 L88 28 L85 79 L77 86 H23 L15 79 L12 28Z','bc602d',ink,4)+path('M16 23 H84 V71 H16Z','ed9b43')+line('M19 26 H81 M24 66 L76 66',cream,3)+line('M31 14 V84 M69 14 V84',ink,13)+line('M31 14 V84 M69 14 V84','138378',8)+''.join(disk(x,y,4,sun) for x in (31,69) for y in (28,69)))
# Lily: living stem, five petal wild rose
tiles.append(line('M6 77 C34 81 33 26 92 29','206944',8)+line('M6 75 C34 79 33 24 92 27','b3e652',4)+path('M40 53 Q7 54 12 17 Q38 21 40 53 M53 44 Q93 36 84 71 Q61 70 53 44','74cd49','28703c',2)+line('M19 28 L38 51 M56 46 L78 63','e2ff88',3))
tiles.append(repeat(path('M49 50 C2 8 71 -16 63 37 L55 53Z','ffebcc','e27553',2)+path('M50 52 Q32 26 52 21 L57 53Z','ffb397'),5)+disk(50,50,18,'d5682a')+disk(50,48,15,sun)+disk(45,43,6,cream))
# Pip: boxing glove and pressure front
tiles.append(path('M23 68 L21 49 Q11 4 46 6 Q81 4 80 37 Q94 37 90 51 Q86 62 74 67 L73 88 Q47 98 24 87Z','bf2331','742433',4)+path('M25 45 Q14 5 54 10 Q86 18 70 40 Q57 40 60 57 Q32 64 25 45','fb513e')+line('M30 31 Q31 16 49 16','ffc797',6)+path('M22 66 Q48 72 75 65 L74 86 Q49 94 22 86Z',cream,ink,3)+line('M40 74 H58 M40 82 H58','ec773d',3))
tiles.append(path('M4 70 L33 17 L30 45 L50 5 L70 45 L67 17 L96 70 L70 50 L74 74 L50 45 L26 74 L30 50Z','f54731')+path('M14 79 L50 29 L86 79 L50 54Z',sun)+path('M9 89 L50 44 L91 89 L50 60Z','fffde7'))
# Fern: a glancing cut of reflected light and a falling kingfisher feather.
tiles.append(path('M4 84 Q51 19 96 14 L50 42 L68 35 L47 55Z','12988f')+path('M5 84 Q42 38 96 14 L42 54Z','aaffdf')+path('M16 73 L89 19 L45 55Z',cream))
tiles.append(path('M16 83 Q10 64 28 43 L27 57 L39 30 Q60 14 89 8 Q90 39 62 58 L52 60 L61 61 Q41 80 16 83','18af9d',teal,3)+path('M21 78 Q57 27 86 13 Q71 54 21 78','9ffccf')+line('M8 93 Q42 53 80 21',cream,4))
# Kit: wax-sealed express letter and slipstream
tiles.append(path('M9 21 H91 V79 H9Z','ffdd9e',ink,4)+path('M12 76 L50 43 L88 76Z',cream)+path('M10 22 H90 V29 L50 59 L10 29Z','fffcec','c27733',2)+disk(50,55,12,'aa3027')+disk(50,53,9,'ed5043')+path('M44 54 L52 46 L50 52 H56 L47 60 L50 54Z',cream))
tiles.append(path('M3 53 Q28 18 94 31 L76 48 L45 45 L68 52 L55 61 L32 56 L49 66 L33 74 Q27 53 3 53','91edec','24748d',2)+path('M8 49 Q39 22 91 30 L72 42 L50 40 Q50 40 8 49',cream))
# Hazel: bell-shaped music note and two-layer marching pennant
tiles.append(path('M47 62 L47 9 Q50 29 84 26 Q86 44 65 49 L65 73 C63 99 10 96 16 73 Q20 54 47 62','f4aa37','83374d',4)+path('M52 66 L52 25 L78 33 Q75 42 59 42 L59 69Z',cream)+disk(33,72,7,cream))
tiles.append(path('M10 17 L88 17 L85 64 L50 90 L15 64Z','823765','64274b',4)+path('M16 22 H83 L81 60 L50 83 L20 60Z','be5383')+path('M16 22 L51 22 L51 83 L20 60Z','a23a6a')+line('M7 17 H93 M20 61 L50 83 L80 61',sun,6)+path('M50 25 L56 43 L75 45 L60 55 L64 71 L50 61 L36 71 L40 55 L25 45 L44 43Z',cream))
# Broken shell, torn dust plume, splash crown and brush stroke.
tiles.append(path('M11 36 L43 15 L70 34 L66 48 L90 57 L71 85 L39 74 L19 60Z','ac4b21',ink,3)+path('M14 35 L44 17 L68 34 L49 40 L44 53 L26 51Z','ffe0a0')+path('M43 55 L58 42 L55 55 L83 58 L68 77Z','ec8f37'))
tiles.append(path('M4 76 Q9 53 26 61 L14 39 Q32 44 45 57 Q33 32 46 25 Q60 34 62 55 Q79 36 91 48 L76 64 Q94 61 96 77 Q61 66 49 84 Q18 76 4 76','e5a252')+path('M10 71 Q27 58 41 67 L31 54 L57 69 Q83 47 80 57 L68 70 L46 75Z','fff2bd'))
tiles.append(path('M43 84 Q24 78 7 29 Q27 33 40 61 Q28 8 52 14 Q61 18 54 57 Q69 19 95 32 Q73 44 68 73 L56 66Z','47c9eb','258ba8',2)+path('M22 48 L45 68 L46 22 L53 66 L80 39 L60 76Z','e4ffff'))
tiles.append(path('M4 74 Q28 34 64 42 Q95 46 90 21 Q105 49 66 51 Q26 53 4 74','fffce3')+path('M19 79 Q31 61 54 59 Q78 60 88 50 Q83 65 52 65 Q36 66 19 79','c3f4cc'))
svg='<svg xmlns="http://www.w3.org/2000/svg" width="768" height="960" viewBox="0 0 400 500" stroke-linecap="round" stroke-linejoin="round">'+''.join(f'<g transform="translate({100*(i%4)+3} {100*(i//4)+3}) scale(.94)">{a}</g>' for i,a in enumerate(tiles))+'</svg>'
path_out=dest/'GardenSignatures.png'
path_out.write_bytes(resvg_py.svg_to_bytes(svg_string=svg))
import_settings(path_out,dest/'BloomArt.png.meta')
print(path_out,path_out.stat().st_size)
