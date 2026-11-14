"""Six editable cartoon accessories, fitted to both approved RoundAthlete references.
Run in Blender with DD_NavyTracksuit_Male_v002.blend (or collection v003) open.
Only new accessories/source/export are written; reference meshes and rigs stay intact.
"""
import bpy,math,os
from mathutils import Vector
from mathutils.bvhtree import BVHTree
pi=math.pi
out=r'F:\Dodge&Dislodge\dodge-and-dislodge\_art_staging\Accessory_v002'
os.makedirs(out,exist_ok=True)
scene=bpy.context.scene;scene.name='Accessory_Collection_v002'
for ob in list(scene.objects):
 if ob.get('accessory_generated') and any(s in ob.name for s in ['GoldChain','ChampionBelt','ShortCape']):bpy.data.objects.remove(ob,do_unlink=True)
def material(name,color,rough=.4,metal=0):
 m=bpy.data.materials.get(name) or bpy.data.materials.new(name);m.diffuse_color=(*color,1);m.use_nodes=True
 p=next(n for n in m.node_tree.nodes if n.type=='BSDF_PRINCIPLED');p.inputs['Base Color'].default_value=(*color,1);p.inputs['Roughness'].default_value=rough;p.inputs['Metallic'].default_value=metal
 return m
mats=[material('ACC_Gold',(.83,.49,.075),.3,.65),material('ACC_Silver',(.65,.72,.78),.25,.75),material('ACC_Ink',(.012,.02,.033),.36),material('ACC_Navy',(.018,.04,.09),.5),material('ACC_Cream',(.94,.86,.67),.5),material('ACC_Red',(.68,.018,.055),.55),material('ACC_Lens',(.015,.024,.034),.22),material('ACC_LightGold',(1,.72,.2),.32,.55)]
for body in [o for o in scene.objects if o.type=='MESH' and 'outfit_sex' in o]:
 sex=body['outfit_sex'];arm=next(m.object for m in body.modifiers if m.type=='ARMATURE');arm.data.pose_position='REST';arm.hide_set(False)
 head=body.vertex_groups.find('Head')
 polys=[list(p.vertices) for p in body.data.polygons if p.material_index==0 and all(any(g.group==head and g.weight>.99 for g in body.data.vertices[i].groups) for i in p.vertices)]
 tree=BVHTree.FromPolygons([v.co for v in body.data.vertices],polys)
 def radius(a,z):
  d=Vector((math.sin(a),-math.cos(a),0));hit=tree.ray_cast(Vector((0,0,z))+d*1.5,-d,2)[0]
  return math.hypot(hit.x,hit.y) if hit else .48
 # Fit to the real hoodie torso, excluding detached sleeves, pocket and hood.
 hoodie=bpy.data.objects['DD_CoralHoodie_'+sex+'_v001'];adj=[[] for v in hoodie.data.vertices]
 for e in hoodie.data.edges:
  a,b=e.vertices;adj[a].append(b);adj[b].append(a)
 seen=set();parts=[]
 for v in hoodie.data.vertices:
  if v.index in seen:continue
  stack=[v.index];seen.add(v.index);part=[]
  while stack:
   k=stack.pop();part.append(k)
   for j in adj[k]:
    if j not in seen:seen.add(j);stack.append(j)
  parts.append(part)
 torso=set(max(parts,key=len));cloth=BVHTree.FromPolygons([v.co for v in hoodie.data.vertices],[list(p.vertices) for p in hoodie.data.polygons if all(i in torso for i in p.vertices)])
 def dressed_radius(a,z):
  d=Vector((math.sin(a),-math.cos(a),0));hit=cloth.ray_cast(Vector((0,0,z))+d*1.5,-d,2)[0]
  return max(radius(a,z),math.hypot(hit.x,hit.y)) if hit else radius(a,z)
 for style in ['GoldChain','ChampionBelt','ShortCape']:
  vs=[];fs=[];slots=[];weights=[]
  def V(p,w=None):vs.append(tuple(p));weights.append(w or {'Head':1});return len(vs)-1
  def F(ids,mat):fs.append(tuple(ids));slots.append(mat)
  def tube(points,r,mat,w=None,n=8):
   start=len(vs)
   for j,p in enumerate(points):
    p=Vector(p);d=Vector(points[min(j+1,len(points)-1)])-Vector(points[max(j-1,0)]);d.normalize();u=Vector((0,1,0))
    if abs(u.dot(d))>.95:u=Vector((1,0,0))
    u=(u-d*u.dot(d)).normalized();v=d.cross(u)
    for i in range(n):V(p+r*(u*math.cos(2*pi*i/n)+v*math.sin(2*pi*i/n)),w)
   for j in range(len(points)-1):
    for i in range(n):F((start+j*n+i,start+j*n+(i+1)%n,start+(j+1)*n+(i+1)%n,start+(j+1)*n+i),mat)
   F(tuple(reversed(range(start,start+n))),mat);F(tuple(range(start+(len(points)-1)*n,start+len(points)*n)),mat)
  def orb(c,s,mat,w=None,N=24,R=12):
   start=len(vs);c=Vector(c)
   for j in range(R+1):
    b=.001+(pi-.002)*j/R
    for i in range(N):a=2*pi*i/N;V(c+Vector((s[0]*math.sin(b)*math.cos(a),s[1]*math.sin(b)*math.sin(a),s[2]*math.cos(b))),w)
   for j in range(R):
    for i in range(N):F((start+j*N+i,start+j*N+(i+1)%N,start+(j+1)*N+(i+1)%N,start+(j+1)*N+i),mat)
  def ring(c,u,v,rx,ry,t,mat,N=24):
   c=Vector(c);u=Vector(u);v=Vector(v);tube([c+u*rx*math.cos(2*pi*i/N)+v*ry*math.sin(2*pi*i/N) for i in range(N+1)],t,mat)
  def panel(points,depth,mat,w=None):
   start=len(vs);N=len(points)
   for y in [0,depth]:
    for p in points:V(Vector(p)+Vector((0,y,0)),w)
   F(tuple(reversed(range(start,start+N))),mat);F(tuple(range(start+N,start+2*N)),mat)
   for i in range(N):F((start+i,start+(i+1)%N,start+(i+1)%N+N,start+i+N),mat)
  def roundrect(cx,cy,cz,rx,rz,corner):
   return [Vector((cx+x*(rx-corner)+corner*math.cos(a),cy,cz+z*(rz-corner)+corner*math.sin(a))) for x,z,start in [(1,1,0),(-1,1,90),(-1,-1,180),(1,-1,270)] for a in [math.radians(start+i*90/6) for i in range(7)]]
  if style=='GoldChain':
   def center(a):
    z=1.30-.28*max(0,math.cos(a))**.75;r=max(radius(a,z)+.045,dressed_radius(a,z)+.035)
    return Vector((r*math.sin(a),-r*math.cos(a),z))
   for j in range(28):
    a=2*pi*j/28;c=center(a);t=(center(a+.015)-center(a-.015)).normalized();normal=Vector((math.sin(a),-math.cos(a),.3)).normalized();normal=(normal-t*normal.dot(t)).normalized();other=t.cross(normal).normalized()
    twist=math.radians(60 if j%2 else -15);v=other*math.cos(twist)+normal*math.sin(twist)
    ring(c,t,v,.076,.051,.0215,0,20)
  elif style=='SilverHelix':
   c=Vector((.486,-.066,1.578));points=[c+Vector((.052*math.cos(a),0,.061*math.sin(a))) for a in [math.radians(-55+i*290/36) for i in range(37)]]
   tube(points,.014,1,n=12)
   for p in [points[0],points[-1]]:orb(p,(.018,.018,.018),1,N=16,R=8)
  elif style=='BlackShades':
   for sign in [-1,1]:
    points=roundrect(sign*.162,-.555,1.49,.145,.099,.04)
    points=[Vector((p.x,p.y+.065*(abs(p.x)/.32)**2,p.z)) for p in points]
    tube(points+[points[0]],.018,2,n=10)
    inner=roundrect(sign*.162,-.551,1.49,.126,.081,.034);inner=[Vector((p.x,p.y+.065*(abs(p.x)/.32)**2,p.z)) for p in inner];panel(inner,.017,6)
    tube([(sign*.305,-.49,1.545),(sign*.37,-.34,1.55),(sign*.445,-.12,1.545),(sign*.46,.01,1.51)],.017,2,n=10)
   tube([(-.035,-.558,1.535),(0,-.571,1.546),(.035,-.558,1.535)],.017,2,n=10)
  elif style=='ChampionBelt':
   start=len(vs);N=96
   for j in range(7):
    z=.89+j/6*.22
    for i in range(N):
     a=2*pi*i/N;r=dressed_radius(a,z)+.016
     # Match the hoodie's waist transition rather than letting the belt lag behind it.
     p=(r*math.sin(a),-r*math.cos(a),z);near=min((hoodie.data.vertices[k] for k in torso),key=lambda v:(v.co-Vector(p)).length_squared)
     w={hoodie.vertex_groups[g.group].name:g.weight for g in near.groups};V(p,w)
   for j in range(6):
    for i in range(N):F((start+j*N+i,start+j*N+(i+1)%N,start+(j+1)*N+(i+1)%N,start+(j+1)*N+i),2)
   y=-dressed_radius(0,1.0)-.045
   orb((0,y,1.0),(.242,.034,.157),0,N=40,R=18)
   ring((0,y-.026,1.0),(1,0,0),(0,0,1),.219,.137,.008,7,48)
   crown=[(-.10,y-.046,.974),(-.118,y-.046,1.055),(-.055,y-.046,1.018),(0,y-.046,1.088),(.055,y-.046,1.018),(.118,y-.046,1.055),(.10,y-.046,.974)]
   panel(crown,.009,7);tube([(-.10,y-.05,.968),(.10,y-.05,.968)],.009,7)
   for sign in [-1,1]:
    tube([(sign*.055,y-.048,.887),(sign*.14,y-.048,.924),(sign*.17,y-.048,1.01),(sign*.144,y-.048,1.08)],.005,7)
    for k in range(6):
     a=-1.1+k*.35;x=sign*(.15+.02*math.cos(a));z=.935+k*.024
     orb((x,y-.051,z),(.018,.007,.009),7,N=12,R=6)
    x=sign*.382;sy=-.47;outline=roundrect(x,sy,1.0,.084,.106,.025);panel(outline,.025,0)
    star=[]
    for k in range(10):a=pi/2+2*pi*k/10;r=.057 if k%2==0 else .026;star.append((x+r*math.cos(a),sy-.013,1.0+r*math.sin(a)))
    panel(star,.007,7)
  elif style=='Headphones':
   # Arch is behind the forehead tuft and above the approved scalp/hair caps.
   points=[(.545*math.cos(a),.07,1.51+.49*math.sin(a)) for a in [pi*i/48 for i in range(49)]]
   tube(points,.039,3,n=12)
   tube([(x,y-.004,z-.028) for x,y,z in points[4:-4]],.019,2,n=10)
   for sign in [-1,1]:
    orb((sign*.528,-.012,1.51),(.107,.137,.171),3,N=32,R=16)
    orb((sign*.615,-.012,1.51),(.047,.119,.145),4,N=32,R=16)
    orb((sign*.653,-.012,1.51),(.011,.072,.09),4,N=24,R=12)
  elif style=='ShortCape':
   start=len(vs);C=48;R=24
   for shell in range(2):
    for j in range(R+1):
     t=j/R
     for i in range(C+1):
      u=-1+2*i/C;x=u*(.39+.18*t);z=1.45-.59*t-.10*abs(u)*(1-t)+.025*math.cos(u*pi*3)*t*t
      rx=radius(pi/2,z)+.04;ry=radius(pi,z)
      # Continuous fitted surface: ray-hit/miss at an edge must not make sawtooth folds.
      y=ry*math.sqrt(max(.12,1-(x/rx)**2))+.030+.24*t*t+.012*math.cos(u*pi*5)*(t*.7+.3)+shell*.012
      # Tuck the cloth under the long hair tails and the lowered hoodie hood.
      y-=.018*math.exp(-((abs(x)-.24)/.10)**4)*math.sin(pi*min(1,max(0,(z-1.06)/.40)))**2
      V((x,y,z))
   layer=(C+1)*(R+1)
   for j in range(R):
    for i in range(C):
     a=start+j*(C+1)+i;F((a,a+1,a+C+2,a+C+1),5);a+=layer;F((a,a+C+1,a+C+2,a+1),5)
   for i in range(C):
    a=start+i;F((a,a+layer,a+layer+1,a+1),5);a=start+R*(C+1)+i;F((a,a+1,a+layer+1,a+layer),5)
   for j in range(R):
    for i in [0,C]:a=start+j*(C+1)+i;F((a,a+C+1,a+C+1+layer,a+layer),5)
   for sign in [-1,1]:
    hit=tree.ray_cast(Vector((sign*.36,1.5,1.37)),Vector((0,-1,0)),2)[0]
    orb((sign*.36,(hit.y if hit else .30)+.045,1.37),(.033,.018,.033),5,N=16,R=8)
  mesh=bpy.data.meshes.new(style+'_'+sex);mesh.from_pydata(vs,[],fs);mesh.update()
  ob=bpy.data.objects.new('DD_ACC_'+style+'_'+sex+'_v001',mesh);scene.collection.objects.link(ob);ob.matrix_world=body.matrix_world.copy();ob['accessory_generated']=True
  used=sorted(set(slots))
  for i in used:mesh.materials.append(mats[i])
  for p,slot in zip(mesh.polygons,slots):p.material_index=used.index(slot);p.use_smooth=True
  for n in sorted({n for w in weights for n in w}):ob.vertex_groups.new(name=n)
  for i,w in enumerate(weights):
   for n,value in w.items():ob.vertex_groups[n].add([i],value,'REPLACE')
  mod=ob.modifiers.new('Existing skeleton','ARMATURE');mod.object=arm
  if style=='ChampionBelt':
   fitted=[v.co.copy() for v in mesh.vertices[:96*7]]
   for v in mesh.vertices[:96*7]:
    a=math.atan2(v.co.x,-v.co.y);r=radius(a,v.co.z)+.009+.035*abs(math.cos(a))**2
    v.co.x=r*math.sin(a);v.co.y=-r*math.cos(a)
   ob.shape_key_add(name='Basis');fit=ob.shape_key_add(name='BeltClothFit')
   for i,p in enumerate(fitted):fit.data[i].co=p
   fit.value=0
  if style=='ShortCape':
   ob.shape_key_add(name='Basis');sway=ob.shape_key_add(name='CapeHemSway')
   for v,key in zip(mesh.vertices,sway.data):
    t=max(0,min(1,(1.45-v.co.z)/.59));k=t*t*t
    key.co.y+=.035*k;key.co.x+=.025*k*math.cos(v.co.x*7);key.co.z+=.012*k*math.sin(v.co.x*8)
   sway.value=0
  for obj in scene.objects:obj.hide_set(False)
  bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
  bpy.ops.object.mode_set(mode='EDIT');bpy.ops.mesh.select_all(action='SELECT');bpy.ops.mesh.normals_make_consistent(inside=False);bpy.ops.uv.smart_project();bpy.ops.object.mode_set(mode='OBJECT');arm.select_set(True)
  bpy.ops.export_scene.fbx(filepath=os.path.join(out,ob.name+'.fbx'),use_selection=True,object_types={'MESH','ARMATURE'},add_leaf_bones=False,bake_anim=False,axis_forward='-Z',axis_up='Y',use_armature_deform_only=False,use_mesh_modifiers=False)
  print(ob.name,len(vs),'vertices',sum(len(f)-2 for f in fs),'triangles')
for ob in scene.objects:ob.hide_set(True)
for ob in scene.objects:
 if ob.get('outfit_sex')=='Male' or ob.name=='DD_ACC_GoldChain_Male_v001':ob.hide_set(False)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(out,'DD_Accessory_Collection_v002.blend'))
