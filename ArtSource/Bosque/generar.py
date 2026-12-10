"""Regenera FBX, texturas periódicas y materiales del bosque costero desde la raíz del proyecto con Blender -b -P."""
import bpy
import math
import random
import re
import struct
import uuid
import zlib
import json
from pathlib import Path
import numpy as np
from mathutils import Vector

ROOT = Path.cwd()
ENV = ROOT / "Assets/_Game/Art/Environment"
OUT = ROOT / "Assets/_Game/Art/Bosque"
MESH = OUT / "Modelos"
TEX = OUT / "Texturas"
MAT = OUT / "Materiales"
TAU = 2 * math.pi
for folder in (MESH, TEX, MAT):
    folder.mkdir(parents=True, exist_ok=True)

def guid(path):
    return uuid.uuid5(uuid.NAMESPACE_URL, "FaroALaDeriva/" + path.relative_to(ROOT).as_posix()).hex

def meta(path, template, edits=()):
    text = Path(str(template) + ".meta").read_text()
    text = re.sub(r"^guid: \w+", "guid: " + guid(path), text, count=1, flags=re.M)
    for a,b in edits:
        text = text.replace(a,b)
    Path(str(path)+".meta").write_text(text,encoding="utf-8")

for folder in (OUT, MESH, TEX, MAT):
    meta(folder, ENV)

bpy.ops.wm.read_factory_settings(use_empty=True)
bpy.ops.import_scene.fbx(filepath=str(ENV/"HelechoCostero.fbx"))
ref = next(o for o in bpy.context.scene.objects if o.type=="MESH")
ref.data.calc_loop_triangles()
ref_tris=len(ref.data.loop_triangles)
ref_dims=list(ref.dimensions)
# La textura contiene espacio vacío entre islas UV. Muestrear las caras realmente utilizadas.
im=bpy.data.images.load(str(ENV/"HelechoColor.png"))
pix=np.empty(len(im.pixels),np.float32)
im.pixels.foreach_get(pix)
pix=pix.reshape(im.size[1],im.size[0],4)
uv=ref.data.uv_layers.active.data
samples=[]
for tri in ref.data.loop_triangles:
    u,v=sum((uv[i].uv for i in tri.loops),Vector((0,0)))/3
    samples.append(pix[int(v%1*im.size[1]),int(u%1*im.size[0]),:3])
samples=np.array(samples)
samples=np.where(samples<=.0031308,12.92*samples,1.055*samples**(1/2.4)-.055)
greens=samples[(samples[:,1]>samples[:,0]*1.04)&(samples[:,1]>samples[:,2]*1.08)]
green=np.clip(np.median(greens,axis=0)*255,15,240)
gold=np.clip(np.percentile(samples,92,axis=0)*255,25,240)
def rgb(v):return np.array(v,dtype=float)
ink=rgb((35,36,40))
bark=gold*rgb((.85,.55,.38))
stone=green.mean()*rgb((.94,1.03,1.06))
bpy.data.objects.remove(ref,do_unlink=True)
materials={}
assets=[]
def png(path,values):
    values=np.ascontiguousarray(np.clip(values,0,255).astype('uint8'))
    gray=values.ndim==2
    def chunk(tag,body):
        return struct.pack(">I",len(body))+tag+body+struct.pack(">I",zlib.crc32(tag+body)&0xffffffff)
    rows=b"".join(b"\0"+row.tobytes() for row in values)
    path.write_bytes(b"\x89PNG\r\n\x1a\n"+chunk(b"IHDR",struct.pack(">IIBBBBB",1024,1024,8,0 if gray else 2,0,0,0))+chunk(b"IDAT",zlib.compress(rows,6))+chunk(b"IEND",b""))

def surface(name,base,kind,index):
    rng=np.random.default_rng(109+index)
    y,x=np.mgrid[:1024,:1024].astype(np.float32)/1024
    # Ruido periódico interpolado en toro. La normal usa también derivadas periódicas.
    def noise(nx,ny):
        grid=rng.random((ny,nx)).astype(np.float32)
        a,b=x*nx,y*ny
        i,j=a.astype(int),b.astype(int)
        u,v=a-i,b-j
        u=u*u*(3-2*u);v=v*v*(3-2*v)
        return ((1-u)*grid[j,i]+u*grid[j,(i+1)%nx])*(1-v)+((1-u)*grid[(j+1)%ny,i]+u*grid[(j+1)%ny,(i+1)%nx])*v
    broad=noise(6,6)
    grain=noise(44,44)
    h=.62*broad+.38*grain
    if kind=="corteza": h=.45*noise(28,3)+.55*(.5+.5*np.cos(TAU*(12*x+1.2*noise(4,4))))**4
    if kind=="piedra": h=.6*broad+.25*noise(18,16)+.15*(1-np.abs(2*grain-1))
    if kind=="barro": h=.68*broad+.32*np.clip((broad-.40)*7,0,1)
    if kind=="musgo": h=.38*broad+.42*noise(28,28)+.2*noise(85,85)
    if kind in ("cesped","hojas","fronda"):
        # Trazos foliares ahusados, con nervio central y orientación variable por tesela.
        cells={"cesped":38,"hojas":10,"fronda":5}[kind]
        ix=(x*cells).astype(int);iy=(y*cells).astype(int)
        angle=rng.uniform(-.85,.85,(cells,cells))[iy,ix]
        dx=x*cells-ix-.5;dy=y*cells-iy-.5
        a=dx*np.cos(angle)+dy*np.sin(angle);b=-dx*np.sin(angle)+dy*np.cos(angle)
        w={"cesped":.08,"hojas":.23,"fronda":.30}[kind]
        shape=np.clip((1-(a/w)**2-(b/.45)**2)*7,0,1)
        h=.5*h+shape*(.33+.15*(a>0))
    normalx=(np.roll(h,1,axis=1)-np.roll(h,-1,axis=1))*2.1
    normaly=(np.roll(h,-1,axis=0)-np.roll(h,1,axis=0))*2.1
    normal=np.stack((normalx,normaly,np.ones_like(h)),axis=2)
    normal/=np.linalg.norm(normal,axis=2,keepdims=True)
    maps={"Color":base[None,None,:]*(.70+.59*h[:,:,None]),"Normal":(normal*.5+.5)*255,
          "Rugosidad":( (.46 if kind=="barro" else .74)+.19*h)*255,"AO":( .84+.16*h)*255}
    textures={}
    for suffix,pixels in maps.items():
        path=TEX/(name+"_"+suffix+".png")
        png(path,pixels)
        edits=[] if suffix=="Color" else [("sRGBTexture: 1","sRGBTexture: 0")]
        if suffix=="Normal":edits.append(("textureType: 0","textureType: 1"))
        meta(path,ENV/"HelechoColor.png",edits)
        textures[suffix]=bpy.data.images.load(str(path))
        if suffix!="Color":textures[suffix].colorspace_settings.name="Non-Color"
    mat=bpy.data.materials.new(name);mat.use_nodes=True
    tree=mat.node_tree;shader=tree.nodes.get("Principled BSDF")
    for key,socket in (("Color","Base Color"),("Rugosidad","Roughness"),("Normal","Normal")):
        node=tree.nodes.new("ShaderNodeTexImage");node.image=textures[key]
        output=node.outputs["Color"]
        if key=="Normal":
            n=tree.nodes.new("ShaderNodeNormalMap");tree.links.new(output,n.inputs["Color"]);output=n.outputs["Normal"]
        tree.links.new(output,shader.inputs[socket])
    materials[name]=mat
    out=MAT/(name+".mat")
    text=(ENV/"HelechoTinta.mat").read_text().replace("m_Name: HelechoTinta","m_Name: "+name).replace("9af2bc61bd23ef34192772ce4f52835d",guid(TEX/(name+"_Color.png"))).replace("_Wind: 0.055","_Wind: "+("0.026" if kind in ("fronda","cesped") else "0"))
    out.write_text(text,encoding="utf-8");meta(out,ENV/"HelechoTinta.mat")

specs=[("Tierra",bark*.84,"tierra"),("Barro",bark*.65,"barro"),("Cesped",green*.93,"cesped"),("Musgo",green*rgb((1.25,.92,.68)),"musgo"),("Hojarasca",bark*1.22,"hojas"),("Corteza",bark,"corteza"),("Piedra",stone,"piedra"),("Fronda",green*1.13,"fronda"),("Brote",gold*rgb((1.22,1.12,.68)),"fronda")]
for i,(name,base,kind) in enumerate(specs):
    for j in range(2):
        surface(name+("A" if j==0 else "B"),base*(1 if j==0 else .89),kind,i*2+j)

class Model:
    def __init__(self,seed):
        self.r=random.Random(seed);self.vertices=[];self.faces=[];self.uv=[];self.slots=[];self.indices=[]
    def skin(self,rings,material):
        if material not in self.slots:self.slots.append(material)
        slot=self.slots.index(material);n=len(rings[0]);m=len(rings)
        start=len(self.vertices);self.vertices.extend(p for ring in rings for p in ring)
        def face(ids,coords):self.faces.append(ids);self.uv.append(coords);self.indices.append(slot)
        for j in range(m-1):
            for k in range(n):
                a=start+j*n+k;b=start+j*n+(k+1)%n
                face((a,b,b+n,a+n),((k/n,j/(m-1)),((k+1)/n,j/(m-1)),((k+1)/n,(j+1)/(m-1)),(k/n,(j+1)/(m-1))))
        for j in (0,m-1):
            order=list(range(n)) if j else list(reversed(range(n)))
            face([start+j*n+k for k in order],[(.5+.48*math.cos(TAU*k/n),.5+.48*math.sin(TAU*k/n)) for k in order])
    def tube(self,points,radii,mat,sides=9,flat=1):
        pts=list(map(Vector,points));rings=[]
        direction=(pts[-1]-pts[0]).normalized()
        axis=Vector((0,1,0)) if abs(direction.y)<.85 else Vector((1,0,0))
        for j,p in enumerate(pts):
            t=(pts[min(len(pts)-1,j+1)]-pts[max(0,j-1)]).normalized()
            a=t.cross(axis).normalized();b=t.cross(a)
            rings.append([p+radii[j]*(a*math.cos(TAU*k/sides)+b*math.sin(TAU*k/sides)*flat) for k in range(sides)])
        self.skin(rings,mat)
    def blob(self,c,scale,mat,phase=0):
        rings=[]
        for j in range(9):
            lat=-math.pi*.49+math.pi*.98*j/8
            ring=[]
            for k in range(14):
                a=TAU*k/14;rad=math.cos(lat)*(1+.093*math.cos(3*a+phase+lat)+.055*math.sin(5*a-2*lat))
                ring.append(Vector(c)+Vector((scale[0]*rad*math.cos(a),scale[1]*rad*math.sin(a),scale[2]*math.sin(lat))))
            rings.append(ring)
        self.skin(rings,mat)
    def leaf(self,c,angle,length,width,mat):
        v=Vector((math.cos(angle),math.sin(angle),0));side=Vector((-v.y,v.x,0))
        rings=[]
        for j in range(9):
            t=j/8;mid=Vector(c)+length*(v*t+Vector((0,0,.85*t-.72*t*t+.18*math.sin(t*math.pi))))
            w=width*(.035+.965*math.sin(math.pi*t)**.75)
            rings.append([mid+side*(w*math.cos(TAU*k/6))+Vector((0,0,w*.29*math.sin(TAU*k/6))) for k in range(6)])
        self.skin(rings,mat)
    def export(self,name):
        floor=min(p.z for p in self.vertices)
        verts=[(p.x,p.y,p.z-floor) for p in self.vertices]
        mesh=bpy.data.meshes.new(name);mesh.from_pydata(verts,[],self.faces);mesh.update()
        obj=bpy.data.objects.new(name,mesh);bpy.context.collection.objects.link(obj)
        for slot in self.slots:mesh.materials.append(materials[slot])
        layer=mesh.uv_layers.new(name="UV0")
        for poly,coords,idx in zip(mesh.polygons,self.uv,self.indices):
            poly.material_index=idx;poly.use_smooth=True
            for i,uvp in zip(poly.loop_indices,coords):layer.data[i].uv=uvp
        # Normalizar la orientación de las envolventes cerradas, incluidas las hojas.
        import bmesh
        bm=bmesh.new();bm.from_mesh(mesh);bmesh.ops.recalc_face_normals(bm,faces=list(bm.faces));bm.to_mesh(mesh);bm.free()
        mesh.calc_loop_triangles()
        assert len(mesh.uv_layers.active.data)==len(mesh.loops)
        assert all(t.area>1e-12 for t in mesh.loop_triangles),name
        assets.append(dict(modelo=name,triangulos=len(mesh.loop_triangles),altura_m=round(max(p[2] for p in verts),3),materiales=self.slots))
        bpy.ops.object.select_all(action="DESELECT");obj.select_set(True);bpy.context.view_layer.objects.active=obj
        path=MESH/(name+".fbx")
        bpy.ops.export_scene.fbx(filepath=str(path),use_selection=True,object_types={"MESH"},axis_forward="-Z",axis_up="Y",add_leaf_bones=False,bake_anim=False,path_mode="RELATIVE",use_triangles=True)
        bindings="externalObjects:\n"+"".join("  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: "+slot+"\n    second: {fileID: 2100000, guid: "+guid(MAT/(slot+".mat"))+", type: 2}\n" for slot in self.slots)
        meta(path,ENV/"HelechoCostero.fbx",[("externalObjects: {}",bindings.rstrip())])
        bpy.data.objects.remove(obj,do_unlink=True);bpy.data.meshes.remove(mesh)

def grow(family,variant):
    m=Model(5100+families.index(family)*31+variant);r=m.r
    pick=lambda n:n+("A" if r.random()<.6 else "B")
    wood=pick("Corteza");stone=pick("Piedra")
    def tuft(c,L,count,grass=False):
        for j in range(count):
            m.leaf(c,TAU*j/count+r.uniform(-.22,.22),L*r.uniform(.6,1.19),L*(.045 if grass else .17),pick("Cesped" if grass else "Fronda"))
    if family.startswith("Arbol"):
        H={"ArbolGrande":8.4,"ArbolMediano":5.1,"ArbolJoven":2.65}[family]*(.89+.1*variant)
        lean=H*(-.18,.06,.22)[variant]
        def spine(t):return Vector((lean*t*t+.045*H*math.sin(3*t),.045*H*math.sin(4*t),H*t))
        m.tube([spine(i/6) for i in range(7)],[H*v for v in (.082,.060,.052,.045,.035,.022,.008)],wood,12)
        for i in range(6):
            a=i*TAU/6+r.random()*.45;v=Vector((math.cos(a),math.sin(a),0))
            m.tube([v*.02+Vector((0,0,H*.14)),v*H*.08+Vector((0,0,H*.065)),v*H*.15+Vector((0,0,H*.034)),v*H*.23],[H*.046,H*.038,H*.023,H*.006],wood)
        for j in range(7+variant):
            t=(.32,.53,.44)[variant]+(.56,.38,.44)[variant]*j/(6+variant);a=j*2.40+r.uniform(-.48,.48);v=Vector((math.cos(a),math.sin(a),0));p=spine(t)
            span=H*(.22,.46,.37)[variant]*(1-.45*t)*(1+.18*math.cos(a));tip=p+v*span+Vector((0,0,H*.14))
            m.tube([p,p+v*.35*span+Vector((0,0,H*.035)),tip],[H*.036,H*.027,H*.011],wood)
            m.blob(tip,(H*(.16,.24,.21)[variant],H*(.15,.22,.17)[variant],H*(.19,.10,.15)[variant]),pick("Fronda"),a)
            tuft(tip+v*H*.11,H*.17,4)
        m.blob(spine(.99),(H*.18,H*.17,H*.13),pick("Fronda"),2)
    elif family.startswith("Roca"):
        L={"RocaGrande":2.7,"RocaMediana":1.45,"RocaPequena":.56,"RocaMusgosa":1.8}[family]*(.85+.14*variant)
        m.blob((0,0,L*.33),(L*(.64,.43,.53)[variant],L*(.30,.46,.40)[variant],L*(.21,.41,.30)[variant]),stone,r.random()*5)
        if variant==2:m.blob((.28*L,.12*L,.18*L),(.39*L,.32*L,.21*L),stone)
        if family=="RocaMusgosa":
            for j in range(7):
                a=TAU*j/7;m.blob((.25*L*math.cos(a),.15*L*math.sin(a),(.33+(.21,.41,.30)[variant]*.77)*L),(.21*L,.16*L,.10*L),pick("Musgo"),a)
            tuft((0,0,(.33+(.21,.41,.30)[variant]) * L),.31*L,8)
    elif family in ("Arbusto","Cesped","PlantaSilvestre","BroteEnrollado"):
        L=(.68+.12*variant)*(.56 if family=="Cesped" else 1)
        tuft((0,0,.02),L,10+variant*2,family=="Cesped")
        if family=="Arbusto":
            for j in range(4):
                a=TAU*j/4;pt=(.24*math.cos(a),.24*math.sin(a),.18);m.blob(pt,(.30,.23,.18),pick("Fronda"),a);tuft(pt,L*.55,4)
        if family in ("PlantaSilvestre","BroteEnrollado"):
            for j in range(3):
                a=j*2.4;v=Vector((math.cos(a),math.sin(a),0));p=v*.13;h=L*(.7+j*.18)
                if family=="BroteEnrollado":
                    pts=[p,p+v*.12+Vector((0,0,h*.45))];rad=.14*L
                    for k in range(17):
                        t=k/16;angle=math.pi-TAU*1.13*t;rr=rad*(1-.78*t);pts.append(p+v*(.12+rad+rr*math.cos(angle))+Vector((0,0,h+rr*math.sin(angle))))
                    m.tube(pts,[L*(.035-.021*k/(len(pts)-1)) for k in range(len(pts))],pick("Fronda"),7)
                else:
                    tip=p+v*.18+Vector((0,0,h));m.tube([p,tip*.55,tip],[.021,.018,.014],pick("Fronda"))
                    for k in range(5):m.leaf(tip,k*TAU/5,.13,.062,pick("Brote"))
    elif family=="Tocon":
        H=.55+.18*variant;m.tube([(0,0,0),(.03,0,H*.22),((variant-1)*.14,.03,H)],[H*(.87,.63,.57)[variant],H*.54,H*(.53,.45,.34)[variant]],wood,14)
        if variant: m.tube([(0,0,H*.42),(.32*H,0,H*.62),(.61*H,.15*H,H*(.78+.14*variant))],[H*.20,H*.16,H*.12],wood,9)
        for j in range(4+variant):
            a=j*TAU/5;v=Vector((math.cos(a),math.sin(a),0));m.tube([Vector((0,0,H*.27)),v*H*.55+Vector((0,0,.10)),v*H*.94],[.13,.10,.025],wood)
    else:
        L=(2.5 if family=="TroncoCaido" else 1.15)*(1+.15*variant);rad=L*(.12 if family=="TroncoCaido" else .034)
        pts=[Vector(((j/5-.5)*L,(.04,.18,-.22)[variant]*L*math.sin(j*(.5+.18*variant)),rad*(1+(.06,.32,.13)[variant]*j))) for j in range(6)]
        m.tube(pts,[rad*(1-.12*j) for j in range(6)],wood,12)
        for j in range(1,3+variant):
            p=pts[j];v=Vector((r.uniform(-.09,.25)*L,(-1)**j*(.15+.065*variant)*L,r.uniform(.05,.24)*L));m.tube([p,p+v*.6,p+v],[rad*.50,rad*.32,rad*.07],wood)
    m.export(family+"_"+str(variant+1).zfill(2))

families=["ArbolGrande","ArbolMediano","ArbolJoven","RocaGrande","RocaMediana","RocaPequena","RocaMusgosa","Arbusto","Cesped","PlantaSilvestre","BroteEnrollado","TroncoCaido","RamaSeca","Tocon"]
for family in families:
    for variant in range(3):grow(family,variant)
catalog={"referencia":"HelechoCostero.fbx","triangulos_referencia":ref_tris,"dimensiones_referencia_blender":ref_dims,"verde_muestreado_srgb":green.tolist(),"modelos":assets}
(ROOT/"ArtSource/Bosque/catalogo.json").write_text(json.dumps(catalog,indent=2,ensure_ascii=False),encoding="utf8")
print("BOSQUE_OK",len(assets),len(materials),green)
