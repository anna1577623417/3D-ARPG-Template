import bpy,sys
source,dest=sys.argv[sys.argv.index('--')+1:]
bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.gltf(filepath=source)
for obj in [*bpy.data.objects,*bpy.data.shape_keys]:
    data=obj.animation_data
    if not data: continue
    data.action=None
    for track in list(data.nla_tracks):
        if track.name not in ('Walking','Running','Punch'):
            data.nla_tracks.remove(track)
        else:
            track.mute=False
bpy.ops.export_scene.fbx(filepath=dest,add_leaf_bones=False,bake_anim_use_all_actions=False,bake_anim_use_nla_strips=True,bake_anim_simplify_factor=0.0)
