"""Run in Blender's Varsity_Blue_v001 scene after importing the two current gameplay FBX.
Creates clothing only, using their exact rest skeleton and torso surface. Never edits bodies.
"""
import bpy, math, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=r'F:\Dodge&Dislodge\dodge-and-dislodge'
OUT=os.path.join(ROOT,'_outfit_staging');os.makedirs(OUT,exist_ok=True)
scene=bpy.data.scenes['Varsity_Blue_v001'];bpy.context.window.scene=scene
def material(name,color,roughness):
 m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=roughness
 return m
mats=[material('Varsity_Blue',(.025,.12,.55),.68),material('Varsity_Cream',(.93,.84,.64),.74),material('Varsity_Orange',(.95,.29,.035),.65)]
for o in list(scene.objects):
 if o.get('varsity_generated'):bpy.data.objects.remove(o,do_unlink=True)
for body in [o for o in scene.objects if 'outfit_sex' in o]:
 sex=body['outfit_sex'];arm=next(m.object for m in body.modifiers if m.type=='ARMATURE');arm.data.pose_position='REST';arm.hide_set(False)
 head=body.vertex_groups.find('Head')
 polys=[list(p.vertices) for p in body.data.polygons if p.material_index==0 and all(any(g.group==head and g.weight>.99 for g in body.data.vertices[i].groups) for i in p.vertices)]
 tree=BVHTree.FromPolygons([v.co for v in body.data.vertices],polys)
 waist_polys=[list(p.vertices) for p in body.data.polygons if 'Waistband' in body.data.materials[p.material_index].name]
 waist_tree=BVHTree.FromPolygons([v.co for v in body.data.vertices],waist_polys)
 verts=[];faces=[];slots=[];weights=[]
 def vert(p,w):verts.append(tuple(p));weights.append(w);return len(verts)-1
 def face(indices,mat=0):faces.append(indices);slots.append(mat)
 def radius(a,z):
  d=Vector((math.sin(a),-math.cos(a),0));p=Vector((0,0,z))+d*1.5
  hit=tree.ray_cast(p,-d,2)[0]
  r=math.hypot(hit.x,hit.y) if hit else .52
  if z<.91:
   rim=waist_tree.ray_cast(p,-d,2)[0]
   if rim:r=max(r,math.hypot(rim.x,rim.y))
  return r
 N=96;rows=22;hem=.855 if sex=='Male' else .835
 def neck(a):return 1.205+.145*(1-math.cos(a))*.5+.055*math.sin(a)**2
 def torso(a,t):
  z=hem+(neck(a)-hem)*t;r=radius(a,z)+.019+.003*math.sin(math.pi*t)
  return Vector((r*math.sin(a),-r*math.cos(a),z))
 # Dense bands at neckline and hem give clean rounded fabric edging without hard flat rims.
 ts=sorted(set([i/rows for i in range(rows+1)]+[.015,.04,.92,.96,.985]))
 for t in ts:
  for i in range(N):vert(torso(2*math.pi*i/N,t),{'Head':1})
 for j in range(len(ts)-1):
  for i in range(N):face((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i),1 if ts[j]>=.92 else 0)
 # Thin inward return edges, no open paper-thin collar/hem.
 for row,t in [(0,0),(len(ts)-1,1)]:
  start=len(verts)
  for i in range(N):
   a=2*math.pi*i/N;p=torso(a,t);p-=Vector((math.sin(a),-math.cos(a),0))*.009;vert(p,{'Head':1})
  for i in range(N):face((row*N+i,start+i,start+(i+1)%N,row*N+(i+1)%N),1 if t else 0)
 # Short sleeves follow existing upper arm bones; root is a soft two-bone shoulder blend.
 for side in ['L','R']:
  bone=arm.data.bones['UpperArm.'+side];h=bone.head_local.copy();d=(bone.tail_local-h).normalized()
  u=Vector((0,1,0));u=(u-d*u.dot(d)).normalized();v=d.cross(u).normalized();start=len(verts);S=32
  for j in range(11):
   t=j/10;center=h+d*(-.045+t*.175);r=.087-.018*t
   w=max(0,1-t*2.6);ww={'Head':w,'UpperArm.'+side:1-w}
   for i in range(S):
    a=2*math.pi*i/S;vert(center+r*(u*math.cos(a)+v*math.sin(a)),ww)
  for j in range(10):
   for i in range(S):face((start+j*S+i,start+j*S+(i+1)%S,start+(j+1)*S+(i+1)%S,start+(j+1)*S+i),1 if j>=8 else 0)
 # Small curved orange chest badge: lies on the actual torso, all Head weighted.
 start=len(verts);C=24
 center=torso(-.42,.70);vert(center+Vector((0,-.009,0)),{'Head':1})
 for i in range(C):
  a=2*math.pi*i/C;x=center.x+.071*math.cos(a);z=center.z+.017*math.sin(a)
  hit=tree.ray_cast(Vector((x,-1.5,z)),Vector((0,1,0)),2)[0];vert((x,(hit.y if hit else center.y)-.029,z),{'Head':1})
 for i in range(C):face((start,start+1+i,start+1+(i+1)%C),2)
 mesh=bpy.data.meshes.new('Varsity_'+sex);mesh.from_pydata(verts,[],faces);mesh.update()
 ob=bpy.data.objects.new('DD_VarsityBlue_'+sex+'_v001',mesh);scene.collection.objects.link(ob);ob['varsity_generated']=True;ob.matrix_world=body.matrix_world.copy()
 for m in mats:mesh.materials.append(m)
 for p,mat in zip(mesh.polygons,slots):p.material_index=mat;p.use_smooth=True
 for name in sorted(set(n for w in weights for n in w)):ob.vertex_groups.new(name=name)
 for i,w in enumerate(weights):
  for n,value in w.items():
   if value>0:ob.vertex_groups[n].add([i],value,'REPLACE')
 mod=ob.modifiers.new('Existing skeleton','ARMATURE');mod.object=arm
 # Correct outward normals on all components, and explicit UVs for editable source.
 bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
 bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project();bpy.ops.object.mode_set(mode='OBJECT')
 arm.select_set(True)
 bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,ob.name+'.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',use_armature_deform_only=False)
 print(sex,len(verts),sum(len(f)-2 for f in faces),'triangles', 'max influences',max(sum(x>0 for x in w.values()) for w in weights))
for o in scene.objects:
 if o.type=='MESH' and 'Hair' in o.name:o.hide_set(not ('CurrentHair' in o.name or 'Female_Hair' in o.name))
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'DD_VarsityBlue_v001.blend'))
