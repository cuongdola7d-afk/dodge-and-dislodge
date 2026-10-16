exec(compile((__import__('pathlib').Path('F:/Dodge&Dislodge/dodge-and-dislodge/_art_staging/DD_RoundAthlete_Male_Rig_v002')/'pose_tools.py').read_text(encoding='utf-8'),'pose_tools.py','exec'))

def render_transition(kind):
    main=bpy.data.actions['DD_Rig_TestPoses_v002_ONLY']; ball=bpy.data.objects['DD_PREVIEW_ONLY_Ball_NO_EXPORT']
    old_ball_action=ball.animation_data.action or bpy.data.actions['DD_PREVIEW_ONLY_Ball_NO_EXPORTAction'];ball.animation_data.action=None
    ball.hide_render=(kind=='Crouch');ball.hide_viewport=(kind=='Crouch')
    rig.animation_data.action=bpy.data.actions['DD_Test_NeutralTo'+kind+'_v002']
    scene.frame_start=1;scene.frame_end=49;scene.render.fps=24
    scene.camera.location=(-3.8,-6,2.4);scene.camera.rotation_euler=(Vector((0,0,1.02))-scene.camera.location).to_track_quat('-Z','Y').to_euler();scene.camera.data.ortho_scale=2.8
    scene.render.resolution_x=768;scene.render.resolution_y=768;scene.render.resolution_percentage=100
    image_settings=scene.render.image_settings
    video_format=next(i.identifier for i in image_settings.bl_rna.properties['file_format'].enum_items if i.name=='FFmpeg Video')
    png_format=next(i.identifier for i in image_settings.bl_rna.properties['file_format'].enum_items if i.name.startswith('PNG'))
    image_settings.media_type=next(i.identifier for i in image_settings.bl_rna.properties['media_type'].enum_items if i.name=='Video')
    image_settings.file_format=video_format
    ff=scene.render.ffmpeg
    ff.format=next(i.identifier for i in ff.bl_rna.properties['format'].enum_items if i.name=='MPEG-4')
    ff.codec=next(i.identifier for i in ff.bl_rna.properties['codec'].enum_items if i.name=='H.264')
    ff.constant_rate_factor=next(i.identifier for i in ff.bl_rna.properties['constant_rate_factor'].enum_items if i.name=='High Quality')
    ff.audio_codec=next(i.identifier for i in ff.bl_rna.properties['audio_codec'].enum_items if i.name=='No Audio')
    basename='Male_Rig_v002_NeutralTo'+kind
    scene.render.filepath=str(BASE/'Previews'/basename)
    if hasattr(scene.render,'use_movie_file_suffix'):scene.render.use_movie_file_suffix=False
    try:
        bpy.ops.render.render(animation=True)
    finally:
        image_settings.media_type=next(i.identifier for i in image_settings.bl_rna.properties['media_type'].enum_items if i.name=='Image')
        image_settings.file_format=png_format;rig.animation_data.action=main
        ball.animation_data.action=old_ball_action;scene.frame_start=1;scene.frame_end=97;scene.frame_set(1)
        scene.render.resolution_x=1024;scene.render.resolution_y=1024
        scene.render.filepath='//../Previews/Male_Rig_v002_Neutral_ThreeQuarter.png'
    files=list((BASE/'Previews').glob(basename+'*.mp4'));assert files
    latest=max(files,key=lambda p:p.stat().st_mtime_ns)
    destination=BASE/'Previews'/(basename+'.mp4')
    if latest!=destination:latest.replace(destination)
    assert destination.stat().st_size>10000
    print('VIDEO_RENDERED',str(destination),destination.stat().st_size,'49 frames /24fps')
