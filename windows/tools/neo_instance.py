# -*- coding: utf-8 -*-
# 나눔스퀘어 네오 가변 글꼴(NAVER 배포 NanumSquareNeo-Variable.ttf)에서 굵기 하나를 고정한 글꼴을 만든다 (fontTools 필요).
#   python neo_instance.py <NanumSquareNeo-Variable.ttf> <out.ttf> <wght> <Regular|Bold> [글꼴 이름]
# Windows용 'NanumSquare Neo Win'(shared/fonts/NanumSquareNeo-Win-Rg.ttf = 530, -Win-Bd.ttf = 600)을 이것으로 만들었다.
# Avalonia(Skia)는 WPF보다 글씨를 가늘게 그려서, v2.7.x(WPF)와 같은 진하기가 나오도록 굵기를 올린 것이다.
# 가변 글꼴의 굵기 축: Regular = 300, Bold = 500 (100 ~ 900). 내려받기: https://campaign.naver.com/nanumsquare_neo/download/NaverNanumSquareNeo.zip
import sys
from fontTools.ttLib import TTFont
from fontTools.varLib import instancer

src, out, w, style = sys.argv[1], sys.argv[2], float(sys.argv[3]), sys.argv[4]
family = sys.argv[5] if len(sys.argv) > 5 else 'NanumSquare Neo Win'
f = TTFont(src)
if 'STAT' in f: del f['STAT']     # 이 글꼴의 STAT는 축 번호가 틀려 instancer가 멈춘다
inst = instancer.instantiateVariableFont(f, {'wght': w}, updateFontNames=False)

# 이름: 앱이 찾는 글꼴 이름 + Regular/Bold, 굵기 값은 400/700 (Avalonia가 보통/굵게로 고른다)
nm = inst['name']
for rec in list(nm.names):
    if rec.nameID in (1, 2, 3, 4, 6, 16, 17, 25): nm.removeNames(nameID=rec.nameID)
ps = family.replace(' ', '') + '-' + ('Rg' if style == 'Regular' else 'Bd')
for nid, val in ((1, family), (2, style), (3, ps + ';wght' + str(int(w)) + ';Bus Depot'), (4, family + ' ' + style), (6, ps)):
    nm.setName(val, nid, 3, 1, 0x409); nm.setName(val, nid, 1, 0, 0)
inst['OS/2'].usWeightClass = 400 if style == 'Regular' else 700
inst['OS/2'].fsSelection = (inst['OS/2'].fsSelection & ~0b1100001) | (0b1000000 if style == 'Regular' else 0b100000)
inst['head'].macStyle = 0 if style == 'Regular' else 1
for t in ('STAT', 'fvar', 'gvar', 'avar', 'HVAR', 'MVAR'):
    if t in inst: del inst[t]
inst.save(out)
print(out, family, style, 'wght', w)
