"""Hidden male trouser-waist overlap for the reproduced ragdoll/recovery pose.
Open DD_NavyTracksuit_Male_v002.blend first. Does not change the jacket, body or rig.
"""
import bpy,math,os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
out=r'F:\Dodge&Dislodge\dodge-and-dislodge\_art_staging\Accessory_v002'
ob=bpy.data.objects['DD_NavyTracksuit_Male_v002'];mesh=ob.data
adj=[[] for v in mesh.vertices]
for e in mesh.edges:
 a,b=e.vertices;adj[a].append(b);adj[b].append(a)
seen=set();parts=[]
for v in mesh.vertices:
 if v.index in seen:continue
 stack=[v.index];seen.add(v.index);part=[]
 while stack:
  i=stack.pop();part.append(i)
  for j in adj[i]:
   if j not in seen:seen.add(j);stack.append(j)
 parts.append(part)
yoke=next(p for p in parts if 1000<len(p)<2000 and max(mesh.vertices[i].co.z for i in p)<.9)
body=next(o for o in bpy.context.scene.objects if o.type=='MESH' and o.get('outfit_sex')=='Male');head=body.vertex_groups.find('Head')
polys=[list(p.vertices) for p in body.data.polygons if p.material_index==0 and all(any(g.group==head and g.weight>.99 for g in body.data.vertices[i].groups) for i in p.vertices)]
tree=BVHTree.FromPolygons([v.co for v in body.data.vertices],polys)
def smooth(x):
 x=max(0,min(1,x));return x*x*(3-2*x)
# The original pelvis is a closed dome, not an open waistband: stretching its
# pole does not cover the cylindrical body. Add an actual concealed waistband
# inside the jacket, retaining all original outer garment vertices and weights.
verts=[];faces=[];N=64;rows=6
for j in range(rows):
 z=.73+.30*j/(rows-1)
 for i in range(N):
  a=2*math.pi*i/N;d=Vector((math.sin(a),-math.cos(a),0));hit=tree.ray_cast(Vector((0,0,z))+d*1.5,-d,2)[0]
  r=(math.hypot(hit.x,hit.y) if hit else .46)+.018;verts.append((r*d.x,r*d.y,z))
for j in range(rows-1):
 for i in range(N):faces.append((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i))
liner_mesh=bpy.data.meshes.new('Concealed waist overlap');liner_mesh.from_pydata(verts,[],faces);liner_mesh.update()
liner=bpy.data.objects.new('Concealed waist overlap',liner_mesh);bpy.context.scene.collection.objects.link(liner);liner.matrix_world=ob.matrix_world.copy();liner_mesh.materials.append(mesh.materials[0])
for p in liner_mesh.polygons:p.use_smooth=True
for name in ['Hips','Head']:liner.vertex_groups.new(name=name)
for i,v in enumerate(liner_mesh.vertices):
 h=smooth((v.co.z-.73)/.10);liner.vertex_groups['Head'].add([i],h,'REPLACE');liner.vertex_groups['Hips'].add([i],1-h,'REPLACE')
for item in bpy.context.scene.objects:item.hide_set(False)
bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);liner.select_set(True);bpy.context.view_layer.objects.active=ob;bpy.ops.object.join()
mesh=ob.data;ob.name='DD_NavyTracksuit_Male_v003';arm=next(m.object for m in ob.modifiers if m.type=='ARMATURE');arm.data.pose_position='REST'
for item in bpy.context.scene.objects:item.hide_set(False)
bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);arm.select_set(True);bpy.context.view_layer.objects.active=ob
bpy.ops.export_scene.fbx(filepath=os.path.join(out,ob.name+'.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',use_armature_deform_only=False)
for item in bpy.context.scene.objects:item.hide_set(True)
ob.hide_set(False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,ob.name+'.blend'))
print('Concealed waistband z .73–1.03m, radial clearance 18mm; Head above .83, blend into Hips below. Added 640 triangles, original outer garment retained.')
