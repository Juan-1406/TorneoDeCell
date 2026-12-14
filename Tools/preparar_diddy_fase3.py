"""Classify the supplied ZIP and prepare stable, transparent Unity atlases.

No artwork is generated. Originals remain byte-for-byte copies of the ZIP.
"""
from pathlib import Path
from zipfile import ZipFile
from collections import deque
import json,hashlib
import numpy as np
from PIL import Image,ImageFilter

ROOT=Path(__file__).resolve().parents[1]
DEST=ROOT/'Assets/_Project/Jefes/Diddy/Fase3'
# Inventory indices from the visually reviewed local contact sheets; ZIP names are validated.
SHEETS=[
 (6,'Idle',3,2,'Robot'),(8,'Encendido',3,2,'Robot'),(1,'Tragamonedas',3,2,'Robot'),
 (5,'Misiles',3,2,'Robot'),(9,'Punio',3,2,'Robot'),(10,'Drones',3,2,'Robot'),
 (11,'Danio',3,2,'Robot'),(12,'Averiado',3,2,'Robot'),(13,'Critico',3,2,'Robot'),
 (14,'Disparar',3,2,'Robot'),(15,'Sobrecarga',3,2,'Robot'),(16,'Cargar',3,2,'Robot'),
 (17,'Fichas',3,2,'Robot'),(18,'Recuperar',3,2,'Robot'),(7,'Destruccion',3,2,'Robot'),
 (69,'Lanzador',3,2,'Lanzamisiles'),(47,'LanzadorRoto',3,2,'Lanzamisiles'),
 (38,'MisilCaida',3,2,'Proyectiles'),(56,'MisilAscenso',3,2,'Proyectiles'),(62,'MisilDirigido',3,2,'Proyectiles'),
 (32,'FichaCereza',4,2,'Proyectiles'),(43,'FichaDiamante',4,2,'Proyectiles'),(60,'FichaPica',4,2,'Proyectiles'),
 (36,'Dado',4,2,'Proyectiles'),(45,'Energia',3,2,'Proyectiles'),(59,'Electricidad',3,2,'Proyectiles'),
 (41,'DronIdle',3,2,'Drones'),(67,'DronDisparo',3,2,'Drones'),
 (40,'Carga',4,2,'Efectos'),(29,'Rayo',4,2,'Efectos'),(20,'Disipacion',4,2,'Efectos'),
 (39,'AnilloNucleo',4,2,'Efectos'),(54,'Anillo',3,2,'Efectos'),(52,'Advertencia',4,2,'Efectos'),
 (61,'Explosion',5,2,'Efectos'),(65,'ExplosionHumo',5,2,'Efectos'),(57,'Humo',4,2,'Efectos'),
 (53,'Chispas',3,2,'Efectos'),(68,'Residuos',3,2,'Efectos'),(49,'Restos',4,2,'Efectos'),
 (55,'Fogonazo',3,2,'Efectos'),(35,'Propulsion',3,2,'Efectos'),(28,'Baliza',3,2,'Escenario'),
 (19,'Helicoptero',4,2,'Escenario'),(23,'Cenizas',3,2,'Escenario')]
SINGLE=[(24,'Azotea','Escenario'),(50,'Cereza','Tragamonedas'),
        (58,'Campana','Tragamonedas'),(37,'Diamante','Tragamonedas'),(44,'Siete','Tragamonedas')]
UNUSED={
 2:'Carga alternativa redundante; se utiliza Robot/Cargar.',
 3:'Reposo alternativo redundante; se utiliza el bucle mecanico Idle.',
 4:'Pose redundante con fondo gris incorporado; se usan las hojas limpias de Idle y Punio.',
 22:'Cielo separado ya presente en la azotea completa; evita reemplazar el diseno original.',
 25:'Ciudad lejana ya integrada en el fondo; evita duplicar edificios.',
 26:'Carga espiral alternativa; se eligio Efectos/Carga para la progresion del nucleo.',
 27:'Ciudad cercana ya integrada; evita superponer horizontes distintos.',
 30:'Escombros y cables alternativos ya representados en el fondo completo.',
 31:'Proyectil azul alternativo; se utilizan Energia y Electricidad violetas.',
 33:'Restos de engranajes alternativos; se selecciono Restos metalicos.',
 34:'Estela azul alternativa; se utiliza Propulsion del misil y sus efectos de impacto.',
 42:'Destello azul redundante; se utiliza Fogonazo dorado/violeta.',
 46:'Fragmentos de armadura alternativos; se selecciono Restos.',
 48:'Cabeza de rayo alternativa; se utiliza el rayo limpio y Fogonazo.',
 51:'Rayo enmarcado redundante; se utiliza Rayo para una trayectoria mas legible.',
 63:'Destello dorado redundante con Chispas y Explosion.',
 64:'Advertencia con fondo claro incorporado; se usa Advertencia con transparencia limpia.',
 66:'Lluvia de chispas doradas redundante con Chispas y Residuos.'}

def clean_actor(cell):
    a=np.array(cell);a[a[:,:,3]<24]=0
    # Small connected-component analysis at quarter resolution removes adjacent-frame crumbs.
    m=np.array(Image.fromarray(a[:,:,3]).resize((128,128),Image.Resampling.NEAREST))>100
    labels=np.zeros(m.shape,np.int32); sizes=[]; boxes=[];n=0
    for yy,xx in zip(*np.where(m)):
        if labels[yy,xx]: continue
        n+=1;q=deque([(int(yy),int(xx))]);labels[yy,xx]=n;points=[]
        while q:
            y,x=q.popleft();points.append((y,x))
            for dy,dx in ((1,0),(-1,0),(0,1),(0,-1)):
                ny,nx=y+dy,x+dx
                if 0<=ny<128 and 0<=nx<128 and m[ny,nx] and not labels[ny,nx]:labels[ny,nx]=n;q.append((ny,nx))
        ys,xs=zip(*points); sizes.append(len(points));boxes.append((min(xs),min(ys),max(xs),max(ys)))
    main=int(np.argmax(sizes));x0,y0,x1,y1=boxes[main]
    keep=[i+1 for i,b in enumerate(boxes) if sizes[i]>8 and b[0]>=x0-5 and b[1]>=y0-5 and b[2]<=x1+5 and b[3]<=y1+5]
    mask=Image.fromarray((np.isin(labels,keep)*255).astype('uint8')).resize(cell.size,Image.Resampling.NEAREST).filter(ImageFilter.MaxFilter(13))
    a[np.array(mask)==0]=0
    cell=Image.fromarray(a);box=cell.getbbox()
    if box is None: raise ValueError('Empty robot frame')
    cell=cell.crop(box);a=np.array(cell).astype(float);ys,xs=np.indices(a.shape[:2]);bottom=np.max(ys[a[:,:,3]>140])
    gold=(ys>bottom-45)&(a[:,:,0]>a[:,:,1]*1.06)&(a[:,:,1]>a[:,:,2]*1.15)&(a[:,:,3]>140)
    _,xx=np.where(gold)
    left,right=np.quantile(xx,[.02,.98]);anchor=float(np.median(xx))
    return cell,anchor,float(right-left)

def prepare(zip_path,inventory):
    DEST.mkdir(parents=True,exist_ok=True); original=DEST/'Originales';original.mkdir(exist_ok=True)
    with ZipFile(zip_path) as z:
        entries={Path(n).name:n for n in z.namelist() if n.lower().endswith('.png')}
        assert len(entries)==69
        for name,entry in entries.items(): (original/name).write_bytes(z.read(entry))
    sheets=[];used={}
    for idx,name,cols,rows,folder in SHEETS:
        item=inventory[idx]; path=original/item['name']; assert path.exists(),item
        if 'sha256' in item: assert hashlib.sha256(path.read_bytes()).hexdigest()==item['sha256'],path.name
        used[path.name]=folder+'/'+name
        im=Image.open(path).convert('RGBA'); actor=folder=='Robot'; frames=[];anchors=[];widths=[]
        for i in range(cols*rows):
            cell=im.crop((round(i%cols*im.width/cols),round(i//cols*im.height/rows),round((i%cols+1)*im.width/cols),round((i//cols+1)*im.height/rows)))
            if actor:
                cell,anchor,width=clean_actor(cell);anchors.append(anchor);widths.append(width)
            else:
                a=np.array(cell);a[a[:,:,3]<14]=0;cell=Image.fromarray(a)
                if cell.getbbox() is None:
                    if name=='Cenizas' and i==cols*rows-1: cell=Image.new('RGBA',(1,1))
                    else: raise ValueError(f'Empty {name}/{i}')
                else: cell=cell.crop(cell.getbbox())
            frames.append(cell)
        # Same physical mechanical base width for every intact/damaged/attack frame.
        cw,ch=(640,512) if actor else (max(f.width for f in frames)+12,max(f.height for f in frames)+12)
        atlas=Image.new('RGBA',(cw*cols,ch*rows));lenses=[];hands=[]
        for i,f in enumerate(frames):
            if actor:
                scale=340/widths[i];f=f.resize((round(f.width*scale),round(f.height*scale)),Image.Resampling.LANCZOS)
                x=round(cw*.5-anchors[i]*scale);y=ch-20-f.height
            else:
                x=(cw-f.width)//2
                y=ch-f.height-6 if folder=='Lanzamisiles' else (ch-f.height)//2
            if x<0 or y<0 or x+f.width>cw:raise ValueError(f'Overflow {name}/{i}')
            atlas.paste(f,(i%cols*cw+x,i//cols*ch+y))
            a=np.array(f).astype(float);yy,xx=np.indices(a.shape[:2])
            lens=(x+xx>cw*.5-40)&(x+xx<cw*.5+100)&(ch-20-y-yy>110)&(ch-20-y-yy<210)&(a[:,:,2]>a[:,:,1]*1.4)&(a[:,:,2]>a[:,:,0]*.7)&(a[:,:,3]>140)
            lx=float(np.median(xx[lens])) if lens.any() else cw*.5+30-x
            ly=float(np.median(yy[lens])) if lens.any() else ch-20-162-y
            hand=(xx>f.width*.75)&(yy>f.height*.25)&(yy<f.height*.67)&(a[:,:,3]>140)
            hx=float(np.quantile(xx[hand],.93)) if hand.any() else f.width*.9
            hy=float(np.median(yy[hand])) if hand.any() else f.height*.45
            def point(px,py):return {'x':(x+px-cw*.5)/120,'y':(ch-20-y-py)/120}
            lenses.append(point(lx,ly));hands.append(point(hx,hy))
        out=DEST/folder/'Sprites'/f'{name}.png';out.parent.mkdir(parents=True,exist_ok=True);atlas.save(out)
        sheets.append(dict(name=name,path=out.relative_to(DEST).as_posix(),columns=cols,rows=rows,count=cols*rows,
            fps=8 if name in ('Idle','Averiado','Critico') else 12,actor=actor,cellWidth=cw,cellHeight=ch,pivotX=.5,pivotY=20/ch if actor else .5,
            lenses=lenses,hands=hands,source=path.name))
    for idx,name,folder in SINGLE:
        path=original/inventory[idx]['name'];used[path.name]=folder+'/'+name;im=Image.open(path).convert('RGBA')
        if folder=='Tragamonedas':
            a=np.array(im);a[a[:,:,3]<14]=0;im=Image.fromarray(a);im=im.crop(im.getbbox())
        out=DEST/folder/'Sprites'/f'{name}.png';out.parent.mkdir(parents=True,exist_ok=True);im.save(out)
        sheets.append(dict(name=name,path=out.relative_to(DEST).as_posix(),columns=1,rows=1,count=1,fps=1,actor=False,
            cellWidth=im.width,cellHeight=im.height,pivotX=.5,pivotY=.5,lenses=[{'x':0,'y':0}],hands=[{'x':0,'y':0}],source=path.name))
    # A detailed tile cut from the supplied industrial platform; no placeholder platform artwork.
    path=DEST/'Escenario/Sprites/Plataforma.png';im=Image.open(original/inventory[21]['name']).crop((650,815,1250,901));im.save(path)
    used[inventory[21]['name']]='Escenario/Plataforma (recorte industrial)'
    sheets.append(dict(name='Plataforma',path=path.relative_to(DEST).as_posix(),columns=1,rows=1,count=1,fps=1,actor=False,cellWidth=600,cellHeight=86,pivotX=.5,pivotY=.5,lenses=[{'x':0,'y':0}],hands=[{'x':0,'y':0}],source=inventory[21]['name']))
    damaged=Image.open(DEST/'Robot/Sprites/Critico.png').crop((0,0,640,512))
    for name,box in [('NucleoRoto',(303,277,403,377)),('RodillosRotos',(290,211,410,283))]:
        cut=damaged.crop(box);a=np.array(cut);yy,xx=np.indices(a.shape[:2]);feather=np.minimum.reduce([xx,yy,a.shape[1]-1-xx,a.shape[0]-1-yy])/5
        a[:,:,3]=(a[:,:,3]*np.clip(feather,0,1)).astype('uint8');cut=Image.fromarray(a)
        out=DEST/'Robot/Sprites'/f'{name}.png';cut.save(out)
        sheets.append(dict(name=name,path=out.relative_to(DEST).as_posix(),columns=1,rows=1,count=1,fps=1,actor=False,cellWidth=cut.width,cellHeight=cut.height,pivotX=.5,pivotY=.5,lenses=[{'x':0,'y':0}],hands=[{'x':0,'y':0}],source=inventory[13]['name']))
    classification=[]
    reasons={inventory[i]['name']:reason for i,reason in UNUSED.items()}
    for name in entries:
        p=original/name;classification.append(dict(source=name,sha256=hashlib.sha256(p.read_bytes()).hexdigest(),use=used.get(name),
            reason='Imported' if name in used else reasons.get(name,'Redundant alternate resource; original retained.')))
    (DEST/'Recursos.json').write_text(json.dumps({'sheets':sheets,'originals':classification},indent=2),encoding='utf-8')
    print('Prepared',len(sheets),'atlases,',sum(h['count'] for h in sheets),'frames; kept all 69 original PNGs.')

if __name__=='__main__':
    import sys
    inventory_path=Path(sys.argv[2]) if len(sys.argv)>2 else Path(__file__).with_name('recursos_diddy_fase3.json')
    prepare(Path(sys.argv[1]),json.loads(inventory_path.read_text(encoding='utf-8')))
