import bpy,json
from pathlib import Path
from mathutils import Vector
BASE=Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v007')
def enum(obj,prop,name):return next(i.identifier for i in obj.bl_rna.properties[prop].enum_items if i.name==name)
def video(scene,name,end):
    scene.frame_start=1;scene.frame_end=end;scene.render.fps=24;scene.render.resolution_percentage=100
    settings=scene.render.image_settings
    settings.media_type=enum(settings,'media_type','Video');settings.file_format=enum(settings,'file_format','FFmpeg Video')
    ff=scene.render.ffmpeg;ff.format=enum(ff,'format','MPEG-4');ff.codec=enum(ff,'codec','H.264');ff.constant_rate_factor=enum(ff,'constant_rate_factor','High Quality');ff.audio_codec=enum(ff,'audio_codec','No Audio')
    if hasattr(scene.render,'use_movie_file_suffix'):scene.render.use_movie_file_suffix=False
    scene.render.filepath=str(BASE/'Previews'/name)
    if hasattr(scene,'eevee') and hasattr(scene.eevee,'taa_render_samples'):scene.eevee.taa_render_samples=32
    print('VIDEO_START',name,flush=True);bpy.ops.render.render(animation=True,scene=scene.name)
    files=list((BASE/'Previews').glob(name+'*.mp4'));assert files
    f=max(files,key=lambda p:p.stat().st_mtime_ns);out=BASE/'Previews'/(name+'.mp4')
    if f!=out:f.replace(out)
    assert out.stat().st_size>10000
    print('VIDEO_DONE',out.name,out.stat().st_size,flush=True)
main=bpy.data.scenes['DD_RoundAthlete_Male_Rig_v007'];rig=bpy.data.objects['DD_Armature']
rig.animation_data.action=bpy.data.actions['DD_Test_NeutralToThrowReady_v007']
ball=bpy.data.objects['DD_PREVIEW_ONLY_Ball_NO_EXPORT'];ball.animation_data.action=None;ball.hide_render=False;ball.hide_viewport=False
main.camera.location=(-3.8,-6,2.4);main.camera.rotation_euler=(Vector((0,0,1.02))-main.camera.location).to_track_quat('-Z','Y').to_euler();main.camera.data.ortho_scale=2.8
main.render.resolution_x=960;main.render.resolution_y=960
video(main,'Male_Rig_v007_NeutralToThrowReady',49)
walk=bpy.data.scenes['DD_PREVIEW_ONLY_WalkAcross_v007']
video(walk,'Male_Rig_v007_WalkAcross_Demo',97)
print('BOTH_VIDEOS_FINISHED',flush=True)
