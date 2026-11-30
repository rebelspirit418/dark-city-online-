import bpy, sys, os, json
args = sys.argv[sys.argv.index('--') + 1:]
mode, src, out = args[0], args[1], args[2]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=src)
os.makedirs(out, exist_ok=True)
arm = [o for o in bpy.data.objects if o.type == 'ARMATURE'][0]
common = dict(use_selection=True, add_leaf_bones=False, axis_forward='-Z', axis_up='Y',
              apply_scale_options='FBX_SCALE_ALL', path_mode='STRIP', embed_textures=False, mesh_smooth_type='FACE')
if mode == 'char':
    maps = {}
    for mat in bpy.data.materials:
        if not mat.use_nodes: continue
        entry = {}
        for node in mat.node_tree.nodes:
            if node.type != 'TEX_IMAGE' or not node.image: continue
            # follow links to see what the texture feeds
            kind = None
            for link in node.outputs['Color'].links:
                to = link.to_socket.name.lower(); tn = link.to_node.type
                if 'base color' in to: kind = 'albedo'
                elif tn == 'NORMAL_MAP' or 'normal' in to: kind = 'normal'
                elif 'rough' in to or 'specular' in to or 'metal' in to: kind = kind or 'spec'
            if not kind: continue
            img = node.image
            size = 2048 if kind == 'albedo' else 1024
            if img.size[0] > size: img.scale(size, size)
            fn = f"{mat.name}_{kind}.png"
            img.filepath_raw = os.path.join(out, fn); img.file_format = 'PNG'; img.save()
            entry[kind] = fn
        maps[mat.name] = entry
    json.dump(maps, open(os.path.join(out, 'materials.json'), 'w'), indent=1)
    arm.animation_data_clear()
    for o in bpy.data.objects: o.select_set(True)
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, 'Character.fbx'), bake_anim=False, **common)
    print('MAPS', maps)
else:
    for o in list(bpy.data.objects):
        if o.type == 'MESH': bpy.data.objects.remove(o)
    arm.select_set(True)
    act = arm.animation_data.action if arm.animation_data else None
    if act:
        sc = bpy.context.scene
        sc.frame_start, sc.frame_end = int(act.frame_range[0]), int(act.frame_range[1])
        print('RANGE', act.frame_range[:])
    bpy.ops.export_scene.fbx(filepath=os.path.join(out, mode + '.fbx'), bake_anim=True, bake_anim_use_all_actions=False,
                             bake_anim_use_nla_strips=False, bake_anim_force_startend_keying=True, bake_anim_simplify_factor=0.5, **common)
