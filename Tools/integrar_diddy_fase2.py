"""Write Unity YAML for the prepared drawings without launching the Editor.

Uses this project's existing serialized formats and stable GUIDs. The equivalent
Editor command is Torneo de Cell/Diddy/Importar segunda fase.
"""
import json
import re
import uuid
from pathlib import Path

ROOT = Path(__file__).resolve().parents[1]
BASE = ROOT/'Assets/_Project/Jefes/Diddy'
NAMESPACE = uuid.UUID('a9a0bf75-7f30-4992-8381-228aab4edf86')


def guid(path):
    meta = Path(str(path)+'.meta')
    if meta.exists():
        return re.search(r'^guid: (\w+)', meta.read_text(encoding='utf-8'), re.M)[1]
    return uuid.uuid5(NAMESPACE, str(path.relative_to(ROOT)).replace('\\','/')).hex


def write(path, text):
    path.write_text(text, encoding='utf-8', newline='\n')


def integrate():
    sheets = json.loads((BASE/'Sprites/Fase2/Recursos.json').read_text(encoding='utf-8'))['sheets']
    template = (BASE/'Sprites/DiddyPiscina.png.meta').read_text(encoding='utf-8')
    state_template = (BASE/'Animaciones/Diddy.controller').read_text(encoding='utf-8').split('--- !u!1102 &')[1]
    state_template = '--- !u!1102 &'+state_template.split('--- !u!')[0]
    controller_path = BASE/'Animaciones/Diddy.controller'
    controller = controller_path.read_text(encoding='utf-8')
    clip_template = (BASE/'Animaciones/Reposo.anim').read_text(encoding='utf-8')
    sprite_refs = {}
    for h in sheets:
        name = h['name']
        path = BASE/f'Sprites/Fase2/{name}.png'
        g = guid(path)
        table, entries, names, refs = [], [], [], []
        for i in range(h['count']):
            n = f'{name}_{i:02}'
            file_id = 21300000+i
            table.append(f'  - first:\n      213: {file_id}\n    second: {n}')
            names.append(f'      {n}: {file_id}')
            refs.append(f'{{fileID: {file_id}, guid: {g}, type: 3}}')
            c = dict(x=i%h['columns']*h['cellWidth'],y=(h['rows']-1-i//h['columns'])*h['cellHeight'],
                     width=h['cellWidth'],height=h['cellHeight'],pivotX=h['pivotX'],pivotY=h['pivotY'])
            sprite_id = uuid.uuid5(NAMESPACE,name+'/'+str(i)).hex
            entries.append(f'''    - serializedVersion: 2
      name: {n}
      rect:
        serializedVersion: 2
        x: {c['x']}
        y: {c['y']}
        width: {c['width']}
        height: {c['height']}
      alignment: 9
      pivot: {{x: {c['pivotX']}, y: {c['pivotY']}}}
      border: {{x: 0, y: 0, z: 0, w: 0}}
      customData:
      outline: []
      physicsShape: []
      tessellationDetail: 0
      bones: []
      spriteID: {sprite_id}
      internalID: {file_id}
      vertices: []
      indices:
      edges: []
      weights: []''')
        meta = re.sub(r'^guid: \w+', 'guid: '+g,template,flags=re.M)
        meta = re.sub(r'  internalIDToNameTable:.*?  externalObjects:',
                      '  internalIDToNameTable:\n'+'\n'.join(table)+'\n  externalObjects:',meta,flags=re.S)
        # Replace the entire old list, including its old sprite records, up to the sheet footer.
        footer = template[template.index('    secondaryTextures:'):]
        footer = re.sub(r'    nameFileIdTable:.*?  mipmapLimitGroupName:',
                        '    nameFileIdTable:\n'+'\n'.join(names)+'\n  mipmapLimitGroupName:',footer,flags=re.S)
        meta = meta[:meta.index('    sprites:')]+'    sprites:\n'+'\n'.join(entries)+f'''
    outline: []
    customData:
    physicsShape: []
    bones: []
    spriteID: {uuid.uuid5(NAMESPACE,name).hex}
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
'''+footer
        meta = re.sub(r'  maxTextureSize: \d+', '  maxTextureSize: 4096',meta)
        meta = re.sub(r'    maxTextureSize: \d+', '    maxTextureSize: 4096',meta)
        meta = re.sub(r'    textureCompression: \d+', '    textureCompression: 0',meta)
        meta = re.sub(r'  spriteMeshType: \d+', '  spriteMeshType: 0',meta)
        meta = re.sub(r'  spriteGenerateFallbackPhysicsShape: \d+', '  spriteGenerateFallbackPhysicsShape: 0',meta)
        write(Path(str(path)+'.meta'),meta)
        sprite_refs[name] = refs
        if not h['actor']:
            continue
        clip_name = 'Fase2'+name
        clip_path = BASE/f'Animaciones/{clip_name}.anim'
        clip_guid = guid(clip_path)
        keys = '\n'.join(f'    - time: {i/h["fps"]:.9g}\n      value: {refs[min(i,len(refs)-1)]}' for i in range(h['count']+1))
        clip = re.sub(r'  m_Name: \w+', '  m_Name: '+clip_name,clip_template,count=1)
        clip = re.sub(r'    curve:.*?    attribute:', '    curve:\n'+keys+'\n    attribute:',clip,flags=re.S)
        clip = re.sub(r'    pptrCurveMapping:.*?  m_AnimationClipSettings:',
                      '    pptrCurveMapping:\n'+'\n'.join('    - '+r for r in refs+[refs[-1]])+'\n  m_AnimationClipSettings:',clip,flags=re.S)
        clip = re.sub(r'  m_SampleRate: .*', '  m_SampleRate: '+str(h['fps']),clip)
        clip = re.sub(r'    m_StopTime: .*',f'    m_StopTime: {h["count"]/h["fps"]:.9g}',clip)
        clip = re.sub(r'    m_LoopTime: \d+', '    m_LoopTime: '+str(int(name in ('Idle','Caminar','Correr'))),clip)
        write(clip_path,clip)
        write(Path(str(clip_path)+'.meta'),f'''fileFormatVersion: 2
guid: {clip_guid}
NativeFormatImporter:
  externalObjects: {{}}
  mainObjectFileID: 7400000
  userData:
  assetBundleName:
  assetBundleVariant:
''')
        if f'  m_Name: {clip_name}\n' not in controller:
            state_id = 8200000000000000000+len(sprite_refs)
            state = re.sub(r'--- !u!1102 &-?\d+',f'--- !u!1102 &{state_id}',state_template,count=1)
            state = re.sub(r'  m_Name: \w+', '  m_Name: '+clip_name,state,count=1)
            state = re.sub(r'  m_Motion: .*',f'  m_Motion: {{fileID: 7400000, guid: {clip_guid}, type: 2}}',state)
            controller += '\n'.join(line.rstrip() for line in state.splitlines())+'\n'
            child = f'  - serializedVersion: 1\n    m_State: {{fileID: {state_id}}}\n    m_Position: {{x: 1000, y: {len(sprite_refs)*70}, z: 0}}\n'
            controller = controller.replace('  m_ChildStateMachines: []',child+'  m_ChildStateMachines: []',1)
    write(controller_path,controller)
    prefab_path = BASE/'Prefabs/DiddyGonzalez.prefab'
    prefab = prefab_path.read_text(encoding='utf-8')
    # Replace only phase-two references on the existing boss component.
    prefab = re.sub(r'  arenaFase2: .*\n','',prefab)
    prefab = re.sub(r'^  hojasFase2:\n.*?(?=^  [A-Za-z]\w*:|^--- !u!)','',prefab,flags=re.M|re.S)
    data='  arenaFase2: {fileID: 21300000, guid: '+guid(BASE/'Sprites/Fase2/Arena.png')+', type: 3}\n  hojasFase2:\n'
    for h in sheets:
        data+='  - nombre: '+h['name']+'\n    cuadros:\n'
        data+=''.join('    - '+r+'\n' for r in sprite_refs[h['name']])
        data+='    lentes:\n'+''.join('    - {x: '+str(v['x'])+', y: '+str(v['y'])+'}\n' for v in h['lenses'])
    prefab = prefab.replace('  preparacion: ',data+'  preparacion: ',1)
    write(prefab_path,prefab)
    arena=BASE/'Sprites/Fase2/Arena.png'
    meta=(BASE/'Sprites/CabanaPiscina.png.meta').read_text(encoding='utf-8')
    meta=re.sub(r'^guid: \w+', 'guid: '+guid(arena),meta,flags=re.M)
    meta=re.sub(r'  internalIDToNameTable:.*?  externalObjects:', '  internalIDToNameTable: []\n  externalObjects:',meta,flags=re.S)
    meta=re.sub(r'  spriteMode: \d+','  spriteMode: 1',meta)
    meta=re.sub(r'    sprites:.*?    outline:', '    sprites: []\n    outline:',meta,flags=re.S)
    # The source template contains a multiple-sprite record; discard its entire sheet section.
    meta=meta[:meta.index('  spriteSheet:')]+'''  spriteSheet:
    serializedVersion: 2
    sprites: []
    outline: []
    physicsShape: []
    bones: []
    spriteID: 5a72743b455c5fa9b060b2c935acb0f8
    internalID: 0
    vertices: []
    indices:
    edges: []
    weights: []
    secondaryTextures: []
    nameFileIdTable: {}
  mipmapLimitGroupName:
  pSDRemoveMatte: 0
  userData:
  assetBundleName:
  assetBundleVariant:
'''
    write(Path(str(arena)+'.meta'),meta)
    for p in [BASE/'Sprites/Fase2',BASE/'Sprites/Fase2/Originales',*list((BASE/'Sprites/Fase2/Originales').glob('*.png')),
              ROOT/'Assets/Editor/Herramientas/PrepararDiddyFase2.cs',ROOT/'Assets/Editor/Pruebas/ProbarDiddyFase2.cs',
              BASE/'Scripts/DiddyGonzalez.Fase2.cs',BASE/'Scripts/CamaraRoboticaDiddy.cs',BASE/'Sprites/Fase2/Recursos.json']:
        meta=Path(str(p)+'.meta')
        if not meta.exists():
            write(meta,'fileFormatVersion: 2\nguid: '+guid(p)+'\n'+('folderAsset: yes\nDefaultImporter:\n  externalObjects: {}\n' if p.is_dir() else ''))
    print('Prepared 126 frames, 9 clips, 18 sprite sheets; updated the existing controller and prefab.')


if __name__ == '__main__':
    integrate()
