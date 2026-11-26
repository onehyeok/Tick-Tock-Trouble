
import bpy, sys, os
vd=os.path.dirname(bpy.data.filepath)
env=bpy.data.collections.get("ENV")
if env:
    for o in list(env.objects):
        if o.name!="Sun": bpy.data.objects.remove(o,do_unlink=True)
if not bpy.data.collections.get("CITY"):
    with bpy.data.libraries.load(os.path.join(vd,"city_src.blend"),link=False) as (src,dst):
        dst.collections=["CITY"]
    for c in dst.collections: bpy.context.scene.collection.children.link(c)
name=os.path.basename(bpy.data.filepath)
if name=="shot3.blend":
    cam=bpy.data.objects["Cam"]
    ad=cam.animation_data
    if ad and ad.action:
        for layer in getattr(ad.action,'layers',[]):
            for strip in layer.strips:
                for cb in strip.channelbags:
                    for fc in cb.fcurves:
                        if fc.data_path=='location' and fc.array_index==0:
                            for k in fc.keyframe_points:
                                d=4.8-k.co[1]; k.co[1]+=d; k.handle_left[1]+=d; k.handle_right[1]+=d
bpy.ops.wm.save_mainfile()
print("SWAPPED",name)
