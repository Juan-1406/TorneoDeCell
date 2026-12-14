using System.Collections;
using System.Collections.Generic;
using UnityEngine;

public sealed partial class DiddyGonzalez
{
    public enum AtaqueRobot { Lluvia, Teledirigidos, Rayo, Fichas, Punio, Drones, Tragamonedas, Dados, Sobrecarga, Jackpot }
    private bool DisponibleRobot3(int a)
    {
        if((a==0||a==1)&&!ParteViva3(0))return false;
        if(a==2&&!ParteViva3(2))return false;
        if(a==6&&!ParteViva3(1))return false;
        dronesRobot3.RemoveAll(d=>d==null);
        if(a==5&&dronesRobot3.Count>=maximoDronesRobot3)return false;
        if(EtapaRobot3==1&&(a==1||a==2||a==5||a==7||a==8||a==9))return false;
        if(EtapaRobot3<3&&a==9)return false;
        return true;
    }
    private IEnumerator CombateRobot3()
    {
        Pose3(IdleRobot3);EstadoRobot3="Idle";yield return new WaitForSeconds(1f);
        while(vida.VidaActual>0&&!terminando)
        {
            ActualizarObjetivoRobot3();
            if(jugador.VidaActual<=0||SesionJuego.EnReaparicion){yield return null;continue;}
            bolsaRobot3.RemoveAll(a=>!DisponibleRobot3(a));
            if(bolsaRobot3.Count==0)for(int i=0;i<=9;i++)if(DisponibleRobot3(i))bolsaRobot3.Add(i);
            int ataque;
            if(EtapaRobot3==3&&!jackpotPresentado3){ataque=9;bolsaRobot3.Remove(9);}
            else
            {
                int indice=Random.Range(0,bolsaRobot3.Count);
                if(bolsaRobot3[indice]==ultimoAtaqueRobot3&&bolsaRobot3.Count>1)indice=(indice+1)%bolsaRobot3.Count;
                ataque=bolsaRobot3[indice];bolsaRobot3.RemoveAt(indice);
            }
            if(ataque==ultimoAtaqueRobot3)ataque=ataque==3?4:3;
            AtaqueRobot3Actual=ultimoAtaqueRobot3=ataque;enAtaqueRobot3=true;EstadoRobot3="Preparacion";
            yield return EjecutarAtaqueRobot3((AtaqueRobot)ataque);
            enAtaqueRobot3=false;AtaquesCompletados++;EstadoRobot3="Recuperacion";Pose3(IdleRobot3);
            yield return new WaitForSeconds(ataque==9?recuperacionJackpot3:recuperacionRobot3*(EtapaRobot3==1?1.15f:EtapaRobot3==2?1f:.8f));
            EstadoRobot3="Idle";
        }
    }
    private IEnumerator EjecutarAtaqueRobot3(AtaqueRobot ataque)
    {
        switch(ataque)
        {
            case AtaqueRobot.Lluvia:yield return LluviaRobot3();break;
            case AtaqueRobot.Teledirigidos:yield return TeledirigidosRobot3();break;
            case AtaqueRobot.Rayo:yield return RayoRobot3();break;
            case AtaqueRobot.Fichas:yield return FichasRobot3();break;
            case AtaqueRobot.Punio:yield return PunioRobot3();break;
            case AtaqueRobot.Drones:yield return DronesRobot3();break;
            case AtaqueRobot.Tragamonedas:yield return TragamonedasRobot3();break;
            case AtaqueRobot.Dados:yield return DadosRobot3();break;
            case AtaqueRobot.Sobrecarga:yield return SobrecargaRobot3();break;
            default:yield return JackpotRobot3();break;
        }
    }
    private IEnumerator AbrirLanzador3()
    {
        Pose3("AbrirLanzador",.65f);
        for(float t=0;t<.65f&&ParteViva3(0);t+=Time.deltaTime)yield return null;
        if(ParteViva3(0))
        {
            Pose3("Misiles");animador.Play("Fase3Misiles",0,2f/6f);animador.speed=0f;
        }
    }
    private IEnumerator CerrarLanzador3()
    {
        if(!ParteViva3(0))yield break;
        Pose3("CerrarLanzador",.45f);
        for(float t=0;t<.45f&&ParteViva3(0);t+=Time.deltaTime)yield return null;
    }
    private Vector2 SalidaMisil3(int puerto)=>LanzadorRobot3+Vector2.right*((puerto%3-1)*.22f);
    private IEnumerator LluviaRobot3()
    {
        if(!ParteViva3(0))yield break;
        Mensaje("¡MISILES AL CIELO!\nBusca el hueco entre las marcas.");yield return AbrirLanzador3();
        int cantidad=2+EtapaRobot3;
        for(int i=0;i<cantidad&&ParteViva3(0);i++)
        {
            Vector2 salida=SalidaMisil3(i);
            EmitirRobot3("MisilAscenso",salida,Vector2.up,12f,1.3f,1f,false,true,false,false,90);
            Fx3("Propulsion",salida,.65f);Sonido2(.5f);yield return new WaitForSeconds(.17f);
        }
        yield return new WaitForSeconds(.55f);
        if(!ParteViva3(0)){yield return CerrarLanzador3();yield break;}
        int seguro=Mathf.Clamp(Mathf.RoundToInt((ObjetivoFase3.x+.5f)/1.9f),0,6);
        var columnas=new List<int>();for(int i=0;i<7;i++)if(i!=seguro)columnas.Add(i);
        var marcas=new List<SpriteRenderer>();var destinos=new List<float>();
        for(int i=0;i<cantidad&&columnas.Count>0;i++)
        {
            int indice=Random.Range(0,columnas.Count);float x=-.5f+columnas[indice]*1.9f;columnas.RemoveAt(indice);destinos.Add(x);
            // Projectiles pass through these platforms and impact the main floor.
            marcas.Add(AdvertenciaRobot3("Caida anunciada",new Vector2(x,suelo+.12f),1.7f));
        }
        for(float t=0;t<advertenciaMisiles3&&ParteViva3(0);t+=Time.deltaTime)yield return null;
        foreach(var a in marcas)RetirarAvisoRobot3(a);
        if(ParteViva3(0))foreach(float x in destinos)
            EmitirRobot3("MisilCaida",new Vector2(x,12f),Vector2.down,9f,3f,1.1f,false,true,false,false,-90);
        yield return CerrarLanzador3();yield return new WaitForSeconds(1.1f);
    }
    private IEnumerator TeledirigidosRobot3()
    {
        if(!ParteViva3(0))yield break;
        Mensaje("MISILES BUSCADORES\n¡Puedes romperlos con tus disparos!");yield return AbrirLanzador3();
        for(int i=0;i<(EtapaRobot3==3?3:2)&&ParteViva3(0);i++)
        {
            Vector2 salida=SalidaMisil3(i);
            EmitirRobot3("MisilDirigido",salida,new Vector2(1,.35f),rapidezMisil3,6f,1.3f,false,true,true,false,0);
            Sonido2(.65f);yield return new WaitForSeconds(.8f);
        }
        yield return CerrarLanzador3();
    }
    private IEnumerator RayoRobot3()
    {
        if(!ParteViva3(2))yield break;
        Mensaje("¡CARGA FOTOGRÁFICA!\nCambia de altura o busca refugio bajo el rayo.");
        Pose3("Cargar",cargaRayo3);EstadoRobot3="Carga";
        cargaRobot3=Visual3("Carga del nucleo",LenteRobot3,DibujosFase3("Carga")[0],1f,25);
        var linea=Visual3("Trayectoria sin danio",LenteRobot3,DibujosFase3("Advertencia")[0],1f,23);avisosRobot3.Add(linea);
        float objetivoY=EtapaRobot3>=2&&Random.value<.5f?suelo+.85f:LenteRobot3.y;
        Vector2 rumbo=(new Vector2(13.2f,objetivoY)-LenteRobot3).normalized;
        anguloRayoRobot3=Mathf.Atan2(rumbo.y,rumbo.x)*Mathf.Rad2Deg;
        for(float t=0;t<cargaRayo3&&ParteViva3(2);t+=Time.deltaTime)
        {
            Vector2 lente=LenteRobot3;float largo=(13.3f-lente.x)/Mathf.Max(.7f,rumbo.x);
            linea.transform.position=lente+rumbo*largo*.5f;linea.transform.rotation=Quaternion.Euler(0,0,anguloRayoRobot3);
            linea.transform.localScale=new Vector3(largo/linea.sprite.bounds.size.x,.1f/linea.sprite.bounds.size.y,1);
            var energia=DibujosFase3("Carga");cargaRobot3.sprite=energia[Mathf.Min(energia.Length-1,(int)(t/cargaRayo3*energia.Length))];
            cargaRobot3.transform.position=lente;cargaRobot3.transform.localScale=Vector3.one*((.45f+.9f*t/cargaRayo3)/cargaRobot3.sprite.bounds.size.x);
            yield return null;
        }
        RetirarAvisoRobot3(linea);if(cargaRobot3!=null)Destroy(cargaRobot3.gameObject);cargaRobot3=null;
        if(!ParteViva3(2)){Pose3("Recuperar",.6f);yield return new WaitForSeconds(.6f);yield break;}
        Pose3("Disparar",duracionRayo3);EstadoRobot3="Rayo";impulso?.GenerateImpulse(.08f);Sonido2(1f);
        rayoRobot3=Visual3("Rayo robot activo",LenteRobot3,DibujosFase3("Rayo")[0],1f,24);
        largoRayoRobot3=(13.3f-LenteRobot3.x)/Mathf.Max(.7f,rumbo.x);grosorRayoRobot3=.62f;
        for(float t=0;t<duracionRayo3&&ParteViva3(2);t+=Time.deltaTime)
        {
            var cuadros=DibujosFase3("Rayo");rayoRobot3.sprite=cuadros[Mathf.FloorToInt(t*12)%cuadros.Length];
            FijarRayo3(LenteRobot3);
            DanioCaja3(rayoRobot3.transform.position,new Vector2(largoRayoRobot3,grosorRayoRobot3*.75f),anguloRayoRobot3);
            yield return null;
        }
        if(rayoRobot3!=null)Destroy(rayoRobot3.gameObject);rayoRobot3=null;
        Vector2 final=LenteRobot3+rumbo*3.5f;Fx3("Disipacion",final,5f);Fx3("Residuos",LenteRobot3,1.7f);Pose3("Recuperar",.8f);yield return new WaitForSeconds(.8f);
    }
    private void FijarRayo3(Vector2 lente)
    {
        Vector2 dir=new Vector2(Mathf.Cos(anguloRayoRobot3*Mathf.Deg2Rad),Mathf.Sin(anguloRayoRobot3*Mathf.Deg2Rad));
        rayoRobot3.transform.position=lente+dir*largoRayoRobot3*.5f;rayoRobot3.transform.rotation=Quaternion.Euler(0,0,anguloRayoRobot3);
        rayoRobot3.transform.localScale=new Vector3(largoRayoRobot3/rayoRobot3.sprite.bounds.size.x,grosorRayoRobot3/rayoRobot3.sprite.bounds.size.y,1);
    }
    private IEnumerator FichasRobot3()
    {
        int patron=Random.Range(0,3);
        Mensaje("FICHAS DE LA CASA\nDeja espacio para esquivar.");Pose3("Fichas",patron==0?1.1f:1.85f);
        yield return new WaitForSeconds(.45f);EstadoRobot3="Fichas";
        Vector2 rumbo=(ObjetivoFase3-ManoRobot3).normalized;
        string[] fichas={"FichaCereza","FichaDiamante","FichaPica"};
        int n=patron==0?7:6;
        for(int i=0;i<n;i++)
        {
            Vector2 direccion=patron==0?(Vector2)(Quaternion.Euler(0,0,-45+i*15)*rumbo):rumbo;
            EmitirRobot3(fichas[i%3],ManoRobot3,direccion,rapidezFichas3,4.8f,.65f,i%4==1,false,false,patron==2,0);
            if(patron!=0)yield return new WaitForSeconds(.2f);
        }
        Sonido2(.7f);yield return new WaitForSeconds(.4f);
    }
    private IEnumerator PunioRobot3()
    {
        Mensaje("¡PUÑO MECÁNICO!\nAléjate del brazo o cambia de altura.");Pose3("PrepararPunio",preparacionPunio3);
        Vector2 extremo=cuerpo.transform.TransformPoint(Recurso3("Punio").manos[3]);
        Vector2 hombro=new Vector2(transform.position.x+1.7f,extremo.y);
        float alcance=Mathf.Max(1f,extremo.x-hombro.x+1f);
        var aviso=AdvertenciaRobot3("Aviso de alcance del brazo",(hombro+extremo)*.5f,alcance);
        aviso.transform.localScale=new Vector3(aviso.transform.localScale.x,aviso.transform.localScale.y/alcance,1);
        yield return new WaitForSeconds(preparacionPunio3);RetirarAvisoRobot3(aviso);
        Pose3("Punio",1.05f);EstadoRobot3="Punio";
        for(float t=0;t<1.05f;t+=Time.deltaTime)
        {
            if(t>=.35f&&t<=.8f)
            {
                Vector2 mano=ManoRobot3;Vector2 origen=(Vector2)transform.position+new Vector2(1.7f,mano.y-transform.position.y);
                float largo=Mathf.Max(.5f,mano.x-origen.x);
                DanioCaja3((mano+origen)*.5f,new Vector2(largo+1f,1f));
            }
            yield return null;
        }
        impulso?.GenerateImpulse(.035f);
    }
    private IEnumerator DronesRobot3()
    {
        Mensaje("OJOS EN EL CIELO\nDerriba las cámaras.");Pose3("Drones",.9f);yield return new WaitForSeconds(.55f);
        dronesRobot3.RemoveAll(d=>d==null);
        int limite=Mathf.Min(maximoDronesRobot3,EtapaRobot3==1?1:EtapaRobot3==2?2:3);
        for(int i=dronesRobot3.Count;i<limite;i++)
        {
            var go=new GameObject("Dron de la azotea");go.layer=LayerMask.NameToLayer("Enemy");go.transform.position=ManoRobot3+Vector2.up;
            var hp=go.AddComponent<Health>();hp.IniciarEtapa(vidaDronRobot3);var col=go.AddComponent<BoxCollider2D>();col.isTrigger=true;col.size=new Vector2(1.7f,.9f);
            var rb=go.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;
            var dron=go.AddComponent<CamaraRoboticaDiddy>();dron.IniciarFase3(this,hp,jugador,new Vector2(3+i*5f,suelo+7f),i);dronesRobot3.Add(dron);
        }
        yield return new WaitForSeconds(.35f);
    }
    internal void DispararDron3(Vector2 desde,Vector2 objetivo)
    {
        if(terminando||SesionJuego.EnReaparicion)return;
        EmitirRobot3("Electricidad",desde,(objetivo-desde).normalized,5.4f,4f,.65f,false,false,false,false,0);Fx3("Fogonazo",desde,.5f);
    }
    private IEnumerator TragamonedasRobot3()
    {
        if(!ParteViva3(1))yield break;
        Mensaje("TRAGAMONEDAS\nMira los símbolos: anuncian el siguiente ataque.");Pose3("Tragamonedas",1.8f);EstadoRobot3="Tragamonedas";
        string[] nombres={"Cereza","Campana","Diamante","Siete"};
        var opciones=new List<int>{0,2};if(ParteViva3(0))opciones.Add(1);if(EtapaRobot3==3)opciones.Add(3);
        int resultado=opciones[Random.Range(0,opciones.Count)];
        for(float t=0;t<1.2f&&ParteViva3(1);t+=Time.deltaTime)
        {
            for(int i=0;i<3;i++){simbolosRobot3[i].enabled=true;simbolosRobot3[i].sprite=DibujosFase3(nombres[(Mathf.FloorToInt(t*5)+i)%4])[0];}
            yield return null;
        }
        if(!ParteViva3(1))yield break;
        foreach(var s in simbolosRobot3)s.sprite=DibujosFase3(nombres[resultado])[0];
        Sonido2(.7f);yield return new WaitForSeconds(.85f);
        if(!ParteViva3(1))yield break;
        if(resultado==0)yield return FichasRobot3();
        else if(resultado==1&&ParteViva3(0))yield return LluviaRobot3();
        else if(resultado==2)yield return RafagaElectricaRobot3();
        else if(resultado==3)yield return JackpotRobot3();
        foreach(var s in simbolosRobot3)s.enabled=false;
    }
    private IEnumerator DadosRobot3()
    {
        Mensaje("DADOS CARGADOS\nRebotan y explotan después del aviso.");Pose3("Fichas",.95f);yield return new WaitForSeconds(.45f);
        dadosRobot3.RemoveAll(d=>d==null);
        int cantidad=EtapaRobot3==3?2:1;
        for(int i=dadosRobot3.Count;i<cantidad;i++)
        {
            var r=Visual3("Dado explosivo",ManoRobot3,DibujosFase3("Dado")[0],1f,19);
            r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,DibujosFase3("Dado"),10f);
            var rb=r.gameObject.AddComponent<Rigidbody2D>();rb.bodyType=RigidbodyType2D.Kinematic;
            var dado=r.gameObject.AddComponent<DadoRobotDiddy>();dado.Configurar(this,new Vector2(3.7f+i*1.5f,6f+i));dadosRobot3.Add(dado);
            yield return new WaitForSeconds(.45f);
        }
        yield return new WaitForSeconds(.3f);
    }
    internal SpriteRenderer AdvertirDado3(Vector2 punto)=>AdvertenciaRobot3("Dado a punto de explotar",punto,2.8f);
    internal void RetirarAdvertenciaDado3(SpriteRenderer aviso)=>RetirarAvisoRobot3(aviso);
    internal void ExplotarDado3(Vector2 punto)
    {
        if(terminando||SesionJuego.EnReaparicion)return;
        Fx3("Explosion",punto,2.8f);Fx3("Anillo",punto,2.8f);StartCoroutine(ExplosionDadoSincronizada3(punto));Sonido2(.85f);
    }
    private IEnumerator ExplosionDadoSincronizada3(Vector2 punto)
    {
        yield return new WaitForSeconds(.28f);
        if(terminando||SesionJuego.EnReaparicion)yield break;
        DanioCirculo3(punto,1.25f);
        for(int i=0;i<6;i++)
        {
            float angulo=(i*60+30)*Mathf.Deg2Rad;
            EmitirRobot3("Energia",punto,new Vector2(Mathf.Cos(angulo),Mathf.Sin(angulo)),4f,2.8f,.5f,false,false,false,false,0);
        }
    }
    private IEnumerator SobrecargaRobot3()
    {
        Mensaje("¡SOBRECARGA!\nSalta o sube a una plataforma.");Pose3("Sobrecarga",2.5f);EstadoRobot3="Sobrecarga";
        int segura=Random.Range(0,4);var marcas=new List<SpriteRenderer>();var posiciones=new List<Vector2>();
        for(int i=0;i<4;i++)if(i!=segura&&(EtapaRobot3==3||posiciones.Count<2))
        {
            Vector2 p=new Vector2(-.5f+i*3.7f,suelo+.12f);posiciones.Add(p);marcas.Add(AdvertenciaRobot3("Descarga anunciada",p,2.6f));
        }
        yield return new WaitForSeconds(1.2f);
        foreach(var m in marcas)RetirarAvisoRobot3(m);
        foreach(Vector2 p in posiciones){Fx3("Chispas",p+Vector2.up*.5f,2.6f);Fx3("Anillo",p,2.6f);}
        for(float t=0;t<.55f;t+=Time.deltaTime)
        {foreach(Vector2 p in posiciones)DanioCaja3(p+Vector2.up*.42f,new Vector2(2.4f,.85f));yield return null;}
        yield return new WaitForSeconds(.6f);
    }
    private IEnumerator RafagaElectricaRobot3()
    {
        Pose3("Manos",1.3f);Mensaje("DIAMANTES ELÉCTRICOS\nEsquiva los huecos del abanico.");
        yield return new WaitForSeconds(.75f);
        Vector2 rumbo=(ObjetivoFase3-ManoRobot3).normalized;
        for(int i=0;i<7;i++)EmitirRobot3("Electricidad",ManoRobot3,Quaternion.Euler(0,0,-54+i*18)*rumbo,5f,4f,.55f,i==3,false,false,false,0);
        yield return new WaitForSeconds(.5f);
    }
    private IEnumerator JackpotRobot3()
    {
        JackpotEnCurso3=true;jackpotPresentado3=true;
        string ultimoPaso = ParteViva3(2) ? "RAYO" : ParteViva3(0) ? "MISILES" : "PUÑO";
        MostrarPasoJackpot(0, ultimoPaso);
        Mensaje("JACKPOT: LA ÚLTIMA APUESTA\n¡Una secuencia, una oportunidad!");EstadoRobot3="Jackpot";Pose3("Sobrecarga",1.2f);
        if(ParteViva3(1))foreach(var s in simbolosRobot3){s.sprite=DibujosFase3("Siete")[0];s.enabled=true;}
        yield return new WaitForSeconds(1.2f);
        // Deliberately sequential: no full-screen missile/laser/dice stack.
        yield return FichasRobot3();yield return new WaitForSeconds(.65f);
        MostrarPasoJackpot(1, ultimoPaso);
        yield return SobrecargaRobot3();yield return new WaitForSeconds(.7f);
        MostrarPasoJackpot(2, ultimoPaso);
        yield return DadosRobot3();yield return new WaitForSeconds(1.2f);
        float limiteDados=Time.time+5f;
        while(dadosRobot3.Exists(d=>d!=null)&&Time.time<limiteDados)yield return null;
        dadosRobot3.RemoveAll(d=>d==null);
        ultimoPaso = ParteViva3(2) ? "RAYO" : ParteViva3(0) ? "MISILES" : "PUÑO";
        MostrarPasoJackpot(3, ultimoPaso);
        if(ParteViva3(2))yield return RayoRobot3();
        else if(ParteViva3(0))yield return TeledirigidosRobot3();
        else yield return PunioRobot3();
        foreach(var s in simbolosRobot3)if(s!=null)s.enabled=false;
        Mensaje("RECUPERACIÓN\n¡Ahora es tu oportunidad!");
        JackpotEnCurso3=false;
        MostrarPasoJackpot(-1, "");
    }
    private Bullet EmitirRobot3(string dibujo,Vector2 punto,Vector2 rumbo,float rapidez,float duracion,float ancho,bool parry,bool misil,bool seguir,bool onda,float orientacion)
    {
        if(terminando||SesionJuego.EnReaparicion||FlashesEnVuelo()>=maximoBalasRobot3)return null;
        var bala=Instantiate(flashPrefab,punto,Quaternion.identity);var cuadros=DibujosFase3(dibujo);
        bala.DispararNota(cuadros[0],rumbo,rapidez,danioRobot3,duracion);bala.PermiteParry=parry;
        var visual=bala.GetComponent<SpriteRenderer>();visual.color=parry?new Color(1,.5f,.82f):Color.white;
        float escala=ancho/cuadros[0].bounds.size.x;bala.transform.localScale=Vector3.one*escala;
        var circulo=bala.GetComponent<CircleCollider2D>();
        if(misil)
        {
            circulo.enabled=false;
            var capsula=bala.gameObject.AddComponent<CapsuleCollider2D>();capsula.isTrigger=true;
            capsula.size=cuadros[0].bounds.size*.7f;
            capsula.direction=Mathf.Abs(orientacion)>45?CapsuleDirection2D.Vertical:CapsuleDirection2D.Horizontal;
        }
        else circulo.radius=Mathf.Min(cuadros[0].bounds.size.x,cuadros[0].bounds.size.y)*.38f;
        bala.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(visual,cuadros,12f);
        bala.gameObject.AddComponent<ProyectilRobotDiddy>().Configurar(this,bala,rumbo,rapidez,misil,seguir,onda,orientacion,giroMisil3,misil||dibujo=="Energia"||dibujo=="Electricidad");
        if(misil)
        {
            var prop=Visual3("Propulsion del misil",punto,DibujosFase3("Propulsion")[0],.5f,visual.sortingOrder-1);
            prop.transform.SetParent(bala.transform,true);
            float eje=orientacion*Mathf.Deg2Rad;
            prop.transform.localPosition=new Vector3(-Mathf.Cos(eje)*.48f/escala,-Mathf.Sin(eje)*.48f/escala,0);
            prop.transform.localRotation=Quaternion.Euler(0,0,orientacion-90);
            prop.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(prop,DibujosFase3("Propulsion"),12f);
        }
        disparos++;MaximoProyectilesObservados=Mathf.Max(MaximoProyectilesObservados,FlashesEnVuelo());return bala;
    }
    private SpriteRenderer AdvertenciaRobot3(string nombre,Vector2 punto,float ancho)
    {
        var r=Visual3(nombre,punto,DibujosFase3("Anillo")[0],ancho,18);r.color=new Color(1,.55f,.65f,.75f);
        r.gameObject.AddComponent<AnimadorSpriteDiddy>().Configurar(r,DibujosFase3("Anillo"),6f);avisosRobot3.Add(r);return r;
    }
    private void RetirarAvisoRobot3(SpriteRenderer r){avisosRobot3.Remove(r);if(r!=null){r.enabled=false;Destroy(r.gameObject);}}
}
