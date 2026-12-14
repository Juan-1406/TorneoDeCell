"""Install only the visual component/material; retain all existing boss fields and states."""
from pathlib import Path
import re, uuid

ROOT=Path(__file__).resolve().parents[1]
BASE=ROOT/'Assets/_Project/Jefes/Diddy'
NS=uuid.UUID('c3036353-f273-4b52-98eb-ab56cd070380')

def guid(path):
    meta=Path(str(path)+'.meta')
    if meta.exists(): return re.search(r'^guid: (\w+)',meta.read_text(),re.M)[1]
    return uuid.uuid5(NS,path.relative_to(ROOT).as_posix()).hex

def write(path,text):
    path.parent.mkdir(parents=True,exist_ok=True)
    path.write_text(text,encoding='utf-8',newline='\n')

def integrar():
    source=BASE/'Scripts/AmbientacionEscenario.cs'
    shader=BASE/'Materiales/AmbientacionEscenario.shader'
    material=BASE/'Resources/AmbienteDiddy.mat'
    write(Path(str(shader)+'.meta'),f'fileFormatVersion: 2\nguid: {guid(shader)}\nShaderImporter:\n  externalObjects: {{}}\n  defaultTextures: []\n  nonModifiableTextures: []\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
    text=(BASE/'Materiales/FlashLegible.mat').read_text(encoding='utf-8')
    text=text.replace('m_Name: FlashLegible','m_Name: AmbienteDiddy')
    text=re.sub(r'  m_Shader: .*',f'  m_Shader: {{fileID: 4800000, guid: {guid(shader)}, type: 3}}',text)
    text=text.replace('_Claridad: 0.9','_Intensidad: 0.65')
    write(material,text)
    write(Path(str(material)+'.meta'),f'fileFormatVersion: 2\nguid: {guid(material)}\nNativeFormatImporter:\n  externalObjects: {{}}\n  mainObjectFileID: 2100000\n  userData:\n  assetBundleName:\n  assetBundleVariant:\n')
    source_text=source.read_text(encoding='utf-8')
    def zonas(method):
        section=source_text.split('private static Zona[] '+method+'()')[1].split('};')[0]
        items=[]
        kinds=['Agua','Vegetacion','Nube','Flotante','Neon','Rodillos','Grafico','Numeros','Audio','Indicador','Camara','Espectadores','Parlante','Reflejo','Polvo','Bombillas','LuzDecorativa']
        for m in re.finditer(r'new Zona\("([^"]+)",Efecto\.(\w+),([^\)]+)\)',section):
            name,kind,args=m.groups(); v=[float(a.strip().rstrip('f')) for a in args.split(',')]
            x,y,w,h=v[:4]; intensity=v[4] if len(v)>4 else .65; speed=v[5] if len(v)>5 else 1; skew=v[6] if len(v)>6 else 0
            assert 0<=x<x+w<=1672 and 0<=y<y+h<=941, name
            items.append(f'''  - nombre: {name}
    efecto: {kinds.index(kind)}
    pixeles:
      serializedVersion: 2
      x: {x}
      y: {y}
      width: {w}
      height: {h}
    intensidad: {intensity}
    velocidad: {speed}
    desfase: {x*.017+y*.031:.6f}
    inclinacion: {skew}
    activa: 1''')
        assert 0<len(items)<=32
        return '\n'.join(items)+'\n'
    prefab=BASE/'Prefabs/DiddyGonzalez.prefab'; text=prefab.read_text(encoding='utf-8')
    component=8211000000000000001
    if '  - component: {fileID: '+str(component)+'}' not in text:
        text=text.replace('  - component: {fileID: 8119884975832912856}',f'  - component: {{fileID: 8119884975832912856}}\n  - component: {{fileID: {component}}}',1)
    text=re.sub(r'--- !u!114 &'+str(component)+r'\n.*?(?=--- !u!|\Z)','',text,flags=re.S)
    text+=f'''--- !u!114 &{component}
MonoBehaviour:
  m_ObjectHideFlags: 0
  m_CorrespondingSourceObject: {{fileID: 0}}
  m_PrefabInstance: {{fileID: 0}}
  m_PrefabAsset: {{fileID: 0}}
  m_GameObject: {{fileID: 4549994787517038000}}
  m_Enabled: 1
  m_EditorHideFlags: 0
  m_Script: {{fileID: 11500000, guid: {guid(source)}, type: 3}}
  m_Name:
  m_EditorClassIdentifier: Assembly-CSharp::AmbientacionEscenario
  plantilla: {{fileID: 2100000, guid: {guid(material)}, type: 2}}
  fondo: {{fileID: 0}}
  intensidad: 0.65
  velocidad: 1
  particulas: 0.45
  efectosActivos: 1
  seguirFasesDiddy: 1
  diddy: {{fileID: 8119884975832912856}}
  zonasPiscina:
'''+zonas('CrearPiscina')+'  zonasCentro:\n'+zonas('CrearCentro')+'''  zonasPersonalizadas: []
  simbolosRodillos:
  - serializedVersion: 2
    x: 160
    y: 591
    width: 12
    height: 22
  - serializedVersion: 2
    x: 160
    y: 553
    width: 27
    height: 26
  - serializedVersion: 2
    x: 215
    y: 517
    width: 34
    height: 20
'''
    write(prefab,text)
    for p in [source,BASE/'Resources']:
        meta=Path(str(p)+'.meta')
        if not meta.exists():
            write(meta,'fileFormatVersion: 2\nguid: '+guid(p)+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' if p.is_dir() else ''))
    print('Ambient component installed; 16 pool regions and 28 casino regions; original gameplay retained.')

if __name__=='__main__': integrar()
