"""Editable cosmetic source builder. Run inside Blender; never modifies body/rig.
The imported Ivy reference establishes metres, Z up, front -Y and approved crown.
Outputs are staged in the repository; delivery to Art is a separate copy step.
"""
import bpy, math, os, json
from mathutils import Vector
from math import sin, cos, pi
ROOT = r'F:\Dodge&Dislodge\dodge-and-dislodge'
OUT = os.path.join(ROOT, '_validation_character', 'hair')
os.makedirs(OUT, exist_ok=True)
for old in list(bpy.data.collections):
 if old.name.startswith('Hair ') and old.name.endswith(' editable'):
  for obj in list(old.objects):bpy.data.objects.remove(obj,do_unlink=True)
  bpy.data.collections.remove(old)
mat=bpy.data.materials.get('CharacterHair_Brown_v001') or bpy.data.materials.new('CharacterHair_Brown_v001')
mat.diffuse_color=(.22,.075,.039,1); mat.use_nodes=True
bs=next(n for n in mat.node_tree.nodes if n.type=='BSDF_PRINCIPLED')
bs.inputs['Base Color'].default_value=mat.diffuse_color;bs.inputs['Roughness'].default_value=.45
styles={}
def mesh(name,v,f):
 m=bpy.data.meshes.new(name);m.from_pydata(v,[],f);m.update()
 o=bpy.data.objects.new(name,m);collection.objects.link(o);m.materials.append(mat)
 for p in m.polygons:p.use_smooth=True
 return o
def cap(name='Crown', rx=.393,ry=.406,base=1.665,top=1.902):
 v=[];f=[];N=40;R=10
 for j in range(R+1):
  t=(j+.025)/(R+.025)*pi/2
  for i in range(N):
   a=2*pi*i/N;v.append((rx*cos(t)*cos(a),.025+ry*cos(t)*sin(a),base+(top-base)*sin(t)))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 f.append(tuple(reversed(range(N))))
 return mesh(name,v,f)
def lock(name,points,width,depth=None):
 # Smooth tapered cubic Bezier lozenge. A closed mesh with twelve-sided cross sections.
 p=[Vector(x) for x in points];depth=width*.65 if depth is None else depth
 v=[];f=[];rings=12;sides=10
 for j in range(rings+1):
  t=j/rings;u=1-t
  c=u**3*p[0]+3*u*u*t*p[1]+3*u*t*t*p[2]+t**3*p[3]
  tangent=(3*u*u*(p[1]-p[0])+6*u*t*(p[2]-p[1])+3*t*t*(p[3]-p[2])).normalized()
  n=tangent.cross(Vector((0,1,0)))
  if n.length<.01:n=tangent.cross(Vector((1,0,0)))
  n.normalize();b=tangent.cross(n).normalized()
  radius=max(.012,sin(pi*t)**.65)*(1-.35*t)
  for i in range(sides):
   a=2*pi*i/sides;v.append(tuple(c+radius*(width*cos(a)*n+depth*sin(a)*b)))
 for j in range(rings):
  for i in range(sides):a=j*sides+i;b=j*sides+(i+1)%sides;f.append((a,b,b+sides,a+sides))
 f.append(tuple(reversed(range(sides))));f.append(tuple(rings*sides+i for i in range(sides)))
 return mesh(name,v,f)
def orb(name,pos,scale):
 v=[];f=[];N=16;R=10
 for j in range(R+1):
  t=pi*j/R
  for i in range(N):
   a=2*pi*i/N;v.append((pos[0]+scale[0]*sin(t)*cos(a),pos[1]+scale[1]*sin(t)*sin(a),pos[2]+scale[2]*cos(t)))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,b,b+N,a+N))
 return mesh(name,v,[tuple(reversed(face)) for face in f])
def bangs(layered=False):
 for i in range(5):
  x=-.31+i*.145
  extra=(.03 if i%2==0 else -.015) if layered else 0
  lock('Swept fringe %02d'%i,[(x+.09,-.02,1.905),(x+.1,-.18,1.98+extra),(x-.02,-.38,1.82),(x-.085,-.397,1.69+extra if layered else 1.725)],.115,.065)
def bowl():
 o=cap(top=1.94)
 for vertex in o.data.vertices:
  a=math.atan2(vertex.co.y-.025,vertex.co.x)
  # Shallow broad panel seams; preserve a single low dome and blunt fringe edge.
  d=.007*(.5+.5*cos(a*12))**6
  vertex.co.x*=1-d/.39;vertex.co.y=.025+(vertex.co.y-.025)*(1-d/.40)
def flat_tress(name,top,bottom,width,depth):
 v=[];f=[];N=16;R=8
 for j in range(R+1):
  t=j/R;c=Vector(top).lerp(Vector(bottom),t);s=.9+.1*sin(pi*t)
  for i in range(N):
   a=2*pi*i/N
   def rounded(x):return math.copysign(abs(x)**.4,x)
   v.append((c.x+s*width*rounded(cos(a)),c.y+s*depth*rounded(sin(a)),c.z))
 for j in range(R):
  for i in range(N):a=j*N+i;b=j*N+(i+1)%N;f.append((a,a+N,b+N,b))
 f.append(tuple(range(N)));f.append(tuple(reversed([R*N+i for i in range(N)])))
 return mesh(name,v,f)
for code in ['M01','M03','M04','M05','F01','F02','F03','F04','F05']:
 collection=bpy.data.collections.new('Hair '+code+' editable');bpy.context.scene.collection.children.link(collection)
 if code=='M01':
  for i in range(7):
   y=-.30+i*.105;z=2.16-.035*i
   lock('Mohawk fin %02d'%i,[(0,y,1.75),(0,y-.11,z),(0,y+.025,z+.12),(0,y+.09,z-.025)],.09,.105)
 elif code=='M03':
  cap(top=1.89)
  for i,(x,y,z,s) in enumerate([(-.27,-.13,1.85,.14),(-.1,-.22,1.91,.145),(.1,-.24,1.88,.14),(.28,-.1,1.85,.14),(-.18,.10,1.95,.145),(.07,.10,1.98,.15),(.27,.13,1.9,.13),(-.03,.30,1.88,.135)]):orb('Curl %02d'%i,(x,y,z),(s,s,s*.9))
 elif code=='M04':bowl()
 elif code=='F01':
  cap(top=1.92)
  for side in [-1,1]:orb('High bun '+str(side),(side*.285,.06,1.955),(.18,.165,.19))
 elif code in ['M05','F02','F03']:
  cap(top=1.91)
  if code=='F03':
   for i in range(3):
    lock('Pixie diagonal fringe '+str(i),[(.23,.08-i*.10,1.88),(.15,-.15-i*.08,1.98),(-.14,-.32-i*.025,1.85),(-.32+i*.045,-.32-i*.025,1.71+i*.025)],.092,.055)
  else:bangs(True)
  if code!='F03':
   for side in [-1,1]:
    for j in range(3 if code=='F02' else 2):
     z=1.72-j*.12
     lock('Side layer %d %d'%(side,j),[(side*.31,-.035,z+.14),(side*.46,.015,z+.03),(side*.47,.06,z-.11),(side*.56,.08,z-.08)],.105,.075)
   for i in range(5):
    x=(i-2)*.14;low=1.29 if code=='F02' else 1.36
    lock('Nape layer %d'%i,[(x*.8,.32,1.79),(x,.50,1.65),(x*1.25,.60,low),(x*1.38,.64,low+.035)],.12,.075)
 elif code=='F04':
  bowl()
  for side in [-1,1]:
   flat_tress('Hime face panel '+str(side),(side*.375,-.20,1.75),(side*.43,-.25,1.39),.063,.09)
  v=[];f=[];N=40;R=10
  for shell in range(2):
   for j in range(R+1):
    t=j/R;rx=.39+.14*t-.035*shell;ry=.42+.17*t-.035*shell
    for i in range(N+1):
     a=pi*i/N;groove=.003*(.5+.5*cos(a*16))**6
     v.append(((rx-groove)*cos(a),.025+(ry-groove)*sin(a),1.77-.64*t))
  layer=(N+1)*(R+1)
  for j in range(R):
   for i in range(N):
    a=j*(N+1)+i;f.append((a,a+N+1,a+N+2,a+1));f.append((a+layer,a+1+layer,a+N+2+layer,a+N+1+layer))
  for i in range(N):
   a=R*(N+1)+i;f.append((a,a+layer,a+1+layer,a+1));f.append((i,i+1,i+1+layer,i+layer))
  for j in range(R):
   for i in [0,N]:a=j*(N+1)+i;f.append((a,a+layer,a+N+1+layer,a+N+1))
  mesh('Hime continuous back curtain',v,f)
 elif code=='F05':
  cap(top=1.92)
  for side in [-1,1]:
   lock('Bubble root '+str(side),[(side*.22,.32,1.77),(side*.22,.46,1.73),(side*.22,.54,1.66),(side*.22,.57,1.58)],.075,.075)
   for j in range(3):
    orb('Back bubble %d %d'%(side,j),(side*.22,.57+j*.035,1.58-j*.17),(.105-j*.006,.115,.118-j*.008))
   lock('Parted crown '+str(side),[(0,-.02,1.92),(side*.16,-.24,1.95),(side*.31,-.34,1.8),(side*.35,-.26,1.68)],.035,.10)
 parts=list(collection.objects)
 # Keep source pieces; make a separate joined export object at identity transform.
 vs=[];fs=[]
 for o in parts:
  off=len(vs);vs.extend([tuple(o.matrix_world@v.co) for v in o.data.vertices]);fs.extend([tuple(off+i for i in p.vertices) for p in o.data.polygons])
 export=mesh('DD_Hair_'+code+'_v001',vs,fs)
 for o in parts:o.hide_set(True);o.hide_render=True
 bpy.ops.object.select_all(action='DESELECT');export.select_set(True);bpy.context.view_layer.objects.active=export
 path=os.path.join(OUT,export.name+'.fbx')
 bpy.ops.export_scene.fbx(filepath=path,use_selection=True,object_types={'MESH'},apply_unit_scale=True,axis_forward='-Z',axis_up='Y',bake_anim=False,add_leaf_bones=False)
 export.hide_set(True);export.hide_render=True
 export.data.calc_loop_triangles();styles[code]={'triangles':len(export.data.loop_triangles),'vertices':len(export.data.vertices),'renderers':1,'materials':1,'export':path}
with open(os.path.join(OUT,'metrics.json'),'w') as f:json.dump(styles,f,indent=2)
bpy.ops.wm.save_as_mainfile(filepath=os.path.join(OUT,'DD_Hair_Collection_v001.blend'))
print(json.dumps(styles))
