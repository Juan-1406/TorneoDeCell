"""Static resource/geometry checks. Does not claim to run Unity physics or Play Mode."""
from pathlib import Path
from zipfile import ZipFile
import hashlib,json,re,subprocess,sys,collections
from PIL import Image

ROOT=Path(__file__).resolve().parents[1]
BASE=ROOT/'Assets/_Project/Jefes/Diddy'
F3=BASE/'Fase3'

def validate():
    data=json.loads((F3/'Recursos.json').read_text(encoding='utf-8'));sheets=data['sheets']
    assert len(sheets)==58 and sum(h['count'] for h in sheets)==332
    assert len(data['originals'])==69
    for original in data['originals']:
        p=F3/'Originales'/original['source']
        assert hashlib.sha256(p.read_bytes()).hexdigest()==original['sha256'],p
    replacement=data['robotReplacement']['originals']
    assert len(replacement)==17
    for original in replacement:
        p=F3/'RobotNuevo/Originales'/original['source']
        assert hashlib.sha256(p.read_bytes()).hexdigest()==original['sha256'],p
    prefab=(BASE/'Prefabs/DiddyGonzalez.prefab').read_text(encoding='utf-8')
    controller=(BASE/'Animaciones/Diddy.controller').read_text(encoding='utf-8')
    for text in (prefab,controller):
        ids=re.findall(r'^--- !u!\d+ &(-?\d+)',text,re.M);assert len(ids)==len(set(ids))
    assert prefab.count('  recursosFase3:')==1
    assert prefab.count('m_EditorClassIdentifier: Assembly-CSharp::AmbientacionEscenario')==1
    for doc in re.split(r'^--- !u!',prefab,flags=re.M):
        keys=re.findall(r'^  ([A-Za-z]\w*):',doc,re.M)
        assert len(keys)==len(set(keys)),[k for k,n in collections.Counter(keys).items() if n>1]
    boss=prefab.split('--- !u!114 &8119884975832912856')[1].split('--- !u!')[0]
    assert not re.search(r'^  cuadros:',boss,re.M)
    for field,count in [('hojasFase2',18),('recursosFase3',58)]:
        m=re.search(r'^  '+field+r':\n(.*?)(?=^  [A-Za-z]\w*:|\Z)',boss,re.M|re.S)
        names=re.findall(r'^  - nombre: (.*)',m[1],re.M)
        assert len(names)==count and len(names)==len(set(names))
    frame_count=0;empty_frames=[];left=0;right=0;top=0
    for h in sheets:
        p=F3/h['path'];im=Image.open(p)
        assert im.mode=='RGBA' and im.size==(h['cellWidth']*h['columns'],h['cellHeight']*h['rows'])
        meta=Path(str(p)+'.meta').read_text(encoding='utf-8');guid=re.search(r'^guid: (\w+)',meta,re.M)[1]
        assert meta.count('    - serializedVersion: 2')==h['count']
        assert '  spritePixelsToUnits: 120' in meta
        for i in range(h['count']):
            ref='{fileID: '+str(21300000+i)+', guid: '+guid+', type: 3}'
            assert ref in prefab and 'internalID: '+str(21300000+i) in meta
            x=i%h['columns']*h['cellWidth'];y=i//h['columns']*h['cellHeight']
            bb=im.crop((x,y,x+h['cellWidth'],y+h['cellHeight'])).getbbox()
            if bb is None:
                assert h['name']=='Cenizas' and i==5
                empty_frames.append((h['name'],i))
            if h['actor']:
                left=min(left,(bb[0]-h['cellWidth']/2)*2.5/120)
                right=max(right,(bb[2]-h['cellWidth']/2)*2.5/120)
                top=max(top,(h['cellHeight']-20-bb[1])*2.5/120)
            frame_count+=1
        if h['actor']:
            clip=(F3/'Robot/Animaciones'/('Fase3'+h['name']+'.anim')).read_text(encoding='utf-8')
            assert clip.count('      value: {fileID:')==h['count']+1
            assert 'm_PositionCurves: []' in clip and 'm_ScaleCurves: []' in clip
            assert 'm_LoopTime: '+str(int(h['name'] in ('Idle','Averiado','Critico'))) in clip
            assert 'm_Name: Fase3'+h['name'] in controller
            assert len(h['lenses'])==h['count'] and len(h['hands'])==h['count']
            assert all(len(h[key])==h['count'] for key in ('launchers','slots','cabins'))
            assert h['path'].startswith('RobotNuevo/')
            assert '  maxTextureSize: 4096' in meta and '    textureCompression: 0' in meta
    assert len(list((F3/'Robot/Animaciones').glob('*.anim')))==19
    # Default 16:9 camera framing; opaque pixels, rather than padded sprite rectangles.
    assert -7.8+left>=-7.5*16/9 and -7.8+right<=7.5*16/9
    assert top<12.5
    scene=(ROOT/'Assets/_Project/Escenas/Level3_Diddy.unity').read_text(encoding='utf-8')
    movement=scene.split('m_EditorClassIdentifier: Assembly-CSharp::PlayerMovement')[1]
    jump=float(re.search(r'  fuerzaSalto: ([\d.]+)',movement)[1]); air=float(re.search(r'  multiplicadorSaltoAereo: ([\d.]+)',movement)[1])
    rb=next(d for d in scene.split('--- !u!') if 'Rigidbody2D:' in d and 'm_GameObject: {fileID: 792347644}' in d)
    gravity_scale=float(re.search(r'm_GravityScale: ([\d.]+)',rb)[1])
    physics=(ROOT/'ProjectSettings/Physics2DSettings.asset').read_text(encoding='utf-8')
    gravity=abs(float(re.search(r'm_Gravity: \{x: [^,]+, y: (-?[\d.]+)',physics)[1]))*gravity_scale
    max_height=jump*jump/(2*gravity)+(jump*air)**2/(2*gravity)
    source=(F3/'Scripts/DiddyGonzalez.Fase3.cs').read_text(encoding='utf-8')
    platforms=[tuple(map(float,m)) for m in re.findall(r'Plataforma3\((-?[\d.]+)f,([\d.]+)f,([\d.]+)f\)',source)]
    assert len(platforms)==2
    levels=sorted(p[1] for p in platforms);steps=[levels[0]]+[levels[i]-levels[i-1] for i in range(1,len(levels))]
    assert max(steps)<max_height
    # Re-running the asset installer must preserve the exact serialized result.
    before=[hashlib.sha256(p.read_bytes()).hexdigest() for p in (BASE/'Prefabs/DiddyGonzalez.prefab',BASE/'Animaciones/Diddy.controller')]
    subprocess.run([sys.executable,str(ROOT/'Tools/integrar_diddy_fase3.py')],cwd=ROOT,check=True)
    after=[hashlib.sha256(p.read_bytes()).hexdigest() for p in (BASE/'Prefabs/DiddyGonzalez.prefab',BASE/'Animaciones/Diddy.controller')]
    assert before==after
    result={'originals':69,'replacement_originals':17,'atlases':len(sheets),'frames':frame_count,'intentional_blank':empty_frames,'robot_clips':19,
            'opaque_extents_relative_base':[left,right,top],'double_jump_height':max_height,'platform_steps':steps,
            'rgba_texture_mb':sum(h['columns']*h['cellWidth']*h['rows']*h['cellHeight']*4 for h in sheets)/1024**2,
            'unity_play_mode':'not exercised by this validator'}
    print(json.dumps(result,indent=2));return result

if __name__=='__main__':validate()
