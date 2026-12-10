"""Prepara los materiales URP Lit opcionales y el paquete importable. Ejecutar con Python y Pillow."""
from pathlib import Path
from PIL import Image, ImageOps
import json,re,uuid,tarfile,io
root=Path.cwd();out=root/"Assets/_Game/Art/Bosque"; env=root/"Assets/_Game/Art/Environment"
def guid(p):return uuid.uuid5(uuid.NAMESPACE_URL,"FaroALaDeriva/"+p.relative_to(root).as_posix()).hex
def write_meta(p,template):
    s=Path(str(template)+".meta").read_text()
    Path(str(p)+".meta").write_text(re.sub(r"^guid: \w+","guid: "+guid(p),s,count=1,flags=re.M))
def material_ref(name):return guid(out/"Materiales"/(name+".mat"))
catalog=json.loads((root/"ArtSource/Bosque/catalogo.json").read_text())
for model in catalog["modelos"]:
    path=out/"Modelos"/(model["modelo"]+".fbx.meta")
    s=path.read_text()
    bindings="externalObjects:\n"+"".join("  - first:\n      type: UnityEngine:Material\n      assembly: UnityEngine.CoreModule\n      name: "+slot+"\n    second: {fileID: 2100000, guid: "+material_ref(slot)+", type: 2}\n" for slot in model["materiales"])
    if "externalObjects: {}" in s:path.write_text(s.replace("externalObjects: {}",bindings.rstrip()))
pbr=out/"Materiales/PBR";pbr.mkdir(exist_ok=True);write_meta(pbr,env)
for src in (out/"Materiales").glob("*.mat"):
    name=src.stem
    rough=out/"Texturas"/(name+"_Rugosidad.png")
    packed=out/"Texturas"/(name+"_MetalSmooth.png")
    im=Image.new("RGBA",(1024,1024),(0,0,0,255));im.putalpha(ImageOps.invert(Image.open(rough).convert("L")));im.save(packed)
    write_meta(packed,rough)
    tex=""
    for slot,key in (("_BaseMap","Color"),("_BumpMap","Normal"),("_OcclusionMap","AO"),("_MetallicGlossMap","MetalSmooth")):
        pid=guid(out/"Texturas"/(name+"_"+key+".png"))
        tex+=f"    - {slot}:\n        m_Texture: {{fileID: 2800000, guid: {pid}, type: 3}}\n        m_Scale: {{x: 1, y: 1}}\n        m_Offset: {{x: 0, y: 0}}\n"
    s=src.read_text().replace('058d880b3f0942eea318fd7f1bbe8191','933532a4fcc9baf4fa0491de14d08ed7').replace('m_ValidKeywords: []','m_ValidKeywords:\n  - _NORMALMAP\n  - _OCCLUSIONMAP\n  - _METALLICSPECGLOSSMAP')
    s=re.sub(r'(?s)(    m_TexEnvs:\n).*?(    m_Ints:) ',lambda m:m[1]+tex+m[2]+' ',s)
    s=s.replace('    - _CapstanFace: 0','    - _Smoothness: 1\n    - _BumpScale: 0.65\n    - _OcclusionStrength: 0.7\n    - _Metallic: 0\n    - _WorkflowMode: 1')
    p=pbr/(name+"_PBR.mat");p.write_text(s.replace("m_Name: "+name,"m_Name: "+p.stem));write_meta(p,src)
for f in (out/"Texturas").glob("*.png"):
    with Image.open(f) as im: assert im.size==(1024,1024);im.verify()
def add(tar,key,data):
    ti=tarfile.TarInfo(key);ti.size=len(data);tar.addfile(ti,io.BytesIO(data))
dest=root/"ArtSource/Bosque/BosqueCostero.unitypackage"
with tarfile.open(dest,"w:gz",compresslevel=5) as tar:
    for p in [out,*sorted(out.rglob("*")),env/"TintaEntorno.shader"]:
        if p.suffix==".meta":continue
        meta=Path(str(p)+".meta").read_bytes()
        g=re.search(rb"(?m)^guid: (\w+)",meta)[1].decode()
        add(tar,g+"/pathname",p.relative_to(root).as_posix().encode())
        add(tar,g+"/asset.meta",meta)
        if p.is_file():add(tar,g+"/asset",p.read_bytes())
print("Paquete",dest.stat().st_size)
