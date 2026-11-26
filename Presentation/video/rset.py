
import bpy, os, sys
sc=bpy.context.scene
name=os.path.splitext(os.path.basename(bpy.data.filepath))[0]
sc.render.engine='BLENDER_EEVEE'
e=sc.eevee
for k,v in [('taa_render_samples',12),('use_raytracing',False),('shadow_ray_count',1),('shadow_step_count',4),('use_volumetric_shadows',False),('use_fast_gi',False),('shadow_resolution_scale',0.5)]:
    try: setattr(e,k,v)
    except Exception: pass
sc.view_settings.view_transform='Standard'
sc.render.resolution_x=1920; sc.render.resolution_y=1080; sc.render.resolution_percentage=100; sc.render.fps=30
r=sc.render
r.image_settings.file_format='FFMPEG'
r.ffmpeg.format='MPEG4'; r.ffmpeg.codec='H264'; r.ffmpeg.constant_rate_factor='HIGH'; r.ffmpeg.ffmpeg_preset='GOOD'
r.filepath=os.path.join(os.path.dirname(bpy.data.filepath),name+"_")
w=sc.world; w.node_tree.nodes["Background"].inputs[0].default_value=(0.45,0.70,0.98,1); w.node_tree.nodes["Background"].inputs[1].default_value=0.6
if "Sun" in bpy.data.objects: bpy.data.objects["Sun"].data.energy=2.6
