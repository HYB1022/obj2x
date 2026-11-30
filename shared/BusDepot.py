# obj2x.py  (Blender 2.79b)
# obj 파일을 불러와서 .x 로 내보낸다.
# 사용: blender -b -P obj2x.py -- <obj 폴더> <x 출력 폴더> [작업 파일]
#   작업 파일(선택): 'obj:이름' 줄이 있으면 그 obj 만 변환, 'opt:이름=값' 줄은 내보내기 옵션으로 추가
# 모델 보기의 .blend 저장: blender -b -P obj2x.py -- --blend <obj 파일> <.blend 파일> [기존 .blend]
#   obj2x가 OMSI 모델(cfg/sco)을 obj + mtl로 풀어 둔 것을 불러와 텍스처를 파일 안에 넣고 저장한다 (2.8 이상에서도 동작)
#   기존 .blend를 주면 그 파일에 반영한다: 내보낸 부품은 새 모양/재질로 바꾸고, 사용자가 더한 오브젝트와
#   저장한 뒤 직접 고친 부품은 그대로 둔다 (부품마다 busdepot_part / busdepot_geo 속성으로 알아본다)
import bpy, sys, os, glob, io

args = sys.argv[sys.argv.index("--") + 1:]

# 기본 내보내기 옵션. 작업 파일의 opt 줄이 이것을 덮어쓴다. 없는 옵션 이름은 자동으로 무시된다.
OPTS = {
    "SelectedOnly": True,
}


def conv(v):
    lv = v.lower()
    if lv == "true":
        return True
    if lv == "false":
        return False
    try:
        return int(v)
    except ValueError:
        pass
    try:
        return float(v)
    except ValueError:
        return v


def geo_sig(me):
    # 부품 모양의 지문: 정점/면 수 + 좌표 합. 저장할 때 적어 두고, 다음에 반영할 때 달라졌으면 사용자가 고친 것
    s = 0.0
    for v in me.vertices:
        s += v.co.x * 1.0 + v.co.y * 3.0 + v.co.z * 7.0
    return "%d/%d/%.3f" % (len(me.vertices), len(me.polygons), s)


def part_key(name):
    # 예전 이름(폴더 없음)과 새 이름(ext_newpre/ext_flight_cover)을 맞춰 보는 열쇠: 마지막 이름, 소문자
    return name.replace("\\", "/").split("/")[-1].lower()


def world_box(o):
    from mathutils import Vector
    m = o.matrix_world
    try:
        ps = [m @ Vector(c) for c in o.bound_box]
    except TypeError:
        ps = [m * Vector(c) for c in o.bound_box]      # 2.79
    return [min(p[i] for p in ps) for i in range(3)] + [max(p[i] for p in ps) for i in range(3)]


def old_export(o):
    # 예전 버전(v2.8.6 이하)이 내보낸 부품: 표시는 없지만 재질 이름이 모두 '오브젝트이름_번호'
    mats = [s.material.name for s in o.material_slots if s.material]
    if not mats:
        return False
    base = o.name.lower()
    for m in mats:
        m = m.lower()
        if len(m) > 4 and m[-4] == "." and m[-3:].isdigit():
            m = m[:-4]
        if not (m.startswith(base + "_") and m[len(base) + 1:].isdigit()):
            return False
    return True


def merge_into_base(imported, before_objs):
    # imported: 방금 불러온 부품, before_objs: 기존 파일에 있던 오브젝트
    bpy.context.view_layer.update()
    TOL = 0.01      # 1 cm
    info = []       # (오브젝트, 내보낸 부품인가) — 지운 오브젝트는 나중에 건드리면 안 되므로 미리 적어 둔다
    by_part, by_name, by_key = {}, {}, {}
    user_objs = []
    for o in before_objs:
        if o.type != "MESH":
            continue
        ours = bool(o.get("busdepot_part")) or old_export(o)
        info.append((o, o.name, ours))
        if not ours:
            user_objs.append((o, world_box(o)))      # 사용자가 만든 것: 이름으로는 짝짓지 않는다
            continue
        p = o.get("busdepot_part")
        if p:
            by_part.setdefault(p, o)
        by_name.setdefault(o.name, o)
        by_key.setdefault(part_key(o.name), o)
    used, removed = set(), set()      # used: 처리한 기존 오브젝트의 id()
    stats = {"replaced": [], "added": [], "kept_edited": [], "source": []}
    old_meshes = []

    def drop(obj):
        me = obj.data
        removed.add(obj.name)
        bpy.data.objects.remove(obj, do_unlink=True)
        if me is not None and me.users == 0:
            old_meshes.append(me)

    for imp in imported:
        part = imp.get("busdepot_part") or imp.name
        ex = by_part.get(part) or by_name.get(part) or by_key.get(part_key(part))
        if ex is not None and (id(ex) in used or (ex.get("busdepot_part") and ex.get("busdepot_part") != part)):
            ex = None
        # 사용자가 Blender에서 만든 원본으로 이 o3d를 만들었으면(원본들을 합친 범위가 부품 범위와 1 cm 안으로 같다)
        # 원본을 남기고 o3d 부품은 넣지 않는다 (예전에 반영할 때 들어온 같은 부품도 뺀다: 겹쳐 보이지 않게)
        pb = world_box(imp)
        src = [b for (u, b) in user_objs if all(b[i] >= pb[i] - TOL for i in range(3)) and all(b[i + 3] <= pb[i + 3] + TOL for i in range(3))]
        if src:
            ub = [min(b[i] for b in src) for i in range(3)] + [max(b[i + 3] for b in src) for i in range(3)]
            if all(abs(ub[i] - pb[i]) <= TOL for i in range(6)):
                stats["source"].append(part)
                drop(imp)
                if ex is not None and not (ex.get("busdepot_geo") and ex.get("busdepot_geo") != geo_sig(ex.data)):
                    used.add(id(ex))
                    drop(ex)
                continue
        if ex is None:
            stats["added"].append(imp.name)
            continue
        used.add(id(ex))
        new_name, sig = part, imp.get("busdepot_geo")
        # 저장한 뒤 사용자가 모양을 고친 부품은 덮어쓰지 않는다
        if ex.get("busdepot_geo") and ex.get("busdepot_geo") != geo_sig(ex.data):
            stats["kept_edited"].append(ex.name)
            me = imp.data
            bpy.data.objects.remove(imp, do_unlink=True)
            if me.users == 0:
                bpy.data.meshes.remove(me)
            continue
        # 오브젝트(위치, 부모, 모디파이어, 컬렉션)는 그대로 두고 메시(모양 + 재질)만 바꾼다
        old_meshes.append(ex.data)
        me = imp.data
        bpy.data.objects.remove(imp, do_unlink=True)
        ex.data = me
        for s in ex.material_slots:
            try:
                s.link = "DATA"
            except Exception:
                pass
        ex.name = new_name
        ex["busdepot_part"] = part
        if sig:
            ex["busdepot_geo"] = sig
        stats["replaced"].append(new_name)
    # 바꾼 메시와 그 재질/이미지 중 더 이상 쓰이지 않는 것만 지운다 (사용자의 다른 데이터는 건드리지 않음)
    old_mats = set()
    for me in list(dict.fromkeys(old_meshes)):
        for m in me.materials:
            if m:
                old_mats.add(m)
        if me.users == 0:
            bpy.data.meshes.remove(me)
    old_imgs = set()
    for m in old_mats:
        if m.users == 0 and not m.use_fake_user:
            if m.use_nodes and m.node_tree:
                for nd in m.node_tree.nodes:
                    if nd.type == "TEX_IMAGE" and nd.image:
                        old_imgs.add(nd.image)
            bpy.data.materials.remove(m)
    for im in old_imgs:
        if im.users == 0 and not im.use_fake_user:
            bpy.data.images.remove(im)
    # 이번에 내보내지 않은 예전 부품과 사용자가 더한 오브젝트는 그대로
    stale = [n for (o, n, ours) in info if ours and n not in removed and id(o) not in used]
    user = [n for (o, n, ours) in info if not ours]
    print("MERGE replaced=%d added=%d kept_edited=%d kept_user=%d stale=%d source=%d" % (len(stats["replaced"]), len(stats["added"]), len(stats["kept_edited"]), len(user), len(stale), len(stats["source"])))
    for n in stats["source"][:20]:
        print("SOURCE", n)
    for k in ("kept_edited",):
        for n in stats[k][:20]:
            print("KEPT_EDITED", n)


def to_blend(obj, out, base=None):
    if base:
        # 기존 파일에 반영: 그 파일을 열고 거기에 불러온다
        bpy.ops.wm.open_mainfile(filepath=base)
    else:
        # 빈 장면에서 시작 (기본 상자/조명/카메라 지우기)
        for o in list(bpy.data.objects):
            bpy.data.objects.remove(o, do_unlink=True)
    before_objs = list(bpy.data.objects)
    before_mats = set(m.as_pointer() for m in bpy.data.materials)   # 지운 재질을 다시 건드리지 않게 포인터로 기억
    # 3.2부터 새 obj 불러오기(wm.obj_import), 4.0부터는 그것만 있다
    if bpy.app.version >= (3, 2, 0):
        bpy.ops.wm.obj_import(filepath=obj)
    else:
        bpy.ops.import_scene.obj(filepath=obj, split_mode="ON")
    imported = [o for o in bpy.data.objects if o not in before_objs]
    print("imported objects:", len(imported))
    # 부품마다 어디서 왔는지와 모양 지문을 적어 둔다 (다음에 반영할 때 알아보려고)
    for o in imported:
        if o.type == "MESH":
            o["busdepot_part"] = o.name.rsplit(".", 1)[0] if o.name[-4:-3] == "." and o.name[-3:].isdigit() else o.name
            o["busdepot_geo"] = geo_sig(o.data)
    # 아래 재질 설정은 이번에 불러온 재질에만 (기존 파일의 사용자 재질은 그대로)
    new_mats = [m for m in bpy.data.materials if m.as_pointer() not in before_mats]
    if base:
        merge_into_base(imported, before_objs)
        new_mats = [m for m in bpy.data.materials if m.as_pointer() not in before_mats]   # 반영하며 지운 재질은 빠진다
        # 불러올 때 예전 재질/메시와 이름이 겹쳐 붙은 .001을 뗀다 (예전 것은 위에서 지웠다)
        for coll in (new_mats, [o.data for o in bpy.data.objects if o.get("busdepot_part") and o.type == "MESH"]):
            for d in coll:
                n = d.name
                if len(n) > 4 and n[-4] == "." and n[-3:].isdigit():
                    want = n[:-4]
                    pool = bpy.data.materials if isinstance(d, bpy.types.Material) else bpy.data.meshes
                    if pool.get(want) is None:
                        d.name = want
    # OMSI는 뒷면을 그리지 않는다: 재질마다 뒷면 감추기를 켜서 노멀이 뒤집힌 면이 게임처럼 안 보이게
    for m in new_mats:
        try:
            m.use_backface_culling = True          # 2.8 이상
        except Exception:
            try:
                m.game_settings.use_backface_culling = True   # 2.79
            except Exception:
                pass
    # OMSI는 [matl_alpha]가 있을 때만 알파를 투명으로 쓴다 (obj2x가 그때만 map_d를 넣음).
    # 그 밖의 재질은 텍스처의 알파(반사 마스크 등)를 무시해야 색이 하얗게 바래지 않는다 (2.79 Blender Internal)
    for m in new_mats:
        if getattr(m, "use_transparency", True):
            continue
        for s in getattr(m, "texture_slots", []):
            if s and s.texture and hasattr(s.texture, "use_alpha"):
                s.texture.use_alpha = False
    # [matl_alpha] 재질(map_d → 이미지 알파가 BSDF Alpha에 연결됨)은 반투명으로 보이게 (2.8~4.1: 재질의 blend_method,
    # 4.2부터는 기본 'Dithered'가 알파를 그대로 그린다)
    for m in new_mats:
        if not getattr(m, "use_nodes", False) or not m.node_tree:
            continue
        alpha = False
        for nd in m.node_tree.nodes:
            if nd.type == "BSDF_PRINCIPLED" and "Alpha" in nd.inputs:
                a = nd.inputs["Alpha"]
                alpha = alpha or a.is_linked or a.default_value < 0.999
        if not alpha:
            continue
        for k, v in (("blend_method", "BLEND"), ("shadow_method", "HASHED"), ("show_transparent_back", False)):
            try:
                setattr(m, k, v)
            except Exception:
                pass
        print("alpha material:", m.name)
    # OMSI는 삼각형만 쓰므로 o3d의 삼각형을 그대로 둔다 (사각형으로 합치지 않음)
    try:
        bpy.ops.file.pack_all()
        print("packed images:", len(bpy.data.images))
    except Exception as ex:
        print("pack failed:", ex)
    # 열었을 때 바로 텍스처가 보이게 (기존 파일에 반영할 때는 사용자의 화면 설정을 그대로 둔다)
    for scr in ([] if base else bpy.data.screens):
        for area in scr.areas:
            if area.type != "VIEW_3D":
                continue
            for sp in area.spaces:
                if sp.type != "VIEW_3D":
                    continue
                try:
                    sp.viewport_shade = "TEXTURED"
                except Exception:
                    try:
                        sp.shading.type = "MATERIAL"
                    except Exception:
                        pass
    d = os.path.dirname(out)
    if d and not os.path.isdir(d):
        os.makedirs(d)
    bpy.ops.wm.save_as_mainfile(filepath=out, check_existing=False)
    print("OK", out)


def to_x():
    src, dst = args[0], args[1]
    jobfile = args[2] if len(args) > 2 else None
    os.makedirs(dst, exist_ok=True)
    names = None
    if jobfile and os.path.exists(jobfile):
        names = []
        with io.open(jobfile, "r", encoding="utf-8-sig") as fh:
            for line in fh:
                line = line.strip()
                if line.startswith("obj:"):
                    names.append(line[4:])
                elif line.startswith("opt:") and "=" in line[4:]:
                    k, v = line[4:].split("=", 1)
                    OPTS[k.strip()] = conv(v.strip())

    props = bpy.ops.export_scene.x.get_rna().bl_rna.properties.keys()
    print("x exporter options:", sorted(props))
    opts = dict((k, v) for k, v in OPTS.items() if k in props)
    ignored = [k for k in OPTS if k not in props]
    if ignored:
        print("ignored options (unknown name):", ignored)

    if names is None:
        files = sorted(glob.glob(os.path.join(src, "*.obj")))
        rels = [os.path.splitext(os.path.basename(f))[0] for f in files]
    else:
        # 이름에 하위 폴더 경로(예: door\\left)가 들어 있을 수 있다. 출력도 같은 하위 구조로 만든다.
        files = [os.path.join(src, n + ".obj") for n in names]
        rels = list(names)
    print("obj files:", len(files))
    for f, rel in zip(files, rels):
        if not os.path.exists(f):
            print("Error: missing", f)
            continue
        bpy.ops.object.select_all(action="SELECT")
        bpy.ops.object.delete()
        bpy.ops.import_scene.obj(filepath=f)
        bpy.ops.object.select_all(action="SELECT")
        out = os.path.join(dst, rel + ".x")
        if not os.path.isdir(os.path.dirname(out)):
            os.makedirs(os.path.dirname(out))
        bpy.ops.export_scene.x(filepath=out, **opts)
        print("OK", out)
    print("DONE")


if args and args[0] == "--blend":
    try:
        to_blend(args[1], args[2], args[3] if len(args) > 3 else None)
    except Exception as ex:
        print("Error:", ex)
    print("DONE")
else:
    to_x()
