"""Local edit of the approved v003 collection; only male Tracksuit is changed.
Run in Blender with the approved collection open. Keeps the source collection unchanged.
No body, skeleton/rest pose or animation changes; topology/materials are retained.
"""
import bpy, math, os
out = r'F:\Dodge&Dislodge\dodge-and-dislodge\_art_staging\TracksuitWaist_v002'
os.makedirs(out, exist_ok=True)
ob = bpy.data.objects['DD_NavyTracksuit_Male_v001']
mesh = ob.data
adj = [[] for _ in mesh.vertices]
for e in mesh.edges:
    a,b = e.vertices
    adj[a].append(b); adj[b].append(a)
seen=set(); parts=[]
for v in mesh.vertices:
    if v.index in seen: continue
    stack=[v.index]; seen.add(v.index); part=[]
    while stack:
        i=stack.pop(); part.append(i)
        for j in adj[i]:
            if j not in seen: seen.add(j); stack.append(j)
    parts.append(part)
torso=next(p for p in parts if len(p)>3000 and min(mesh.vertices[i].co.z for i in p)>.8)
yoke=next(p for p in parts if 1000<len(p)<2000 and max(mesh.vertices[i].co.z for i in p)<.86)
zipper=next(p for p in parts if 100<len(p)<150 and max(abs(mesh.vertices[i].co.x) for i in p)<.01)
hips=ob.vertex_groups['Hips'];head=ob.vertex_groups['Head']
def smooth(v):
    v=max(0,min(1,v));return v*v*(3-2*v)
for i in torso+zipper:
    v=mesh.vertices[i];z=v.co.z;k=1-smooth((z-.835)/.115)
    # Extend the jacket down, with the edge following the same Hips as the trouser waist.
    v.co.z-=.022*k
    if z<.89:
        old={ob.vertex_groups[g.group].name:g.weight for g in v.groups}
        h=old.get('Hips',0);h+=(1-h)*(1-smooth((z-.835)/.055))
        hips.add([i],h,'REPLACE');head.add([i],1-h,'REPLACE')
for i in yoke:
    v=mesh.vertices[i];k=smooth((v.co.z-.775)/.075)
    # Hidden overlap: raise the trouser edge behind the jacket rather than exposing a belt.
    v.co.z+=.025*k
    r=math.hypot(v.co.x,v.co.y)
    if r:
        v.co.x*=1+.008*k/r;v.co.y*=1+.008*k/r
mesh.update()
ob.name='DD_NavyTracksuit_Male_v002'
arm=next(m.object for m in ob.modifiers if m.type=='ARMATURE')
arm.data.pose_position='REST'
for obj in bpy.context.scene.objects:
    obj.hide_set(False)
bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);arm.select_set(True)
bpy.context.view_layer.objects.active=ob
bpy.ops.export_scene.fbx(filepath=os.path.join(out,ob.name+'.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',use_armature_deform_only=False)
# Keep other approved garments in the copied source as unmodified references, hidden.
for obj in bpy.context.scene.objects: obj.hide_set(True)
ob.hide_set(False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,ob.name+'.blend'))
print('Waist edit: jacket down 22mm; trouser top up 25mm, radial ease 8mm; edge Hips weight=1. Topology unchanged.')
print(len(mesh.vertices),'vertices',sum(len(p.vertices)-2 for p in mesh.polygons),'triangles')
