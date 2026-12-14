"""Prepare supplied phase-two artwork; originals are retained alongside atlases."""
from pathlib import Path
import json, hashlib, shutil
import numpy as np
from PIL import Image

ROOT = Path(__file__).resolve().parents[1]
DEST = ROOT/'Assets/_Project/Jefes/Diddy/Sprites/Fase2'
SHEETS = [('Idle',3,2),('Caminar',4,2),('Correr',4,2),('Focos',4,2),
          ('Invocar',4,2),('Sacar',4,2),('Cargar',3,2),('Disparar',4,2),
          ('Fotografia',4,2),('DronIdle',3,2),('DronDisparo',3,2),
          ('DronDestruccion',4,2),('Proyectil',3,2),('Foco',3,2),
          ('Amarillo',3,2),('Rojo',3,2),('Energia',3,2),('Rayo',2,4)]

def prepare(source):
    DEST.mkdir(parents=True,exist_ok=True)
    originals=DEST/'Originales'; originals.mkdir(exist_ok=True)
    manifest=[]
    previews=[]
    for number,(name,cols,rows) in enumerate(SHEETS,1):
        path=next(source.glob(f'{number:02}_*.png'))
        shutil.copyfile(path,originals/path.name)
        im=Image.open(path).convert('RGBA'); frames=[]
        for i in range(cols*rows):
            cell=im.crop((round(i%cols*im.width/cols),round(i//cols*im.height/rows),
                          round((i%cols+1)*im.width/cols),round((i//cols+1)*im.height/rows)))
            a=np.array(cell); a[a[:,:,3]<12]=0
            # Remove invisible RGB and isolated specks without flattening soft edges.
            cell=Image.fromarray(a); box=cell.getbbox()
            if not box: raise ValueError(f'Empty frame {name}/{i}')
            frames.append(cell.crop(box))
        actor=number<=9
        height=float(np.median([f.height for f in frames]))
        factor=(360 if name in ('Focos','Invocar') else 320)/height if actor else 1
        cw,ch=(640,512) if actor else (max(f.width for f in frames)+16,max(f.height for f in frames)+16)
        atlas=Image.new('RGBA',(cw*cols,ch*rows)); lenses=[]
        for i,f in enumerate(frames):
            if actor:
                f=f.resize((round(f.width*factor),round(f.height*factor)),Image.Resampling.LANCZOS)
                a=np.array(f); yy,xx=np.where(a[int(f.height*.87):,:,3]>100)
                anchor=float(np.median(xx)) if len(xx) else f.width/2
                x=round(cw/2-anchor); y=ch-16-f.height
            else: x=(cw-f.width)//2; y=(ch-f.height)//2
            if x<0 or y<0 or x+f.width>cw: raise ValueError(f'Frame overflow {name}/{i}')
            atlas.paste(f,(i%cols*cw+x,i//cols*ch+y))
            # Purple lens in the right-hand part of giant-camera poses.
            a=np.array(f).astype(float); yy,xx=np.indices(a.shape[:2])
            mask=(xx>f.width*.64)&(yy<f.height*.68)&(a[:,:,0]>a[:,:,1]*1.25)&(a[:,:,2]>a[:,:,1]*1.35)&(a[:,:,3]>100)
            lx=float(np.median(xx[mask])) if mask.any() else f.width*.92
            ly=float(np.median(yy[mask])) if mask.any() else f.height*.42
            lenses.append({'x':(x+lx-cw/2)/120,'y':(ch-16-y-ly)/120})
        atlas.save(DEST/(name+'.png'))
        manifest.append(dict(name=name,columns=cols,rows=rows,count=cols*rows,fps=8 if name=='Idle' else 12,
                             actor=actor,cellWidth=cw,cellHeight=ch,pivotX=.5,pivotY=16/ch if actor else .5,
                             lenses=lenses,source=path.name,sha256=hashlib.sha256(path.read_bytes()).hexdigest()))
        thumb=atlas.copy(); thumb.thumbnail((400,180)); previews.append(thumb)
    (DEST/'Recursos.json').write_text(json.dumps({'sheets':manifest},indent=2),encoding='utf-8')
    contact=Image.new('RGB',(1200,6*200),'#303038')
    for i,p in enumerate(previews): contact.paste(p,(i%3*400,i//3*200),p)
    contact.save('C:/workspace/diddy-transfer/prepared.png')
    print('Prepared',sum(h['count'] for h in manifest),'frames across',len(manifest),'sheets')

if __name__=='__main__':
    import sys
    prepare(Path(sys.argv[1]))
