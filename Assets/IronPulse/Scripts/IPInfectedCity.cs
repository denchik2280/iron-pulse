using UnityEngine;
using UnityEngine.Rendering;

namespace IronPulse
{
    /// <summary>
    /// Authored combat district: the boulevard teaches the two dashes, a ground loop
    /// supports every enemy type, and a ramp plus a four metre gap offers an optional upper route.
    /// The organic structure is a distant navigational landmark, not a wall across the arena.
    /// </summary>
    public static class IPInfectedCity
    {
        public static Vector3 PlayerSpawn=>new Vector3(0,1,-36);
        public static Vector3[] EnemySpawns=>new[]{new Vector3(-5.5f,1,-12),new Vector3(9,1,-6),new Vector3(-8,1,4),new Vector3(8,1,8),new Vector3(-23,1,-2),new Vector3(23,1,2),new Vector3(-20,1,20),new Vector3(20,1,22)};
        public static Vector3[] GroundRoute=>new[]{new Vector3(0,.08f,-36),new Vector3(0,.08f,-21),new Vector3(0,.08f,-4),new Vector3(0,.08f,10),new Vector3(23,.08f,10),new Vector3(23,.08f,-23),new Vector3(0,.08f,-23),new Vector3(0,.08f,-36)};
        public static Vector3[] ElevatedRoute=>new[]{new Vector3(-16,.08f,-21),new Vector3(-16,.08f,-19),new Vector3(-16,3.58f,-7),new Vector3(-16,3.58f,1)};
        public static Vector3[] TraversalPoints=>new[]{new Vector3(0,.08f,-32),new Vector3(-16,.08f,-21),new Vector3(-16,3.58f,-5),new Vector3(-16,3.58f,10),new Vector3(23,.08f,0),new Vector3(0,.08f,12),new Vector3(-23,.08f,8),new Vector3(20,.08f,23)};
        static Material asphalt,concrete,concreteLight,stone,black,window,metal,cream,rust,amber,cyan,purple,flesh,fleshDark,fleshLight,bone,vein,blister,glass;

        public static void Build(Transform parent)
        {
            if(parent.Find("City Layout"))return;
            Materials();
            var layout=Group("City Layout",parent);
            Blockout(layout);
            Streets(layout);
            Buildings(layout);
            Nest(layout);
            StreetFurniture(layout);
            Skyline(layout);
            ForegroundInfection(layout);
        }
        static void Materials()
        {
            asphalt=IPArt.Mat("City asphalt concrete",new Color(.095f,.094f,.09f));
            concrete=IPArt.Mat("City fractured concrete",new Color(.31f,.285f,.245f));
            concreteLight=IPArt.Mat("City exposed concrete stone",new Color(.47f,.43f,.36f));
            stone=IPArt.Mat("City burnt stone",new Color(.17f,.15f,.13f));
            black=IPArt.Mat("City recessed interiors",new Color(.025f,.026f,.025f));
            window=IPArt.Mat("City smoked glass enamel",new Color(.055f,.085f,.095f));window.SetFloat("_Metallic",.48f);window.SetFloat("_Smoothness",.64f);
            metal=IPArt.Mat("City exposed metal rebar",new Color(.18f,.17f,.15f));
            cream=IPArt.Mat("City faded road paint",new Color(.60f,.55f,.40f));
            rust=IPArt.Mat("City rusted transport",new Color(.22f,.095f,.045f));
            amber=IPArt.Mat("City burning amber",new Color(1,.23f,.035f),3f);
            cyan=IPArt.Mat("City emergency cyan",new Color(.13f,.67f,.77f),2f);
            purple=IPArt.Mat("City nest violet membrane",new Color(.48f,.065f,1f),3f);
            flesh=IPArt.Mat("City infected flesh",new Color(.43f,.14f,.105f));flesh.SetFloat("_Metallic",0);flesh.SetFloat("_Smoothness",.46f);flesh.SetFloat("_CoatMask",.24f);
            fleshDark=IPArt.Mat("City infected dark flesh",new Color(.21f,.044f,.034f));fleshDark.SetFloat("_Metallic",0);fleshDark.SetFloat("_Smoothness",.38f);
            fleshLight=IPArt.Mat("City sinew flesh",new Color(.57f,.25f,.17f));fleshLight.SetFloat("_Metallic",0);fleshLight.SetFloat("_Smoothness",.36f);
            bone=IPArt.Mat("City old ivory bone",new Color(.62f,.53f,.34f));bone.SetFloat("_Metallic",0);bone.SetFloat("_Smoothness",.25f);
            vein=IPArt.Mat("City organic veins",new Color(.21f,.061f,.035f));vein.SetFloat("_Metallic",0);vein.SetFloat("_Smoothness",.5f);
            blister=IPArt.Mat("City amber cyst enamel",new Color(.69f,.37f,.055f));blister.SetFloat("_Metallic",0);blister.SetFloat("_Smoothness",.6f);
            glass=IPArt.Mat("City broken blue glass",new Color(.18f,.29f,.30f));glass.SetFloat("_Metallic",.45f);glass.SetFloat("_Smoothness",.7f);
        }
        static Transform Group(string name,Transform parent)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.isStatic=true;return go.transform;}
        static void ColliderBox(string name,Transform parent,Vector3 centre,Vector3 size,Vector3 euler=default)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=centre;go.transform.localEulerAngles=euler;go.AddComponent<BoxCollider>().size=size;go.isStatic=true;}
        static void Solid(IPCityArt art,string name,Transform parent,Vector3 centre,Vector3 size,Material mat,Vector3 euler=default)
        {art.Box(centre,size,mat,euler);ColliderBox(name,parent,centre,size,euler);}

        static void Blockout(Transform p)
        {
            Transform collision=Group("01 | Authored collision and circulation",p);var art=new IPCityArt(collision,"Ground and parking structure");
            Solid(art,"Continuous boulevard foundation",collision,new Vector3(0,-.6f,3),new Vector3(94,1.2f,96),asphalt);
            // The playable footprint is intentionally continuous: molten cracks and broken edges
            // are dressed beyond the main routes, without hidden holes in the dash teaching lane.
            Solid(art,"Western city boundary",collision,new Vector3(-46.5f,7,3),new Vector3(1.5f,14,96),stone);
            Solid(art,"Eastern city boundary",collision,new Vector3(46.5f,7,3),new Vector3(1.5f,14,96),stone);
            Solid(art,"Southern quarantine wall",collision,new Vector3(0,3,-44.5f),new Vector3(94,6,2),stone);
            Solid(art,"Northern collapsed city boundary",collision,new Vector3(0,7,50),new Vector3(94,14,2),stone);
            // 3.5m high parking route, 12m long ramps (16.3 degrees), no compulsory jumping.
            Solid(art,"Parking deck south",collision,new Vector3(-16,3.28f,-2),new Vector3(9, .44f,10),concrete);
            Solid(art,"Parking deck north",collision,new Vector3(-16,3.28f,12),new Vector3(9,.44f,10),concreteLight);
            Ramp("Parking south ramp",collision,-16,-19,-7,4,3.5f,concrete);
            Ramp("Parking north return ramp",collision,-16,29,17,4,3.5f,concrete);
            for(int side=-1;side<=1;side+=2)for(int z=-5;z<=15;z+=10)
                Solid(art,"Parking load column",collision,new Vector3(-16+side*3.9f,1.5f,z),new Vector3(.62f,3,.72f),concreteLight);
            Solid(art,"Nest rear base",collision,new Vector3(0,1.1f,30),new Vector3(15,2.2f,14),stone);
            art.Finish();
        }
        static void Ramp(string name,Transform parent,float x,float z0,float z1,float width,float height,Material mat)
        {
            float h=width*.5f;Vector3[] v={new Vector3(-h,0,z0),new Vector3(h,0,z0),new Vector3(-h,height,z1),new Vector3(h,height,z1),new Vector3(-h,-.2f,z0),new Vector3(h,-.2f,z0),new Vector3(-h,-.2f,z1),new Vector3(h,-.2f,z1)};
            int[] t={0,2,1,1,2,3,4,5,6,5,7,6,0,4,2,2,4,6,1,3,5,3,7,5,2,6,3,3,6,7,0,1,4,1,5,4};
            if(z1<z0)for(int i=0;i<t.Length;i+=3){int a=t[i+1];t[i+1]=t[i+2];t[i+2]=a;}
            var mesh=new Mesh{name=name};mesh.vertices=v;mesh.triangles=t;mesh.RecalculateNormals();mesh.RecalculateBounds();
            var go=new GameObject(name);go.transform.SetParent(parent,false);go.transform.localPosition=new Vector3(x,0,0);go.AddComponent<MeshFilter>().sharedMesh=mesh;go.AddComponent<MeshRenderer>().sharedMaterial=mat;go.AddComponent<MeshCollider>().sharedMesh=mesh;go.isStatic=true;
        }

        static void Streets(Transform p)
        {
            var root=Group("02 | Boulevard and cross streets",p);var a=new IPCityArt(root,"City road surface dressing");
            for(int side=-1;side<=1;side+=2)
            {
                a.Box(new Vector3(side*12.9f,.055f,-14),new Vector3(3.6f,.11f,58),concrete);
                a.Box(new Vector3(side*27.2f,.055f,2),new Vector3(2.5f,.11f,76),concrete);
                a.Box(new Vector3(side*11,.065f,-16),new Vector3(.18f,.13f,53),concreteLight);
                for(int z=-38;z<=8;z+=6)a.Box(new Vector3(side*.29f,.012f,z),new Vector3(.13f,.025f,2.6f),cream);
                for(int x=-8;x<=8;x+=2)a.Box(new Vector3(x,.017f,10),new Vector3(1.1f,.03f,3.5f),cream);
                for(int z=-34;z<=16;z+=10)a.Box(new Vector3(side*21.3f,.012f,z),new Vector3(.10f,.025f,2),cream);
                // Emergency light gives a cool secondary path beneath the parking structure.
                for(int z=-4;z<=12;z+=8)a.Box(new Vector3(-16,2.97f,z),new Vector3(5.8f,.08f,.13f),cyan);
            }
            // Fissures remain off the circulation loop; their broken lips conceal the continuous foundation.
            for(int i=0;i<9;i++)
            {
                float z=19+i*2.6f,x=-9.8f+Mathf.Sin(i*.83f)*.7f;
                a.Box(new Vector3(x,.055f,z),new Vector3(1.6f,.08f,2.8f),black,new Vector3(0,i*7f,0));
                a.Box(new Vector3(x,.095f,z),new Vector3(.65f,.04f,2.5f),amber,new Vector3(0,i*7f,0));
                a.Box(new Vector3(x-.95f,.14f,z),new Vector3(.7f,.28f,2.9f),stone,new Vector3(0,-6f,11f));
            }
            a.Finish();
        }

        static void Buildings(Transform p)
        {
            Building(p,"03A | Western civic tower",new Vector3(-36,0,-17),new Vector3(18,30,21),1,6);
            Building(p,"03B | Eastern office ruins",new Vector3(36,0,-20),new Vector3(17,36,22),-1,8);
            Building(p,"03C | Infected hotel",new Vector3(36,0,15),new Vector3(18,29,25),-1,7);
            Building(p,"03D | Collapsed northern block",new Vector3(-35,0,24),new Vector3(18,23,26),1,5);
            var root=Group("03E | Parking facade and interiors",p);var a=new IPCityArt(root,"Ruined open parking");
            for(int z=-7;z<=17;z+=6)
            {
                a.Box(new Vector3(-20.7f,3.68f,z),new Vector3(.42f,.34f,3.6f),concreteLight,new Vector3(0,0,z==5?7f:0));
                a.Box(new Vector3(-11.3f,3.68f,z),new Vector3(.32f,.34f,3.5f),stone);
                for(int y=1;y<=2;y++)a.Box(new Vector3(-20.7f,y+.15f,z),new Vector3(.08f,.055f,4.5f),metal);
            }
            for(int i=0;i<8;i++)
            {
                float x=-20+i*.45f;
                a.Curve(new Vector3(x,3.5f,2.9f),new Vector3(x,3.55f,4),new Vector3(x+.2f,3.1f,4.9f),new Vector3(x+.25f,2.4f,5.3f),.026f,.021f,metal,5,5);
            }
            a.Box(new Vector3(-20.9f,2.25f,-3),new Vector3(.14f,1.2f,4.8f),black);
            Text(a,"PARK",new Vector3(-20.99f,2.0f,-5),.16f,cyan,Quaternion.Euler(0,90,0));
            a.Box(new Vector3(-16,3.55f,-3),new Vector3(2,.05f,3),rust,new Vector3(0,17,0));
            a.Finish();
        }
        static void Building(Transform parent,string label,Vector3 origin,Vector3 size,int inward,int floors)
        {
            var root=Group(label,parent);var a=new IPCityArt(root,label);float face=origin.x+inward*size.x*.5f;
            Solid(a,label+" structural mass",root,origin+Vector3.up*size.y*.5f,size,stone);
            for(int floor=0;floor<floors;floor++)
            {
                float y=1.6f+floor*3.7f;
                a.Box(new Vector3(face+inward*.13f,y-1.45f,origin.z),new Vector3(.44f,.30f,size.z+.3f),concreteLight);
                for(int bay=0;bay<5;bay++)
                {
                    float z=origin.z-size.z*.5f+2.25f+bay*(size.z-4.5f)/4f;
                    bool broken=(floor+bay*3)%7<2;
                    a.Box(new Vector3(face+inward*.15f,y,z),new Vector3(.13f,2.35f,2.8f),broken?black:window);
                    a.Box(new Vector3(face+inward*.28f,y,z-1.48f),new Vector3(.32f,2.9f,.28f),concrete);
                    a.Box(new Vector3(face+inward*.22f,y+1.37f,z),new Vector3(.27f,.16f,3),concreteLight);
                    if(broken)
                    {
                        a.Box(new Vector3(face+inward*.32f,y-.9f,z-.75f),new Vector3(.07f,.75f,1.25f),glass,new Vector3(0,0,-9f));
                        a.Box(new Vector3(face+inward*.35f,y-.3f,z+.8f),new Vector3(.07f,1.7f,.16f),metal,new Vector3(inward*4,0,0));
                    }
                }
            }
            // Alternating sections are missing from the parapet, exposing bent reinforcement.
            for(int i=0;i<6;i++)
            {
                float z=origin.z-size.z*.5f+2+i*(size.z-4)/5f;
                a.Box(new Vector3(face,size.y-.25f,z),new Vector3(1.3f,(i%3==0?.8f:1.8f),2.5f),concrete,new Vector3(0,0,i%2==0?4:-5));
                if(i%2==0)a.Curve(new Vector3(face+inward*.3f,size.y,z),new Vector3(face+inward*.7f,size.y+1,z),new Vector3(face+inward*1.6f,size.y+.8f,z+.2f),new Vector3(face+inward*1.9f,size.y+.15f,z+.25f),.045f,.03f,metal,5,5);
            }
            a.Box(new Vector3(face+inward*.55f,4.5f,origin.z),new Vector3(.32f,1.6f,10),black);
            Text(a,label.Contains("hotel")?"HOTEL":label.Contains("civic")?"CIVIC":"C14",new Vector3(face+inward*.75f,4.0f,origin.z-4),.23f,cream,Quaternion.Euler(0,inward==1?-90:90,0));
            a.Finish();
        }

        static void Nest(Transform p)
        {
            var root=Group("04 | The Wound - living city heart",p);var a=new IPCityArt(root,"Living nest structure");
            a.Lobe(new Vector3(0,9.5f,30),new Vector3(8.9f,10.2f,7.4f),flesh,3,24,18,new Vector3(0,-8,-5));
            a.Lobe(new Vector3(-6.9f,5.4f,28),new Vector3(4.1f,6.8f,6.2f),fleshDark,11,18,13,new Vector3(-4,0,-22));
            a.Lobe(new Vector3(6.4f,7.2f,30),new Vector3(4.7f,8.4f,6),fleshLight,7,18,14,new Vector3(0,0,21));
            // A huge dark throat remains readable as an opening from the entry boulevard.
            a.Disc(new Vector3(0,5.2f,20.5f),4.0f,4.8f,black);
            a.Disc(new Vector3(0,5.2f,20.38f),2.7f,3.55f,purple);
            a.Disc(new Vector3(0,5.2f,20.30f),1.95f,2.9f,black);
            for(int i=0;i<27;i++)
            {
                float angle=i*Mathf.PI*2f/27f;float x=Mathf.Cos(angle)*4.1f,y=5.2f+Mathf.Sin(angle)*4.9f;
                a.Lobe(new Vector3(x,y,20.3f),new Vector3(1.05f,.80f,.85f),i%3==0?fleshLight:flesh,angle*3,10,7,new Vector3(0,0,angle*Mathf.Rad2Deg));
                Vector3 basePoint=new Vector3(x*.97f,y,19.9f);Vector3 tip=new Vector3(x*.70f,5.2f+(y-5.2f)*.71f,19.2f-(i%3)*.14f);
                a.Curve(basePoint,Vector3.Lerp(basePoint,tip,.38f)+Vector3.forward*.1f,Vector3.Lerp(basePoint,tip,.8f),tip,.23f,.025f,bone,5,7);
            }
            for(int side=-1;side<=1;side+=2)
            {
                for(int rib=0;rib<7;rib++)
                {
                    float y=4.2f+rib*1.7f;
                    a.Curve(new Vector3(side*.9f,y+.25f,22.7f),new Vector3(side*4,y+1.5f,20.4f),new Vector3(side*8.5f,y+.8f,23),new Vector3(side*(9.3f-rib*.42f),y-1.4f,27.7f),.28f,.12f,bone,11,8);
                    a.Curve(new Vector3(side*.7f,y-.2f,23.0f),new Vector3(side*4.2f,y+.3f,21.8f),new Vector3(side*8,y,24),new Vector3(side*9,y-1.3f,29.0f),.52f,.25f,fleshLight,11,9,true);
                }
                a.Curve(new Vector3(side*3.7f,17,29),new Vector3(side*7,22,28),new Vector3(side*6.4f,25.5f,25),new Vector3(side*4.5f,27.5f,24),1.1f,.06f,bone,15,10);
                a.Curve(new Vector3(side*8.5f,13,30),new Vector3(side*13,16,29),new Vector3(side*18,13,21),new Vector3(side*30,15.5f,20),1.2f,.25f,flesh,22,11,true);
                a.Curve(new Vector3(side*7.8f,10,29),new Vector3(side*12,11,24),new Vector3(side*17,8.5f,18),new Vector3(side*24,7,15),.82f,.15f,fleshDark,20,10,true);
                a.Curve(new Vector3(side*8,2.6f,28),new Vector3(side*14,1.9f,24),new Vector3(side*13,.4f,15),new Vector3(side*14,.2f,13),1.0f,.12f,flesh,17,10,true);
                // Veins climb the hotel and civic walls rather than floating across the play lane.
                for(int branch=0;branch<4;branch++)
                {
                    float z=13+branch*4.7f;
                    a.Curve(new Vector3(side*27.6f,.2f,z),new Vector3(side*26.6f,5,z-1),new Vector3(side*28.2f,12,z+1.4f),new Vector3(side*27.8f,20-branch*2,z+2),.7f,.12f,flesh,16,9,true);
                    a.Curve(new Vector3(side*27.3f,5.7f,z),new Vector3(side*26.9f,7.8f,z-2),new Vector3(side*27.4f,9.3f,z-4),new Vector3(side*27.6f,10.2f,z-5),.19f,.035f,vein,9,7);
                    a.Lobe(new Vector3(side*27.2f,4.5f+branch*1.4f,z),new Vector3(.7f,1.05f,.83f),fleshLight,branch+side*3,10,8);
                    a.Lobe(new Vector3(side*26.65f,4.5f+branch*1.4f,z-.12f),new Vector3(.32f,.49f,.35f),blister,branch*3,9,6);
                }
            }
            for(int i=0;i<24;i++)
            {
                float angle=i*2.399963f;float y=3.8f+(i%7)*1.9f;float x=Mathf.Sin(angle)*(6.9f-y*.13f);float z=22.5f+Mathf.Cos(angle)*.6f;
                if(Mathf.Abs(x)<3.8f&&y<10)continue;
                a.Lobe(new Vector3(x,y,z),new Vector3(.48f,.65f,.43f),blister,i,9,7);
                a.Curve(new Vector3(x,y-.5f,z+.15f),new Vector3(x+.5f,y,z-.1f),new Vector3(x+.3f,y+.7f,z+.1f),new Vector3(x-.1f,y+1,z+.3f),.06f,.025f,vein,7,6);
            }
            for(int i=0;i<10;i++)
            {
                float x=-11+i*2.4f;float z=37+(i%3)*1.2f;
                a.Curve(new Vector3(x,1,z),new Vector3(x-.5f,5,z),new Vector3(x*.8f,8+(i%4),z-1),new Vector3(x*.7f,10+(i%4),z-3),.70f,.035f,bone,10,8);
            }
            a.Finish();
        }

        static void StreetFurniture(Transform p)
        {
            var root=Group("05 | Abandoned city and infection",p);var a=new IPCityArt(root,"Street debris and vehicles");
            Wreck(a,root,new Vector3(-8.9f,0,-11),-18,false);Wreck(a,root,new Vector3(8.5f,0,-1),24,false);
            Wreck(a,root,new Vector3(26,0,-13),-6,false);Wreck(a,root,new Vector3(-25.8f,0,2),9,true);
            for(int side=-1;side<=1;side+=2)
            {
                for(int z=-30;z<=30;z+=15)
                {
                    a.Curve(new Vector3(side*27.0f,0,z),new Vector3(side*27,4,z),new Vector3(side*27,7,z),new Vector3(side*25.5f,7.3f,z),.075f,.055f,metal,6,7);
                    a.Box(new Vector3(side*25.3f,7.25f,z),new Vector3(1.6f,.13f,.35f),side==-1?cyan:amber);
                    a.Box(new Vector3(side*28,.15f,z+4),new Vector3(.9f,.3f,1.3f),stone,new Vector3(7,side*13,6));
                }
                for(int i=0;i<18;i++)
                {
                    float z=-37+i*4.5f,x=side*(29.2f+(i%3)*.8f);
                    a.Box(new Vector3(x,.12f+(i%3)*.04f,z),new Vector3(.8f+(i%3)*.4f,.2f,.55f),i%2==0?concrete:stone,new Vector3(i%3*7,i*31,side*9));
                    if(i%3==0)a.Curve(new Vector3(x,.22f,z),new Vector3(x+.3f,.5f,z+.2f),new Vector3(x+.7f,.4f,z-.3f),new Vector3(x+1,.05f,z-.4f),.027f,.016f,metal,4,5);
                }
                for(int i=0;i<7;i++)
                {
                    float x=side*(12+i*.7f),z=20+i*2.2f;
                    a.Lobe(new Vector3(x,.34f,z),new Vector3(1.35f,.68f,1.8f),i%2==0?flesh:fleshDark,i+side*2,11,7);
                    a.Curve(new Vector3(x,0,z-1.5f),new Vector3(x+side*.5f,.35f,z-.7f),new Vector3(x-side*.2f,.2f,z+1.2f),new Vector3(x-side*.4f,.1f,z+2),.17f,.035f,vein,8,6);
                }
            }
            // Low broken concrete cover leaves six metres of lateral dodge space around each piece.
            Solid(a,"Crossroads western cover",root,new Vector3(-7, .68f,6),new Vector3(3.2f,1.36f,1.25f),concrete,new Vector3(0,-13,0));
            Solid(a,"Crossroads eastern cover",root,new Vector3(9,.58f,-15),new Vector3(2.5f,1.16f,1.3f),stone,new Vector3(0,18,0));
            for(int i=0;i<9;i++)a.Box(new Vector3(-9+i*.4f,.13f,6.8f),new Vector3(.55f,.21f,.45f),concreteLight,new Vector3(3,i*17,8));
            a.Box(new Vector3(-12,1.65f,-29),new Vector3(.22f,3.3f,.22f),metal);
            a.Box(new Vector3(-12,3.2f,-29),new Vector3(5.8f,1.45f,.22f),black);
            Text(a,"C14",new Vector3(-14.3f,2.8f,-29.15f),.18f,cyan,Quaternion.identity);
            a.Box(new Vector3(0,.035f,-37.8f),new Vector3(6,.05f,.12f),cyan);
            a.Finish();
        }
        static void Wreck(IPCityArt a,Transform root,Vector3 p,float angle,bool bus)
        {
            Quaternion q=Quaternion.Euler(0,angle,0);Vector3 P(Vector3 v)=>p+q*v;
            Vector3 shell=bus?new Vector3(2.6f,1.8f,6.5f):new Vector3(2.1f,.8f,4.4f);
            Solid(a,bus?"Burned transit bus":"Burned city vehicle",root,P(new Vector3(0,shell.y*.5f+.25f,0)),shell,rust,new Vector3(0,angle,bus?-3:0));
            a.Box(P(new Vector3(0,bus?2.25f:1.3f,-.3f)),bus?new Vector3(2.3f,.8f,5.8f):new Vector3(1.6f,.85f,2.2f),black,new Vector3(0,angle,0));
            a.Box(P(new Vector3(0,bus?2.7f:1.75f,-.3f)),bus?new Vector3(2.5f,.14f,6):new Vector3(1.8f,.13f,2.3f),metal,new Vector3(0,angle,0));
            for(int s=-1;s<=1;s+=2)for(int z=-1;z<=1;z+=2)a.Lobe(P(new Vector3(s*(bus?1.3f:1.05f),.44f,z*(bus?2.1f:1.35f))),new Vector3(.24f,.44f,.43f),black,z+s,9,6);
            a.Box(P(new Vector3(0,.8f,bus?3.3f:2.3f)),new Vector3(bus?2.2f:1.8f,.20f,.12f),metal,new Vector3(0,angle,0));
            for(int i=0;i<3;i++)a.Curve(P(new Vector3(-.6f+i*.5f,.8f,-1.2f)),P(new Vector3(-.8f+i*.4f,1.6f,-1.4f)),P(new Vector3(-.9f+i*.5f,2,-1.1f)),P(new Vector3(-.7f+i*.5f,2.7f,-.9f)),.17f,.025f,amber,6,6);
        }
        static void Skyline(Transform p)
        {
            var root=Group("06 | Broken metropolitan skyline",p);var a=new IPCityArt(root,"Distant city silhouettes");
            for(int side=-1;side<=1;side+=2)for(int i=0;i<5;i++)
            {
                float height=31+i%3*10,x=side*(51+i%2*11),z=-25+i*20;
                a.Box(new Vector3(x,height*.5f,z),new Vector3(12,height,14),stone,new Vector3(0,side*i*5,side*(i==3?6:0)));
                a.Box(new Vector3(x,height+1,z),new Vector3(8,2,10),black);
                for(int y=6;y<height;y+=5)a.Box(new Vector3(x-side*6.1f,y,z),new Vector3(.13f,.40f,11),black);
                if(i==3)a.Curve(new Vector3(x,0,z),new Vector3(x+side*3,12,z-4),new Vector3(x-side*4,27,z-1),new Vector3(x,40,z+3),1.6f,.07f,bone,18,10);
            }
            // A canted derelict skyscraper frames the nest, while a fiery corona marks the skyline.
            a.Box(new Vector3(17,24,54),new Vector3(12,48,13),black,new Vector3(0,-14,12));
            var sunRim=IPArt.Mat("City solar corona",new Color(1f,.54f,.085f),9f);
            var sunBody=IPArt.Mat("City burning solar disc",new Color(1f,.72f,.20f),10f);
            var sunCore=IPArt.Mat("City solar white hot core",new Color(1f,.88f,.47f),8f);
            a.Disc(new Vector3(-2,39,57.18f),9.8f,9.8f,sunRim,64);
            a.Disc(new Vector3(-2,39,57.12f),9.1f,9.1f,sunBody,64);
            a.Disc(new Vector3(-2.5f,39.4f,57.06f),8.2f,8.2f,sunCore,64);
            var ring=new Vector3[65];var radii=new float[65];for(int i=0;i<ring.Length;i++){float t=i*Mathf.PI*2f/(ring.Length-1);ring[i]=new Vector3(-2+Mathf.Cos(t)*10.1f,39+Mathf.Sin(t)*10.1f,57);radii[i]=.33f+(i%3)*.065f;}a.Tube(ring,radii,sunBody,8);
            for(int i=0;i<28;i++)
            {
                float t=i*Mathf.PI*2f/28f;Vector3 radial=new Vector3(Mathf.Cos(t),Mathf.Sin(t),0);
                Vector3 start=new Vector3(-2,39,57)+radial*9.85f,end=new Vector3(-2,39,57)+radial*(11.0f+(i%3)*.24f);
                a.Curve(start,start+radial*.5f+new Vector3(-radial.y,radial.x,0)*.35f,end,end,.18f,.015f,sunRim,4,6);
            }
            a.Finish();
        }
        static void ForegroundInfection(Transform p)
        {
            var root=Group("07 | Infestation consuming the streets",p);var a=new IPCityArt(root,"Foreground infected district");
            // The corruption is visible from the arrival point, not confined to the far landmark.
            // Every lobe is outside the authored walking loop; decoration never adds colliders.
            for(int side=-1;side<=1;side+=2)
            {
                for(int patch=0;patch<3;patch++)
                {
                    float z=-18+patch*12.1f+(side==1?1.6f:0),height=5.7f+patch*.7f;
                    Vector3 centre=new Vector3(side*26.5f,height,z);
                    a.Lobe(centre,new Vector3(1.25f,height-1.4f,3.6f),flesh,patch+side*4,20,14,new Vector3(side*7,side*4,patch%2==0?side*9:-side*6));
                    a.Lobe(centre+new Vector3(-side*.55f,-2.3f,1.0f),new Vector3(1.05f,2.9f,2.35f),fleshDark,13+patch,16,12,new Vector3(0,0,side*13));
                    a.Lobe(centre+new Vector3(-side*.6f,1.4f,-.85f),new Vector3(.95f,3.3f,1.8f),fleshLight,19+patch,16,11,new Vector3(side*11,0,-side*14));
                    // Braided striations and ribs cut across the remaining window grid.
                    for(int strand=0;strand<5;strand++)
                    {
                        float along=z-2.8f+strand*1.3f;
                        a.Curve(new Vector3(side*26.1f,.15f,along-1),new Vector3(side*24.9f,3.1f,along+.5f),new Vector3(side*25.6f,8.6f,along-1.1f),new Vector3(side*26.7f,11.5f-patch*.6f,along+.25f),.34f,.055f,strand%2==0?fleshLight:vein,14,8,true);
                    }
                    for(int rib=0;rib<5;rib++)
                    {
                        float y=2.0f+rib*1.7f;
                        a.Curve(new Vector3(side*26.5f,y,z-2.4f),new Vector3(side*24.9f,y+.9f,z-.7f),new Vector3(side*25.0f,y+.35f,z+2.4f),new Vector3(side*26.7f,y-.7f,z+3.2f),.16f,.045f,bone,10,7);
                    }
                    for(int cyst=0;cyst<6;cyst++)
                    {
                        Vector3 point=centre+new Vector3(-side*(1.0f+(cyst%2)*.17f),-2.8f+(cyst%3)*1.8f,-1.6f+(cyst/3)*2.8f);
                        a.Lobe(point,new Vector3(.44f,.68f,.56f),blister,cyst+patch*5,10,7);
                        a.Curve(point+Vector3.down*.6f,point+new Vector3(-side*.22f,.2f,-.8f),point+new Vector3(-side*.12f,.7f,-1.0f),point+new Vector3(side*.2f,1.2f,-.8f),.09f,.028f,vein,7,6);
                    }
                    a.Curve(centre+new Vector3(0,3.2f,2.5f),centre+new Vector3(-side*.7f,5.7f,2.6f),centre+new Vector3(-side*1.7f,7.3f,2.2f),centre+new Vector3(-side*2.1f,7.9f,1.2f),.4f,.035f,bone,10,8);
                    // A peeled slab and hanging reinforcement make the intact facade read as damaged.
                    a.Box(new Vector3(side*26.6f,4.1f,z+4.5f),new Vector3(.48f,2.7f,3.5f),concreteLight,new Vector3(side*7,0,side*29));
                    for(int wire=0;wire<4;wire++)
                        a.Curve(new Vector3(side*26.4f,5.7f,z+3.3f+wire*.6f),new Vector3(side*25.7f,5.2f,z+3.1f+wire*.6f),new Vector3(side*25.5f,3.6f,z+3.7f+wire*.6f),new Vector3(side*25.9f,2.5f,z+3.8f+wire*.6f),.035f,.022f,metal,6,5);
                }
                foreach(float z in new[]{-17f,-7f,0f,18f})
                {
                    // Deliberate gaps around z=-23 and z=10 preserve both cross streets.
                    float x=side*11.1f;
                    a.Lobe(new Vector3(x,.43f,z),new Vector3(1.15f,.8f,2.7f),flesh,side+z,14,9);
                    a.Lobe(new Vector3(x+side*.4f,1.18f,z+.7f),new Vector3(.85f,1.7f,1.7f),fleshDark,z,14,10,new Vector3(side*17,0,side*16));
                    a.Curve(new Vector3(x-side*.8f,.12f,z-2.2f),new Vector3(x-side*1.4f,.85f,z-.3f),new Vector3(x+side*.3f,1.2f,z+1.5f),new Vector3(x+side*.9f,.2f,z+2.7f),.30f,.08f,fleshLight,12,8,true);
                    a.Curve(new Vector3(x,.5f,z),new Vector3(x-side*.3f,2.0f,z-.1f),new Vector3(x-side*.9f,3.1f,z-.7f),new Vector3(x-side*1.0f,3.5f,z-1.3f),.25f,.025f,bone,9,7);
                }
                for(int i=0;i<16;i++)
                {
                    float z=-34+i*2.35f,x=side*(5.5f+(i%4)*1.15f);
                    // Shallow buckled slabs, ragged dark road scars and scattered aggregate.
                    a.Lobe(new Vector3(x,.012f,z),new Vector3(.8f+(i%3)*.35f,.024f,.60f),i%4==0?fleshDark:black,i,10,5);
                    a.Box(new Vector3(x+side*.45f,.055f,z+.45f),new Vector3(.7f+(i%3)*.2f,.10f,.8f),concrete,new Vector3(0,i*23,side*4));
                    for(int chip=0;chip<3;chip++)a.Box(new Vector3(x-side*.3f+chip*.27f,.045f,z-.45f-chip*.21f),new Vector3(.15f,.09f,.21f),stone,new Vector3(chip*4,i*37,chip*9));
                }
            }
            // The parking interior is being swallowed too; its ramp and deck remain clear.
            a.Lobe(new Vector3(-11.4f,1.6f,-1.0f),new Vector3(1.25f,1.9f,3.5f),flesh,8,18,12,new Vector3(0,12,-14));
            for(int i=0;i<5;i++)a.Curve(new Vector3(-11.6f,.1f,-3.7f+i*1.2f),new Vector3(-10.9f,1.3f,-2.6f+i*.9f),new Vector3(-11.2f,3.8f,-3.3f+i*1.0f),new Vector3(-12.4f,4.1f,-3.2f+i*1.2f),.22f,.05f,fleshLight,9,7,true);
            a.Finish();
        }
        static void Text(IPCityArt a,string text,Vector3 origin,float scale,Material mat,Quaternion rotation)
        {
            string[] font={"011101000110001100011000101110","111101000111110100011000111110","011111000010000100001000001111","111101000110001100011000111110","111111000011110100001000011111","111111000011110100001000010000","011111000010111100011000101111","100011000111111100011000110001","111110010000100001000010011111","001110001000010000101001001100","100011001011100100101000110001","100001000010000100001000011111","100011101110101100011000110001","100011100110101100111000110001","011101000110001100011000101110","111101000110001111101000010000","011101000110001101011001001101","111101000110001111101001010001","011111000001110000010000111110","111110010000100001000010000100","100011000110001100011000101110","100011000110001010100101000100","100011000110001101011101110001","100010101000100010101000110001","100011000101010001000010000100","111110001000100010001000011111"};
            for(int k=0;k<text.Length;k++)
            {
                char c=text[k];string glyph=c>='A'&&c<='Z'?font[c-'A']:c=='1'?"001000110000100001000010001110":c=='4'?"100101001011111000100001000010":null;if(glyph==null)continue;
                for(int y=0;y<6;y++)for(int x=0;x<5;x++)if(glyph[y*5+x]=='1')
                    a.Box(origin+rotation*new Vector3((k*6+x)*scale,(5-y)*scale,0),new Vector3(scale*.88f,scale*.88f,.035f),mat,rotation.eulerAngles);
            }
        }
    }
}
