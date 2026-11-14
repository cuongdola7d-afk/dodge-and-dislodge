"""Outfit collection v003: local Raglan fit and six choices per character. Requires reference bodies from editable v001.
Preserves body meshes, skeleton/rest pose and clips. Writes only a new outfit source/export.
"""
import bpy, math, os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
ROOT=r'F:\Dodge&Dislodge\dodge-and-dislodge'
OUT=os.path.join(ROOT,'_art_staging','Outfit_v003');os.makedirs(OUT,exist_ok=True)
scene=bpy.data.scenes.get('Outfit_Collection_v003') or bpy.data.scenes.get('Outfit_Collection_v002');scene.name='Outfit_Collection_v003';bpy.context.window.scene=scene
def material(name,color,roughness):
 m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=roughness
 return m
mats=[material('Varsity_Blue',(.025,.12,.55),.68),material('Varsity_Cream',(.93,.84,.64),.74),material('Varsity_Orange',(.95,.29,.035),.65)]
for o in list(scene.objects):
 if o.get('varsity_generated'):bpy.data.objects.remove(o,do_unlink=True)
for style in ['VarsityBlue','VarsityOrange','CreamRaglan','NavyTracksuit','CoralHoodie']:
 if style=='VarsityBlue':active_mats=mats
 elif style=='VarsityOrange':active_mats=[material('Varsity_OrangeBody',(.96,.28,.055),.68),mats[1],mats[1]]
 elif style=='CreamRaglan':active_mats=[material('Raglan_Cream',(.93,.84,.64),.74),material('Raglan_Navy',(.018,.035,.085),.72)]
 elif style=='NavyTracksuit':active_mats=[material('Tracksuit_Navy',(.018,.035,.085),.72),mats[1],material('Tracksuit_DarkNavy',(.012,.022,.045),.72)]
 else:active_mats=[material('Hoodie_Coral',(.96,.22,.105),.72),mats[1],material('Hoodie_DarkCoral',(.73,.12,.055),.74)]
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
  N=96;rows=26;hem=.835 if sex=='Male' else .802
  def neck(a):return 1.205+.145*(1-math.cos(a))*.5+.055*math.sin(a)**2
  def mapped_angle(a,t):
   if style!='CreamRaglan':return a
   q=int(a/(math.pi/2))%4;f=(a/(math.pi/2))%1;w=max(.012,.73*max(0,(t-.45)/.55))
   seam=(math.pi/2-w)/(math.pi/2)
   if q%2==0:f=f/.6666666667*seam if f<2/3 else seam+(f-2/3)*3*(1-seam)
   else:f=f*3*(1-seam) if f<1/3 else (1-seam)+(f-1/3)*1.5*seam
   return (q+f)*math.pi/2
  def torso(a,t):
   a=mapped_angle(a,t)
   z=hem+(neck(a)-hem)*t;r=radius(a,z)+.019+.003*math.sin(math.pi*t)
   if style=='CreamRaglan':r+=(.032 if sex=='Male' else .018)*math.sin(math.pi*min(1,t/.40))**2*max(0,math.cos(a))**.5
   if style in ['NavyTracksuit','CoralHoodie']:r+=.014*math.sin(math.pi*t)
   return Vector((r*math.sin(a),-r*math.cos(a),z))
  # Dense bands at neckline and hem give clean rounded fabric edging without hard flat rims.
  ts=sorted(set([i/rows for i in range(rows+1)]+[.015,.04,.92,.96,.985]))
  def torso_weight(t):
   # Lower rows follow the waistband instead of opening when Head tilts away from Hips.
   transition=.20 if style=='CreamRaglan' else .32
   k=max(0,min(1,1-t/transition));k=k*k*(3-2*k)*.92
   return {'Hips':k,'Head':1-k}
  for t in ts:
   for i in range(N):vert(torso(2*math.pi*i/N,t),torso_weight(t))
  for j in range(len(ts)-1):
   for i in range(N):
    t=(ts[j]+ts[j+1])*.5;a=mapped_angle(2*math.pi*(i+.5)/N,t);w=max(.012,.73*max(0,(t-.45)/.55))
    mat=(2 if style=='CoralHoodie' else 1) if ts[j]>=.92 else 0
    if style=='CreamRaglan':mat=1 if ts[j]>=.96 or (t>.45 and abs(math.cos(a))<math.sin(w)+1e-6) else 0
    face((j*N+i,j*N+(i+1)%N,(j+1)*N+(i+1)%N,(j+1)*N+i),mat)
  # Thin inward return edges, no open paper-thin collar/hem.
  for row,t in [(0,0),(len(ts)-1,1)]:
   start=len(verts)
   for i in range(N):
    a=2*math.pi*i/N;p=torso(a,t);p-=Vector((math.sin(a),-math.cos(a),0))*.009;vert(p,torso_weight(t))
   for i in range(N):face((row*N+i,start+i,start+(i+1)%N,row*N+(i+1)%N),(2 if style=='CoralHoodie' else 1) if t else 0)
  exec(compile(open(os.path.join(ROOT,'tools','art','outfit_v003_parts.py'),encoding='utf-8').read(),'outfit_v003_parts.py','exec'))
  if style in ['NavyTracksuit','CoralHoodie']:
   long_sleeves()
   if style=='NavyTracksuit':tracksuit_pants();front_strip(-.014,.014,.02,.99,1,.009)
   else:hoodie_details()
  else:
   # Short sleeves follow existing upper arm bones; root is a soft two-bone shoulder blend.
   for side in ['L','R']:
    bone=arm.data.bones['UpperArm.'+side];h=bone.head_local.copy();d=(bone.tail_local-h).normalized()
    u=Vector((0,1,0));u=(u-d*u.dot(d)).normalized();v=d.cross(u).normalized();start=len(verts);S=32
    for j in range(11):
     t=j/10;center=h+d*(-.022+t*.205);r=.090-.017*t
     w=max(0,1-t*5.5)*.35;ww={'Clavicle.'+side:w,'UpperArm.'+side:1-w}
     for i in range(S):
      a=2*math.pi*i/S;vert(center+r*(u*math.cos(a)+v*math.sin(a)),ww)
    for j in range(10):
     for i in range(S):face((start+j*S+i,start+j*S+(i+1)%S,start+(j+1)*S+(i+1)%S,start+(j+1)*S+i),(1 if style=='CreamRaglan' or j>=8 else 0))
  if style in ['VarsityBlue','VarsityOrange']:
   # Small curved orange chest badge: lies on the actual torso, all Head weighted.
   start=len(verts);C=24
   center=torso(-.42,.70);vert(center+Vector((0,-.009,0)),{'Head':1})
   for i in range(C):
    a=2*math.pi*i/C;x=center.x+.071*math.cos(a);z=center.z+.017*math.sin(a)
    hit=tree.ray_cast(Vector((x,-1.5,z)),Vector((0,1,0)),2)[0];vert((x,(hit.y if hit else center.y)-.029,z),{'Head':1})
   for i in range(C):face((start,start+1+i,start+1+(i+1)%C),2)
  mesh=bpy.data.meshes.new(style+'_'+sex);mesh.from_pydata(verts,[],faces);mesh.update()
  ob=bpy.data.objects.new('DD_'+style+'_'+sex+('_v003' if style=='VarsityBlue' else '_v002' if style=='CreamRaglan' else '_v001'),mesh);scene.collection.objects.link(ob);ob['varsity_generated']=True;ob.matrix_world=body.matrix_world.copy()
  for m in active_mats:mesh.materials.append(m)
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
# Present one editable outfit/reference combination when opening the source.
for o in scene.objects:o.hide_set(True)
for o in bpy.data.collections['Reference_Female'].objects:
 if o.type=='MESH' and ('Body' in o.name or 'Female_Hair' in o.name):o.hide_set(False)
bpy.data.objects['DD_CoralHoodie_Female_v001'].hide_set(False)
bpy.data.orphans_purge(do_local_ids=True,do_linked_ids=True,do_recursive=True)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'DD_Outfit_Collection_v003.blend'))
