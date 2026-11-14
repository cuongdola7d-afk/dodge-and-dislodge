"""Geometry helpers executed inside the clothing generator; all dimensions in model local metres."""
def tube_path(points,radii,point_weights,mat=0,sides=24,stripe=False):
 start=len(verts)
 for j,p in enumerate(points):
  d=(points[min(j+1,len(points)-1)]-points[max(j-1,0)]).normalized();u=Vector((0,1,0));u=(u-d*u.dot(d)).normalized();v=d.cross(u).normalized()
  for i in range(sides):
   a=2*math.pi*i/sides;vert(p+radii[j]*(u*math.cos(a)+v*math.sin(a)),point_weights[j])
 for j in range(len(points)-1):
  for i in range(sides):
   m=mat
   if stripe and i in [sides//4-1,sides//4,sides*3//4-1,sides*3//4]:m=1
   face((start+j*sides+i,start+j*sides+(i+1)%sides,start+(j+1)*sides+(i+1)%sides,start+(j+1)*sides+i),m)
def ellipsoid(center,scale,w,mat=0,segments=32,rings=14):
 start=len(verts)
 for j in range(rings+1):
  p=.002+(math.pi-.004)*j/rings
  for i in range(segments):
   a=2*math.pi*i/segments;vert(center+Vector((scale[0]*math.sin(p)*math.cos(a),scale[1]*math.sin(p)*math.sin(a),scale[2]*math.cos(p))),w)
 for j in range(rings):
  for i in range(segments):face((start+j*segments+i,start+j*segments+(i+1)%segments,start+(j+1)*segments+(i+1)%segments,start+(j+1)*segments+i),mat)
def long_sleeves():
 for side in ['L','R']:
  upper=arm.data.bones['UpperArm.'+side];lower=arm.data.bones['ForeArm.'+side]
  points=[];radii=[];ww=[]
  for j in range(23):
   t=j/22*2
   if t<=1:p=upper.head_local.lerp(upper.tail_local,t)
   else:p=lower.head_local.lerp(lower.tail_local,min(1,(t-1)*.92))
   f=max(0,min(1,(t-.76)/.48));w={'UpperArm.'+side:1-f,'ForeArm.'+side:f}
   if t<.16:w={'Clavicle.'+side:.30*(1-t/.16),'UpperArm.'+side:1-.30*(1-t/.16)}
   points.append(p);radii.append(.082-.027*t/2);ww.append(w)
  tube_path(points,radii,ww,0,32,style=='NavyTracksuit')
  # Fabric cuff, following the forearm and leaving the approved hand free.
  tube_path(points[-2:], [r+.003 for r in radii[-2:]],ww[-2:],1 if style=='NavyTracksuit' else 2,32)
def tracksuit_pants():
 male=next(o for o in scene.objects if o.get('outfit_sex')=='Male')
 chosen=[p for p in male.data.polygons if any(n in male.data.materials[p.material_index].name for n in ['ShortsNavy'])]
 ids=sorted({i for p in chosen for i in p.vertices});lookup={i:j for j,i in enumerate(ids)};coords=[];pweights=[]
 for i in ids:
  p=male.data.vertices[i].co.copy();side='L' if p.x>=0 else 'R';bone=arm.data.bones['Thigh.'+side];center=bone.head_local
  k=max(0,min(1,(.68-p.z)/.13));d=Vector((p.x-center.x,p.y-center.y,0));d.normalize()
  p.x=p.x*(1-k)+(center.x+d.x*.141)*k;p.y=p.y*(1-k)+(center.y+d.y*.141)*k
  coords.append(p);f=max(0,min(1,(.66-p.z)/.12));pweights.append({'Hips':1-f,'Thigh.'+side:f})
 tmp=bpy.data.meshes.new('pants yoke source');tmp.from_pydata(coords,[],[[lookup[i] for i in p.vertices] for p in chosen]);tmp.update()
 ob=bpy.data.objects.new('pants yoke reduction',tmp);scene.collection.objects.link(ob)
 for n in ['Hips','Thigh.L','Thigh.R']:ob.vertex_groups.new(name=n)
 for i,w in enumerate(pweights):
  for n,v in w.items():
   if v:ob.vertex_groups[n].add([i],v,'REPLACE')
 bpy.ops.object.select_all(action='DESELECT');ob.select_set(True);bpy.context.view_layer.objects.active=ob
 dec=ob.modifiers.new('Reduce only hidden-detail pants yoke','DECIMATE');dec.ratio=.20;bpy.ops.object.modifier_apply(modifier=dec.name)
 start=len(verts)
 for v in ob.data.vertices:vert(v.co,{ob.vertex_groups[g.group].name:g.weight for g in v.groups})
 for p in ob.data.polygons:face(tuple(start+i for i in p.vertices),0)
 bpy.data.objects.remove(ob,do_unlink=True)
 for side in ['L','R']:
  thigh=arm.data.bones['Thigh.'+side];shin=arm.data.bones['Shin.'+side];points=[];radii=[];ww=[]
  # Extend the thigh shell inside the yoke so its irregular leg opening cannot expose a slit.
  for t,f,r in [(-.28,.12,.158),(-.14,.56,.150)]:
   points.append(thigh.head_local.lerp(thigh.tail_local,t));radii.append(r);ww.append({'Hips':1-f,'Thigh.'+side:f})
  for j in range(25):
   t=j/24*2
   p=thigh.head_local.lerp(thigh.tail_local,t) if t<=1 else shin.head_local.lerp(shin.tail_local,(t-1)*.84)
   f=max(0,min(1,(t-.76)/.48));w={'Thigh.'+side:1-f,'Shin.'+side:f}
   points.append(p);radii.append(.143-.078*t/2);ww.append(w)
  tube_path(points,radii,ww,0,32,True)
  tube_path(points[-2:],[r+.003 for r in radii[-2:]],ww[-2:],0,32)
def front_strip(a0,a1,t0,t1,mat=1,offset=.008):
 start=len(verts);R=16;C=6
 for j in range(R+1):
  t=t0+(t1-t0)*j/R
  for i in range(C+1):
   a=a0+(a1-a0)*i/C;p=torso(a,t)+Vector((math.sin(a),-math.cos(a),0))*offset;vert(p,torso_weight(t))
 for j in range(R):
  for i in range(C):
   a=start+j*(C+1)+i;face((a,a+1,a+C+2,a+C+1),mat)
def hoodie_details():
 # Folded hood sits low, between the bubble tails and inside the long-hair curtain.
 # It is a cloth fold, with a darker facing on its opening; no hair reshaping/physics.
 start=len(verts);S=48
 levels=[(1.335,.15,.034),(1.31,.15,.037),(1.27,.145,.038),(1.22,.132,.035),(1.17,.094,.027),(1.125,.018,.009)]
 for z,rx,ry in levels:
  cy=radius(math.pi,z)+.029
  for i in range(S):
   a=2*math.pi*i/S;vert((rx*math.cos(a),cy+ry*math.sin(a),z),{'Head':1})
 for j in range(len(levels)-1):
  for i in range(S):face((start+j*S+i,start+j*S+(i+1)%S,start+(j+1)*S+(i+1)%S,start+(j+1)*S+i),0)
 center=vert((0,radius(math.pi,1.32)+.029,1.32),{'Head':1})
 for i in range(S):face((center,start+i,start+(i+1)%S),2)
 ring=[Vector((.15*math.cos(2*math.pi*i/S),radius(math.pi,1.335)+.029+.034*math.sin(2*math.pi*i/S),1.335)) for i in range(S+1)]
 # The opening is a folded fabric facing, not an extra freestanding cord loop.
 front_strip(-.34,.34,.37,.65,2,.012)
 for sign in [-1,1]:
  points=[]
  for j in range(9):
   a=sign*.11;t=.94-j/8*.27;points.append(torso(a,t)+Vector((0,-.015,0)))
  tube_path(points,[.0065]*len(points),[{'Head':1}]*len(points),1,10)
  ellipsoid(points[-1],(.009,.009,.012),{'Head':1},1,12,8)
