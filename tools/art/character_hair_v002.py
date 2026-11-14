"""Hair-only refinement. Run with bpy; retains editable pieces and a fused export.
Coordinates: metres, Z up, -Y front. Body/rig/reference data is read-only.
"""
import bpy, bmesh, math, os, json
from mathutils import Vector
from math import sin, cos, pi, exp, sqrt
ROOT=r'F:\Dodge&Dislodge\dodge-and-dislodge'
OUT=os.path.join(ROOT,'_validation_character_v002','hair')
os.makedirs(OUT,exist_ok=True)
for c in list(bpy.data.collections):
 if c.name.startswith('Refined hair '):
  for o in list(c.objects):bpy.data.objects.remove(o,do_unlink=True)
  bpy.data.collections.remove(c)
mat=bpy.data.materials.get('CharacterHair_Brown_v002') or bpy.data.materials.new('CharacterHair_Brown_v002')
mat.diffuse_color=(.22,.075,.039,1);mat.use_nodes=True
bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
bs.inputs['Base Color'].default_value=mat.diffuse_color;bs.inputs['Roughness'].default_value=.45
stats={}
def mesh(name,v,f):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 bm=bmesh.new();bm.from_mesh(m);bmesh.ops.remove_doubles(bm,verts=list(bm.verts),dist=.00001);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(m);bm.free()
 o=bpy.data.objects.new(name,m);collection.objects.link(o);m.materials.append(mat)
 for p in m.polygons:p.use_smooth=True
 return o
def cap(name='Fitted crown',top=1.942,base=1.713,rx=.403,ry=.423,panels=0,part=False):
 v=[];f=[];N=96;R=24
 for j in range(R+1):
  t=(j+.01)/(R+.01)*pi/2
  for i in range(N):
   a=2*pi*i/N;x=rx*cos(t)*sin(a);y=.025-ry*cos(t)*cos(a)
   # Broad meridian panels, never separate spheres on a cap.
   seam=(.0045*(.5+.5*cos(a*panels))**14*cos(t)**.5) if panels else 0
   localbase=base+.027*(cos(a)-1)
   z=localbase+(top-localbase)*sin(t)
   if part:z-=.009*exp(-(x/.017)**2)*sin(t)**.5
   v.append((x*(1-seam/.4),.025+(y-.025)*(1-seam/.42),z))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(reversed(range(N))))
 return mesh(name,v,f)
def orb(name,pos,scale,grooves=0):
 N=32;R=20;v=[];f=[]
 for j in range(R+1):
  t=pi*j/R
  for i in range(N):
   a=2*pi*i/N;q=1-.014*(.5+.5*cos(a*grooves))**8 if grooves else 1
   v.append((pos[0]+scale[0]*sin(t)*cos(a)*q,pos[1]+scale[1]*sin(t)*sin(a)*q,pos[2]+scale[2]*cos(t)))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 return mesh(name,v,f)
def sweep(name,points,width,depth,tip=.025,full=False):
 p=[Vector(x) for x in points];v=[];f=[];N=16;R=24;previous=None
 # Width is in the visible tangent plane; depth is along the crown normal.
 for j in range(R+1):
  t=j/R;u=1-t;c=u**3*p[0]+3*u*u*t*p[1]+3*u*t*t*p[2]+t**3*p[3]
  tangent=(3*u*u*(p[1]-p[0])+6*u*t*(p[2]-p[1])+3*t*t*(p[3]-p[2])).normalized()
  if previous is None:
   reference=Vector((0,1,0)) if abs(tangent.x)>.8 else Vector((1,0,0))
  else:reference=previous
  n=(reference-tangent*reference.dot(tangent)).normalized();previous=n
  b=tangent.cross(n).normalized()
  r=(.68+.32*sin(pi*t))*(1-(1-tip)*t**2.6) if not full else (.8+.2*sin(pi*t))
  for i in range(N):a=2*pi*i/N;v.append(tuple(c+r*(width*cos(a)*n+depth*sin(a)*b)))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(reversed(range(N))));f.append(tuple(R*N+i for i in range(N)))
 return mesh(name,v,f)
def fringe(wolf=False,pixie=False):
 # Curves travel DOWN and across the forehead; their roots overlap the crown.
 count=5 if wolf else 4 if pixie else 5
 for i in range(count):
  k=i/(count-1)
  root=(.16-.05*k,.14-.27*k,1.915+.012*sin(pi*k))
  end=(-.355+.58*k,-.28-.12*sin(pi*k),1.745+(.045 if i%2 else 0) if wolf else 1.755+.06*k)
  if pixie:end=(-.36+.50*k,-.29-.10*sin(pi*k),1.72+.09*k)
  sweep(('Layered' if wolf else 'Short asymmetric' if pixie else 'Combed')+' fringe %02d'%i,
        [root,(-.02+.13*k,-.16,2.005 if wolf else 1.98),(-.28+.50*k,-.445,1.87),end],.092 if wolf else .078,.042 if wolf else .035)
def blunt_fringe():
 for i in range(7):
  x=(i-3)*.105;y=-.43*sqrt(max(.3,1-(x/.46)**2))
  sweep('Blunt flowing fringe panel '+str(i),[(x*.2,.015,1.927),(x*.8,-.20,1.985),(x,y-.025,1.845),(x,y-.022,1.741)],.061,.025,tip=.8,full=True)
def flow_cap(mode):
 # One continuous scalp surface. Curved ridges shape large locks without tunnels
 # from intersecting tubes. The lower boundary is the actual fringe silhouette.
 v=[];f=[];N=128;R=36
 bowl=mode in ['bowl','hime'];wolf=mode=='wolf';pixie=mode=='pixie'
 top=1.963 if bowl else 1.985 if wolf else 1.944 if mode=='mullet' else 1.954
 for j in range(R+1):
  theta=(j+.01)/(R+.01)*pi/2
  for i in range(N):
   a=2*pi*i/N;front=max(0,cos(a));side=sin(a)
   phase=a*(12 if bowl else 10 if wolf else 9)+theta*(0 if bowl else 3.5)
   wave=(.5+.5*cos(phase))**.7
   base=1.718
   base+=.027*(cos(a)-1)
   if wolf:base+=front*(.008+.088*(.5-.5*cos(a*10)))
   elif pixie:base+=.044*side+front*(.012+.072*(.5-.5*cos(a*9)))
   elif not bowl:base+=front*(.012+.060*(.5-.5*cos(a*9)))
   ridge=(.037 if bowl else .033)*wave*cos(theta)**.4
   radius=(.411 if bowl else .399)+ridge
   ry=(.428 if bowl else .417)+front*.017+ridge
   x=radius*cos(theta)*sin(a);y=.025-ry*cos(theta)*cos(a)
   z=base+(top-base)*sin(theta)
   z+=.016*wave*sin(theta)*cos(theta)**.5
   if pixie:x-=.035*sin(theta)
   if mode in ['ivy','pixie']:
    partx=.145 if mode=='ivy' else .19
    z-=.009*exp(-((x-partx)/.015)**2)*sin(theta)**.4
   v.append((x,y,z))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(reversed(range(N))));mesh(mode+' continuous sculpted flow',v,f)
 if mode in ['wolf','pixie','mullet']:
  cap('Underlying fitted fringe roots',top=1.913,base=1.704,rx=.392,ry=.416)
def side_layers(short=False,mullet=False):
 for side in [-1,1]:
  for j in range(2 if mullet else 3):
   z=1.76-j*(.11 if mullet else .105)
   sweep('Swept temple %d %d'%(side,j),[(side*.30,.01,z+.09),(side*.42,.005,z+.02),(side*.45,.06,z-.08),(side*(.48 if mullet else .525),.09,z-.055)],.072 if mullet else .085,.047)
def scalp_petals(pixie=False):
 # Raised, tapered locks follow the scalp envelope all along their length.
 # Their inner halves remain buried, avoiding the tunnels of free arched tubes.
 for k,endx in enumerate([-.30,-.12,.07,.23] if not pixie else [-.30,-.10,.10]):
  p=[Vector((.13-k*.01,0,1.948)),Vector((.08-k*.015,0,1.979)),Vector((endx+.055,0,1.86)),Vector((endx,0,1.729+k*.02 if not pixie else 1.70+k*.037))]
  centers=[];R=24;N=16
  for j in range(R+1):
   t=j/R;u=1-t;c=u**3*p[0]+3*u*u*t*p[1]+3*u*t*t*p[2]+t**3*p[3]
   q=max(.018,1-(c.x/.445)**2-((c.z-1.718)/.267)**2)
   c.y=.025-.448*sqrt(q)-.004;centers.append(c)
  v=[];f=[]
  for j,c in enumerate(centers):
   t=j/R;d=(centers[min(R,j+1)]-centers[max(0,j-1)]).normalized();n=(Vector((1,0,0))-d*d.x).normalized();b=d.cross(n).normalized()
   r=(.72+.28*sin(pi*t))*(1-.975*t**2.8)
   outward=Vector((c.x/.445,(c.y-.025)/.448,(c.z-1.718)/.267)).normalized()
   for i in range(N):
    a=2*pi*i/N;depth=.025 if (b*sin(a)).dot(outward)>0 else .135
    v.append(tuple(c+r*((.068 if pixie else .076)*cos(a)*n+depth*sin(a)*b)))
  for j in range(R):
   for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
  f.extend([tuple(reversed(range(N))),tuple(R*N+i for i in range(N))]);mesh('Scalp-following layered fringe '+str(k),v,f)
def nape(mullet=False):
 # Five soft, uneven fans. Longer in the middle, fanned at the sides.
 for i in range(5):
  k=(i-2)/2;x=k*.23;low=(1.24 if mullet else 1.36)+.075*abs(k)
  sweep('Feathered nape %02d'%i,[(x*.9,.30,1.79),(x,.49,1.68),(x*1.35,.58,low-.02),(x*1.6,.60,low+.02)],.108,.047)
def curtain():
 v=[];f=[];N=64;R=24
 for shell in range(2):
  for j in range(R+1):
   t=j/R;rx=.417+.20*t**.7-.035*shell;ry=.44+.21*t-.035*shell
   for i in range(N+1):
    a=.24+(pi-.48)*i/N;groove=.002*(.5+.5*cos(a*12))**10
    z=1.79-.64*t+.014*cos(a*6)*t**5
    v.append(((rx-groove)*cos(a),.025+(ry-groove)*sin(a),z))
 layer=(N+1)*(R+1)
 for j in range(R):
  for i in range(N):
   a=j*(N+1)+i;f.extend([(a,a+1,a+N+2,a+N+1),(a+layer,a+N+1+layer,a+N+2+layer,a+1+layer)])
 for i in range(N):
  a=R*(N+1)+i;f.extend([(a,a+layer,a+1+layer,a+1),(i,i+1,i+1+layer,i+layer)])
 for j in range(R):
  for i in [0,N]:a=j*(N+1)+i;f.append((a,a+N+1,a+N+1+layer,a+layer))
 mesh('Long rounded Hime back layer',v,f)
def bubble_tail(side):
 # Continuous surface: three bulges separated by narrow rounded waists.
 v=[];f=[];N=24;R=72
 for j in range(R+1):
  t=j/R;z=1.69-.61*t;wave=sin(pi*3*t)**2
  rad=(.052+.054*wave)*(1-.12*t)
  rad*=min(1,.15+(1-t)*22)
  x=side*(.22+.025*sin(pi*t));y=.55+.09*t
  for i in range(N):a=2*pi*i/N;v.append((x+rad*cos(a),y+rad*1.10*sin(a),z))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(reversed(range(N))));f.append(tuple(R*N+i for i in range(N)))
 mesh('Continuous bubble tail '+str(side),v,f)
def build(code):
 if code=='M01':
  for j,(y,z,rx,ry,rz,tilt) in enumerate([(-.22,2.015,.108,.115,.215,24),(-.045,1.985,.095,.107,.192,28),(.12,1.935,.087,.103,.164,31),(.265,1.868,.079,.095,.135,35),(.37,1.785,.067,.082,.10,38)]):
   obj=orb('Curved connected crest lobe '+str(j),(0,0,0),(rx,ry,rz))
   rotation=__import__('mathutils').Matrix.Rotation(math.radians(tilt),4,'X')
   for vertex in obj.data.vertices:vertex.co=rotation@vertex.co+Vector((0,y,z))
 elif code=='M02':
  # Keep the approved side part and lock layout from the actual Ivy source.
  source=r'F:\Dodge&Dislodge\DodgeDislodge_Art\Blender\DD_Hair_IvyLeague_v001.blend'
  with bpy.data.libraries.load(source,link=False) as (src,dst):dst.objects=['DD_Hair_IvyLeague_v001']
  ivy=dst.objects[0];collection.objects.link(ivy);ivy.data=ivy.data.copy();ivy.name='Existing Ivy layout refined'
  for vertex in ivy.data.vertices:
   vertex.co.x*=-1;vertex.co.y*=-1
   vertex.co.z=1.70+(vertex.co.z-1.70)*.92
  cap('Ivy hidden root infill',top=1.905,base=1.69,rx=.385,ry=.402)
 elif code=='M03':
  cap(top=1.855,rx=.382,ry=.403)
  for i,(x,y,z,s) in enumerate([(-.27,-.15,1.86,.133),(-.10,-.25,1.895,.143),(.11,-.25,1.885,.139),(.28,-.13,1.845,.13),(-.20,.07,1.925,.14),(.035,.09,1.946,.146),(.245,.10,1.90,.135),(-.04,.29,1.856,.14)]):
   orb('Overlapping curl cluster %02d'%i,(x,y,z-.033),(s,s*.94,s*.83))
 elif code=='M04':
  flow_cap('bowl')
 elif code=='M05':
  flow_cap('mullet')
  side_layers(mullet=True);nape(mullet=True)
 elif code=='F01':
  cap(top=1.935,panels=8,part=True)
  for side in [-1,1]:
   orb('Bun gathered root '+str(side),(side*.255,.065,1.91),(.136,.13,.13))
   orb('Soft divided high bun '+str(side),(side*.29,.07,1.98),(.167,.151,.165),grooves=5)
 elif code=='F02':
  flow_cap('wolf');scalp_petals();side_layers();nape()
  sweep('Wolf crown flick',[(.03,.04,1.91),(.02,-.04,2.005),(-.05,-.12,2.035),(-.16,-.13,2.045)],.065,.033)
 elif code=='F03':
  flow_cap('pixie');scalp_petals(pixie=True)
  for side in [-1,1]:
   for j in range(2):
    sweep('Pixie tapered side %d %d'%(side,j),[(side*.28,.08,1.82),(side*.35,-.035,1.81),(side*.39,-.08,1.75-j*.05),(side*.39,-.09,1.72-j*.04)],.048,.026)
 elif code=='F04':
  flow_cap('hime');curtain()
  for side in [-1,1]:
   sweep('Rounded Hime cheek layer '+str(side),[(side*.34,-.12,1.82),(side*.385,-.23,1.72),(side*.42,-.265,1.48),(side*.435,-.27,1.415)],.058,.034,tip=.85,full=True)
 elif code=='F05':
  cap('Clean center-parted bubble crown',top=1.943,part=True)
  for side in [-1,1]:
   sweep('Gathered rear root '+str(side),[(side*.18,.31,1.80),(side*.21,.43,1.77),(side*.22,.51,1.73),(side*.22,.55,1.66)],.068,.059,tip=.8,full=True)
   bubble_tail(side)

for code in ['M01','M02','M03','M04','M05','F01','F02','F03','F04','F05']:
 collection=bpy.data.collections.new('Refined hair '+code+' editable');bpy.context.scene.collection.children.link(collection)
 build(code);parts=list(collection.objects);v=[];f=[]
 for obj in parts:
  offset=len(v);v.extend(tuple(obj.matrix_world@p.co) for p in obj.data.vertices);f.extend(tuple(offset+i for i in p.vertices) for p in obj.data.polygons)
 export=mesh('DD_Hair_'+code+'_v002',v,f)
 bpy.ops.object.select_all(action='DESELECT');export.select_set(True);bpy.context.view_layer.objects.active=export
 # Fuse intersections only within this hair. The body is never selected or modified.
 if code not in ['M04','M02']:
  export.data.remesh_voxel_size=.0055;bpy.ops.object.voxel_remesh()
  if code in ['F02','F03']:
   # Close narrow undercuts at the layered fringe roots, then return the outer
   # envelope. This changes geometry instead of masking seams with lighting.
   grow=export.modifiers.new('Close fine fringe-root cuts','DISPLACE');grow.direction='NORMAL';grow.mid_level=0;grow.strength=.014;bpy.ops.object.modifier_apply(modifier=grow.name)
   bpy.ops.object.voxel_remesh()
   restore=export.modifiers.new('Restore hair envelope','DISPLACE');restore.direction='NORMAL';restore.mid_level=0;restore.strength=-.012;bpy.ops.object.modifier_apply(modifier=restore.name)
  smooth=export.modifiers.new('Soft root transitions','SMOOTH');smooth.factor=.72 if code in ['F02','F03'] else .65;smooth.iterations=30 if code in ['F02','F03'] else 5;bpy.ops.object.modifier_apply(modifier=smooth.name)
 export.data.calc_loop_triangles();before=len(export.data.loop_triangles)
 target=5200 if code in ['F02','F04','M05','F05'] else 3800
 if before>target:
  dec=export.modifiers.new('Hair silhouette budget','DECIMATE');dec.ratio=target/before;bpy.ops.object.modifier_apply(modifier=dec.name)
 for poly in export.data.polygons:poly.use_smooth=True
 for part in parts:part.hide_set(True);part.hide_render=True
 bpy.ops.export_scene.fbx(filepath=os.path.join(OUT,export.name+'.fbx'),use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
 export.data.calc_loop_triangles();stats[code]={'triangles':len(export.data.loop_triangles),'vertices':len(export.data.vertices),'raw_triangles':before,'bounds':[[min(v.co[k] for v in export.data.vertices),max(v.co[k] for v in export.data.vertices)] for k in range(3)]}
 export.hide_set(True);export.hide_render=True
with open(os.path.join(OUT,'metrics.json'),'w') as fp:json.dump(stats,fp,indent=2)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'DD_Hair_Collection_v002.blend'))
print(json.dumps(stats))
