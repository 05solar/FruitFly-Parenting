using System;
using System.Linq;
using UnityEditor;
using UnityEngine;
using Object=UnityEngine.Object;

namespace FruitFlyParenting.Editor
{
    public static partial class RoomArtSetup
    {
        // Each activity owns its composition. Shared small props do not dictate the main furniture.
        static GameObject RoleAsset(string asset,Transform parent,Vector3 at,float width,string name=null,float yaw=180)
        {
            var source=AssetDatabase.LoadAssetAtPath<GameObject>(DetailedSource+asset+"/"+asset+".obj");
            if(source==null)throw new InvalidOperationException("Missing role asset: "+asset);
            var root=new GameObject(name??asset);root.transform.SetParent(parent,false);
            if(asset=="wooden_display_shelves_01")yaw=-90;
            var model=Object.Instantiate(source,root.transform,false);model.transform.localRotation=Quaternion.Euler(0,yaw,0);
            var bounds=Bounds(root);model.transform.localScale*=width/Mathf.Max(bounds.size.x,bounds.size.z);
            bounds=Bounds(root);model.transform.position-=new Vector3(bounds.center.x,bounds.min.y,bounds.center.z)-root.transform.position;
            root.transform.localPosition=at;return root;
        }
        static Transform Assembly(Transform parent,string name)
        {var go=new GameObject(name);go.transform.SetParent(parent,false);return go.transform;}
        public static float RoleSeatFraction(string source)
        {
            if(source.Contains("WoodenChair_01"))return .29f;
            if(source.Contains("SchoolChair"))return .51f;
            if(source.Contains("mid_century"))return .43f;
            if(source.Contains("metal_stool") || source.Contains("folding_wooden_stool"))return .99f;
            if(source.Contains("wooden_stool"))return .98f;
            if(source.Contains("ArmChair"))return .46f;
            if(source.Contains("GreenChair"))return .42f;
            if(source.Contains("painted_wooden_chair_01"))return .47f;
            return .46f;
        }
        static GameObject RoleSeat(Transform parent,GameObject table,string asset,float x=0,bool behind=false)
        {
            var seat=RoleAsset(asset,parent,Vector3.zero,.35f,"chairDesk");
            float height=Top(table)-table.transform.position.y;
            seat.transform.localScale*=height*.6f/(Bounds(seat).size.y*RoleSeatFraction(asset));
            seat.transform.localRotation=Quaternion.Euler(0,behind ? 0:180,0);
            var tb=Bounds(table);var sb=Bounds(seat);
            seat.transform.position=new Vector3(table.transform.position.x+x,parent.position.y,behind ? tb.max.z+sb.size.z*.5f-.035f:tb.min.z-sb.size.z*.5f+.035f);
            return seat;
        }
        static GameObject RoleTable(Transform parent,string asset,string seat,float width=1,bool dining=false)
        {
            var table=RoleAsset(asset,parent,new Vector3(0,0,.12f),width,dining ? "table":"desk");
            if(!dining)RoleSeat(parent,table,seat);
            else foreach(float side in new[]{-1f,1f})
            {
                var chair=RoleSeat(parent,table,seat);chair.transform.localRotation=Quaternion.Euler(0,side*90,0);
                var tb=Bounds(table);var cb=Bounds(chair);
                chair.transform.position=new Vector3(tb.center.x+side*(tb.extents.x+cb.extents.x-.035f),parent.position.y,tb.center.z);
            }
            return table;
        }
        static void Books(Transform parent,Vector3 at,float width=.3f)=>RoleAsset("book_encyclopedia_set_01",parent,at,width);
        static void DeskLamp(Transform parent,Vector3 at)=>RoleAsset("desk_lamp_arm_01",parent,at,.23f);
        static void Screen(Transform parent,Vector3 at,float width=.44f,bool tablet=false)
        {
            var frame=Rounded(parent,tablet ? "Tablet with stand":"Monitor",at,new Vector3(width,width*.66f,.045f),.015f,"InteriorCharcoal");
            frame.transform.localRotation=Quaternion.Euler(tablet ? 18:0,0,0);
            Rounded(frame.transform,"Display",new Vector3(0,0,-.025f),new Vector3(width-.025f,width*.66f-.025f,.009f),.004f,"CoolGlow");
            if(!tablet){Rounded(parent,"Monitor riser",at+Vector3.down*width*.38f,new Vector3(.055f,.12f,.05f),.012f,"DetailedBrass");Rounded(parent,"Monitor foot",at+Vector3.down*width*.5f,new Vector3(.23f,.018f,.15f),.008f,"InteriorCharcoal");}
        }
        static void PlaceSettings(Transform t,GameObject table,bool birthday)
        {
            float y=Top(table);
            foreach(float x in new[]{-.23f,.23f})
            {
                Shape(t,"Dinner plate",PrimitiveType.Cylinder,new Vector3(x,y+.012f,.08f),new Vector3(.19f,.012f,.19f),"DetailedCeramic");
                Shape(t,"Drinking glass",PrimitiveType.Cylinder,new Vector3(x,y+.06f,.24f),new Vector3(.06f,.06f,.06f),"DetailedCeramic");
                Rounded(t,"Folded napkin",new Vector3(x,y+.014f,-.1f),new Vector3(.12f,.018f,.16f),.006f,"InteriorLinen");
            }
            if(birthday)Prop("Cake",t,new Vector3(0,y,.12f),.26f);
        }
        static void RoleActivity(Transform t,string id)
        {
            GameObject table;float y;
            switch(id)
            {
                case "infant_bed":
                    SoftFurniture("bedSingle",t,Vector3.zero,1.05f);
                    foreach(float x in new[]{-.26f,.26f}){Rounded(t,"Cot rail",new Vector3(x,.4f,0),new Vector3(.035f,.055f,.96f),.016f,"InteriorOak");for(int i=0;i<7;i++)Rounded(t,"Cot spindle",new Vector3(x,.29f,-.4f+i*.133f),new Vector3(.018f,.22f,.018f),.008f,"InteriorOak");}
                    Model("bear",t,new Vector3(.08f,.33f,.25f),.16f);break;
                case "infant_hug":
                    RoleAsset("Rockingchair_01",t,Vector3.zero,.82f);SoftFurniture("pillowBlue",t,new Vector3(0,.43f,-.02f),.25f);break;
                case "infant_book": FrontBookRack(t);break;
                case "infant_blocks":
                    table=RoleAsset("small_wooden_table_01",t,Vector3.zero,.85f,"table");y=Top(table);
                    for(int i=0;i<9;i++)Rounded(t,"Wooden sorting block",new Vector3((i%3-1)*.15f,y+.04f+(i/3)*.025f,(i/3-1)*.13f),new Vector3(.095f,.08f+(i/3)*.05f,.09f),.015f,i%3==0 ? "Coral":i%3==1 ? "Blue":"Ochre");break;
                case "infant_crawl": CrawlTunnel(t);break;
                case "infant_ball": BallPool(t);break;
                case "infant_snack": HighChair(t);break;
                case "infant_tablet":
                    table=RoleAsset("modern_coffee_table_01",t,Vector3.zero,.8f,"table");y=Top(table);Screen(t,new Vector3(0,y+.16f,0),.38f,true);SoftFurniture("pillow",t,new Vector3(0,0,-.5f),.35f);break;
                case "infant_learning":
                    table=RoleTable(t,"painted_wooden_table","painted_wooden_chair_01",1);y=Top(table);Screen(t,new Vector3(0,y+.24f,.12f),.62f);Books(t,new Vector3(.34f,y,.13f),.16f);break;
                case "childhood_family":table=RoleTable(t,"dining_table","painted_wooden_chair_01",1.15f,true);PlaceSettings(t,table,false);break;
                case "childhood_birthday":table=RoleTable(t,"round_wooden_table_01","painted_wooden_chair_02",1,true);PlaceSettings(t,table,true);break;
                case "childhood_library": LibraryShelf(t);break;
                case "childhood_walk":RoleAsset("wooden_picnic_table",t,Vector3.zero,1.4f);Ground(t,"QuietStone",1.6f,1.25f);break;
                case "childhood_craft":
                    table=RoleTable(t,"wooden_table_02","wooden_stool_01",1.1f);CraftTools(t,Top(table));break;
                case "childhood_contest":
                    table=RoleTable(t,"SchoolDesk_01","SchoolChair_01",.85f);Paper(t,new Vector3(0,Top(table),0));RoleAsset("standing_chalkboard_01",t,new Vector3(.66f,0,.35f),.48f);break;
                case "childhood_gifted":
                    table=LabTable(t,false);RoleAsset("vintage_microscope",t,new Vector3(-.15f,Top(table),.06f),.26f);Books(t,new Vector3(.3f,Top(table),.08f),.25f);break;
                case "childhood_arcade":Prop("Arcade",t,Vector3.zero,.8f);RoleAsset("metal_stool_02",t,new Vector3(0,0,-.58f),.3f);break;
                case "childhood_nightgame": ConsoleCorner(t);break;
                case "childhood_soccer":Sports(t,"soccer");RoleAsset("football",t,new Vector3(-.3f,0,-.3f),.21f);break;
                case "childhood_star": PhotoStudio(t);break;
                case "childhood_hideout": HideoutTent(t);break;
                case "adolescence_exam":
                    table=RoleTable(t,"metal_office_desk","GreenChair_01",1.1f);y=Top(table);Books(t,new Vector3(-.25f,y,.18f));Paper(t,new Vector3(.16f,y,0));DeskLamp(t,new Vector3(.38f,y,.25f));break;
                case "adolescence_club":
                    table=RoleAsset("tool_cart",t,Vector3.zero,1,"desk");y=Top(table);RoleAsset("metal_tool_chest",t,new Vector3(-.17f,y,0),.37f);RoleAsset("bench_vice_01",t,new Vector3(.31f,y,-.05f),.27f);break;
                case "adolescence_counsel":
                    RoleAsset("modern_arm_chair_01",t,new Vector3(-.38f,0,0),.6f);RoleAsset("ArmChair_01",t,new Vector3(.4f,0,.1f),.5f);RoleAsset("side_table_01",t,new Vector3(0,0,-.15f),.32f);break;
                case "adolescence_parents":
                    RoleAsset("sofa_02",t,new Vector3(0,0,.2f),1.2f);table=RoleAsset("modern_coffee_table_02",t,new Vector3(0,0,-.45f),.65f);RoleAsset("chess_set",t,new Vector3(0,Top(table),-.45f),.32f);break;
                case "adolescence_dayoff":
                    RoleAsset("painted_wooden_sofa",t,Vector3.zero,1.2f);RoleAsset("binder_notebook",t,new Vector3(.2f,.35f,-.13f),.21f);break;
                case "adolescence_job": ServiceCounter(t);break;
                case "adolescence_nightgame": GamingDesk(t);break;
                case "adolescence_performance": MusicStage(t);break;
                case "adolescence_stadium": Bleachers(t);break;
                case "adolescence_stars":
                    Prop("Telescope",t,Vector3.zero,.7f,20);RoleAsset("folding_wooden_stool",t,new Vector3(-.47f,0,-.2f),.33f);RoleAsset("clipboard",t,new Vector3(.4f,.04f,0),.25f);break;
                case "adolescence_theft": Lockers(t,false);break;
                case "adolescence_training": WeightRack(t);break;
                case "adolescence_camp": BunkStudy(t);break;
                case "youngadult_dinner":table=RoleTable(t,"round_wooden_table_02","dining_chair_02",1.1f,true);PlaceSettings(t,table,false);break;
                case "youngadult_independence":
                    SoftFurniture("bedSingle",t,new Vector3(-.18f,0,.1f),1.1f);Model("cardboardBoxClosed",t,new Vector3(.48f,0,-.3f),.35f);Model("cardboardBoxOpen",t,new Vector3(.48f,.24f,-.3f),.3f);break;
                case "youngadult_interview": MeetingTable(t);break;
                case "youngadult_investment": InvestmentDesk(t);break;
                case "youngadult_letter":
                    table=RoleTable(t,"chinese_console_table","painted_wooden_chair_01",1.15f);Paper(t,new Vector3(0,Top(table),0),true);DeskLamp(t,new Vector3(.41f,Top(table),.08f));break;
                case "youngadult_startup": StartupDesk(t);break;
                case "youngadult_studio":
                    table=LabTable(t,true);RoleAsset("industrial_microscope",t,new Vector3(-.18f,Top(table),.08f),.32f);RoleAsset("binder_notebook",t,new Vector3(.3f,Top(table),-.03f),.25f);break;
                case "youngadult_workshop": Workbench(t);break;
                case "youngadult_park":RoleAsset("outdoor_table_chair_set_01",t,Vector3.zero,1.3f);QuietPlanter(t,new Vector3(.8f,0,.1f),.45f);break;
                case "youngadult_quit": MovingTrolley(t);break;
                case "youngadult_selection": Treadmill(t);break;
                case "youngadult_stadium": Lockers(t,true);break;
                case "youngadult_gambling": PokerTable(t);break;
                default:throw new InvalidOperationException("Activity needs its own furniture role: "+id);
            }
        }
        static void FrontBookRack(Transform t)
        {
            var rack=Assembly(t,"Front-facing picture-book rack");
            foreach(float x in new[]{-.47f,.47f})Rounded(rack,"Side",new Vector3(x,.33f,.1f),new Vector3(.045f,.66f,.37f),.02f,"InteriorOak");
            for(int i=0;i<3;i++)
            {
                float y=.12f+i*.18f,z=-.06f+i*.09f;
                Rounded(rack,"Reading ledge",new Vector3(0,y,z),new Vector3(.94f,.035f,.22f),.012f,"InteriorOak");
                Rounded(rack,"Safety lip",new Vector3(0,y+.05f,z-.1f),new Vector3(.94f,.1f,.025f),.009f,"InteriorIvory");
                for(int n=0;n<3;n++)Rounded(rack,"Picture book",new Vector3(-.3f+n*.3f,y+.14f,z),new Vector3(.22f,.21f,.035f),.006f,n==0 ? "Coral":n==1 ? "Blue":"Ochre");
            }
            SoftFurniture("pillow",t,new Vector3(0,0,-.4f),.38f);
        }
        static void CrawlTunnel(Transform t)
        {
            Rounded(t,"Crawling mat",new Vector3(0,.035f,0),new Vector3(1,.07f,1.2f),.03f,"InteriorLinen");
            string path=Root+"Meshes/CrawlingFoamArch.asset";
            var mesh=AssetDatabase.LoadAssetAtPath<Mesh>(path);
            if(mesh==null)
            {
                var vertices=new System.Collections.Generic.List<Vector3>();var normals=new System.Collections.Generic.List<Vector3>();
                var uv=new System.Collections.Generic.List<Vector2>();var indices=new System.Collections.Generic.List<int>();
                for(int i=0;i<=32;i++)for(int j=0;j<=12;j++)
                {
                    float a=i*Mathf.PI/32,b=j*Mathf.PI*2/12;
                    var radial=new Vector3(Mathf.Cos(a)/.38f,Mathf.Sin(a)/.5f,0).normalized;
                    var normal=radial*Mathf.Cos(b)+Vector3.forward*Mathf.Sin(b);
                    vertices.Add(new Vector3(Mathf.Cos(a)*.38f,.1f+Mathf.Sin(a)*.5f,0)+normal*.08f);
                    normals.Add(normal);uv.Add(new Vector2(i/32f,j/12f));
                    if(i<32 && j<12){int k=i*13+j;indices.AddRange(new[]{k,k+13,k+1,k+1,k+13,k+14});}
                }
                mesh=new Mesh{name="Continuous padded crawl arch"};mesh.SetVertices(vertices);mesh.SetNormals(normals);mesh.SetUVs(0,uv);mesh.SetTriangles(indices,0);mesh.RecalculateTangents();mesh.RecalculateBounds();AssetDatabase.CreateAsset(mesh,path);
            }
            for(int i=0;i<3;i++){var arch=new GameObject("Padded crawl tunnel",typeof(MeshFilter),typeof(MeshRenderer));arch.transform.SetParent(t,false);arch.transform.localPosition=new Vector3(0,0,-.4f+i*.4f);arch.GetComponent<MeshFilter>().sharedMesh=mesh;arch.GetComponent<MeshRenderer>().sharedMaterial=Materials[i%2==0 ? "AdultSage":"InteriorLinen"];}
        }
        static void BallPool(Transform t)
        {
            Rounded(t,"Play pool base",new Vector3(0,.04f,0),new Vector3(1.1f,.08f,.9f),.035f,"InteriorLinen");
            foreach(float x in new[]{-.52f,.52f})Rounded(t,"Soft pool side",new Vector3(x,.16f,0),new Vector3(.12f,.25f,.9f),.055f,"AdultSage");
            foreach(float z in new[]{-.4f,.4f})Rounded(t,"Soft pool end",new Vector3(0,.16f,z),new Vector3(1.02f,.25f,.12f),.055f,"AdultSage");
            for(int i=0;i<12;i++)Shape(t,"Play ball",PrimitiveType.Sphere,new Vector3(-.34f+(i%4)*.22f,.17f,-.2f+(i/4)*.22f),Vector3.one*.18f,i%3==0 ? "Coral":i%3==1 ? "Ochre":"InteriorIvory");
        }
        static void HighChair(Transform t)
        {
            foreach(float x in new[]{-.17f,.17f})foreach(float z in new[]{-.14f,.14f})Rounded(t,"Highchair leg",new Vector3(x,.26f,z),new Vector3(.045f,.52f,.045f),.018f,"InteriorOak");
            Rounded(t,"Highchair seat",new Vector3(0,.51f,0),new Vector3(.4f,.08f,.36f),.035f,"InteriorLinen");
            Rounded(t,"Highchair back",new Vector3(0,.73f,.16f),new Vector3(.4f,.43f,.065f),.03f,"InteriorOak");
            Rounded(t,"Food tray",new Vector3(0,.66f,-.15f),new Vector3(.55f,.055f,.34f),.026f,"InteriorIvory");
            Rounded(t,"Foot rest",new Vector3(0,.28f,-.2f),new Vector3(.32f,.035f,.16f),.012f,"InteriorOak");
            Shape(t,"Snack bowl",PrimitiveType.Sphere,new Vector3(0,.7f,-.18f),new Vector3(.18f,.07f,.15f),"DetailedCeramic");Prop("Cake",t,new Vector3(0,.73f,-.18f),.1f);
        }
        static void LibraryShelf(Transform t)
        {
            var shelf=RoleAsset("wooden_display_shelves_01",t,new Vector3(0,0,.15f),1,"bookcaseOpen");
            var b=Bounds(shelf);
            float[] levels={.266f,.507f,.748f};
            for(int i=0;i<3;i++)Books(t,new Vector3(-.32f+i*.32f,b.size.y*levels[i]+.008f,.1f),.25f);
            RoleAsset("painted_wooden_chair_02",t,new Vector3(.56f,0,-.18f),.38f);
        }
        static void CraftTools(Transform t,float y)
        {
            RoleAsset("binder_notebook",t,new Vector3(-.25f,y,.12f),.25f);
            for(int i=0;i<5;i++)Rounded(t,"Modelling clay",new Vector3(-.2f+i*.1f,y+.03f,-.1f),new Vector3(.065f,.055f,.11f),.024f,i%2==0 ? "Coral":"Blue");
            Shape(t,"Brush pot",PrimitiveType.Cylinder,new Vector3(.32f,y+.06f,.15f),new Vector3(.1f,.06f,.1f),"DetailedCeramic");
            for(int i=0;i<4;i++)Rounded(t,"Brush",new Vector3(.29f+i*.018f,y+.16f,.15f),new Vector3(.007f,.18f,.007f),.003f,"InteriorOak");
        }
        static GameObject LabTable(Transform t,bool adult)
        {
            var table=Assembly(t,"desk");float width=adult ? 1.22f:1.05f;
            Rounded(table,"Laboratory surface",new Vector3(0,.62f,.1f),new Vector3(width,.055f,.65f),.018f,adult ? "QuietStone":"InteriorIvory");
            foreach(float x in new[]{-width*.4f,width*.4f})
            {
                Rounded(table,"Lab storage pedestal",new Vector3(x,.3f,.15f),new Vector3(.22f,.6f,.49f),.012f,adult ? "InteriorCharcoal":"InteriorOak");
                for(int i=0;i<3;i++)Rounded(table,"Drawer handle",new Vector3(x,.16f+i*.17f,-.11f),new Vector3(.13f,.014f,.022f),.006f,"DetailedBrass");
            }
            if(adult)Rounded(t,"Upper instrument shelf",new Vector3(0,1.02f,.4f),new Vector3(width,.045f,.22f),.015f,"InteriorCharcoal");
            RoleSeat(t,table.gameObject,adult ? "metal_stool_02":"wooden_stool_01");return table.gameObject;
        }
        static void ConsoleCorner(Transform t)
        {
            var cabinet=Model("cabinetTelevision",t,new Vector3(0,0,.2f),1.1f);
            RoleAsset("television_02",t,new Vector3(0,Top(cabinet),.2f),.72f);
            Rounded(t,"Game console",new Vector3(.36f,Top(cabinet)+.025f,.15f),new Vector3(.22f,.05f,.18f),.018f,"InteriorCharcoal");
            Rounded(t,"Floor gaming lounger",new Vector3(0,.16f,-.45f),new Vector3(.6f,.28f,.55f),.13f,"TeenFelt");
            Rounded(t,"Lounger back",new Vector3(0,.32f,-.16f),new Vector3(.6f,.48f,.19f),.09f,"TeenFelt");
        }
        static void PhotoStudio(Transform t)
        {
            Rounded(t,"Seamless photo backdrop",new Vector3(0,.7f,.48f),new Vector3(1.3f,1.4f,.035f),.015f,"InteriorLinen");
            RoleAsset("Camera_01",t,new Vector3(0,.7f,-.38f),.28f);
            for(int i=0;i<3;i++){float a=i*Mathf.PI*2/3;var leg=Rounded(t,"Camera tripod",new Vector3(Mathf.Cos(a)*.09f,.34f,-.38f+Mathf.Sin(a)*.09f),new Vector3(.022f,.7f,.022f),.009f,"InteriorCharcoal");leg.transform.localRotation=Quaternion.Euler(Mathf.Sin(a)*15,0,-Mathf.Cos(a)*15);}
            RoleAsset("folding_wooden_stool",t,new Vector3(.38f,0,.12f),.34f);
            foreach(float x in new[]{-.7f,.7f}){Model("lampSquareFloor",t,new Vector3(x,0,.12f),.21f);Rounded(t,"Softbox",new Vector3(x,.95f,.12f),new Vector3(.35f,.4f,.1f),.02f,"InteriorIvory");}
        }
        static void HideoutTent(Transform t)
        {
            Rounded(t,"Tent mattress",new Vector3(0,.04f,0),new Vector3(1,.08f,1),.035f,"InteriorLinen");
            foreach(float x in new[]{-.27f,.27f})
            {
                var side=Rounded(t,"Tent canvas",new Vector3(x,.5f,.1f),new Vector3(.035f,1.12f,1.05f),.016f,"DetailedWeave");side.transform.localRotation=Quaternion.Euler(0,0,x<0 ? -28:28);
            }
            foreach(float z in new[]{-.42f,.62f})foreach(float x in new[]{-.28f,.28f}){var pole=Rounded(t,"Tent pole",new Vector3(x,.52f,z),new Vector3(.035f,1.21f,.035f),.016f,"InteriorOak");pole.transform.localRotation=Quaternion.Euler(0,0,x<0 ? -28:28);}
            SoftFurniture("pillow",t,new Vector3(0,.08f,0),.36f);Books(t,new Vector3(.24f,.08f,-.3f),.2f);
        }
        static void ServiceCounter(Transform t)
        {
            var counter=Model("kitchenBar",t,new Vector3(0,0,.1f),1.2f);
            RoleAsset("CashRegister_01",t,new Vector3(-.2f,Top(counter),.08f),.42f);
            Model("kitchenCoffeeMachine",t,new Vector3(.35f,Top(counter),.08f),.28f);
            Rounded(t,"Service menu",new Vector3(.44f,Top(counter)+.2f,.38f),new Vector3(.36f,.38f,.035f),.01f,"Slate");
        }
        static void GamingDesk(Transform t)
        {
            var desk=Assembly(t,"desk");
            Rounded(desk,"Gaming desktop",new Vector3(0,.57f,.1f),new Vector3(1.25f,.045f,.65f),.018f,"InteriorCharcoal");
            foreach(float x in new[]{-.5f,.5f})Rounded(desk,"Angled steel support",new Vector3(x,.28f,.1f),new Vector3(.065f,.56f,.5f),.02f,"InteriorCharcoal");
            RoleSeat(t,desk.gameObject,"SchoolChair_01");
            foreach(float x in new[]{-.28f,.28f})Screen(t,new Vector3(x,.82f,.23f),.48f);
            Model("computerKeyboard",t,new Vector3(0,.6f,-.1f),.4f);Model("speakerSmall",t,new Vector3(.52f,.6f,.2f),.16f);
            Rounded(t,"Computer tower",new Vector3(.78f,.28f,.1f),new Vector3(.23f,.56f,.4f),.02f,"InteriorCharcoal");
        }
        static void MusicStage(Transform t)
        {
            Rounded(t,"Rehearsal platform",new Vector3(0,.04f,0),new Vector3(1.3f,.08f,1),.025f,"InteriorOak");
            var guitar=Prop("Guitar",t,new Vector3(-.2f,.08f,.05f),.39f);
            // Source lies flat with its neck toward -Z; stand it up facing the aisle.
            guitar.transform.localRotation=Quaternion.Euler(90,180,0);guitar.transform.localScale*=2.2f;
            guitar.transform.position+=Vector3.up*(t.position.y+.08f-Bounds(guitar).min.y);
            Rounded(t,"Guitar stand foot",new Vector3(-.2f,.095f,.09f),new Vector3(.25f,.03f,.2f),.012f,"InteriorCharcoal");
            Rounded(t,"Guitar stand back",new Vector3(-.2f,.28f,.14f),new Vector3(.025f,.38f,.025f),.01f,"InteriorCharcoal");
            Model("speaker",t,new Vector3(.48f,.08f,.2f),.32f);
            Shape(t,"Microphone base",PrimitiveType.Cylinder,new Vector3(.18f,.1f,-.25f),new Vector3(.25f,.025f,.25f),"InteriorCharcoal");
            Rounded(t,"Microphone stand",new Vector3(.18f,.53f,-.25f),new Vector3(.02f,.86f,.02f),.009f,"DetailedBrass");
            Rounded(t,"Microphone",new Vector3(.18f,.97f,-.26f),new Vector3(.045f,.13f,.045f),.02f,"InteriorCharcoal");
        }
        static void Bleachers(Transform t)
        {
            for(int row=0;row<3;row++)
            {
                float z=-.35f+row*.32f,y=.12f+row*.2f;
                Rounded(t,"Stadium tier",new Vector3(0,y,z),new Vector3(1.3f,.09f,.3f),.02f,"QuietStone");
                for(int seat=0;seat<3;seat++){float x=-.43f+seat*.43f;Rounded(t,"Spectator seat",new Vector3(x,y+.1f,z),new Vector3(.34f,.06f,.22f),.025f,"TeenFelt");Rounded(t,"Spectator back",new Vector3(x,y+.25f,z+.12f),new Vector3(.34f,.3f,.045f),.02f,"TeenFelt");}
            }
            foreach(float x in new[]{-.69f,.69f})Rounded(t,"Grandstand handrail",new Vector3(x,.55f,.05f),new Vector3(.035f,1.1f,.035f),.015f,"DetailedBrass");
        }
        static void Lockers(Transform t,bool professional)
        {
            int count=professional ? 2:3;float step=professional ? .52f:.36f;
            for(int i=0;i<count;i++)
            {
                float x=(i-(count-1)*.5f)*step;
                Rounded(t,"Locker carcass",new Vector3(x,.6f,.2f),new Vector3(step-.02f,1.2f,.4f),.012f,professional ? "InteriorOak":"TeenFelt");
                if(!professional)
                {
                    Rounded(t,"Locker door",new Vector3(x,.61f,-.012f),new Vector3(step-.045f,1.13f,.025f),.009f,"InteriorCharcoal");
                    Rounded(t,"Locker latch",new Vector3(x+.1f,.59f,-.035f),new Vector3(.02f,.13f,.02f),.008f,"DetailedBrass");
                    for(int n=0;n<4;n++)Box(t,"Locker vent",new Vector3(x,.94f+n*.045f,-.028f),new Vector3(.21f,.012f,.009f),"TeenFelt");
                }
                else
                {
                    Rounded(t,"Open changing cubby",new Vector3(x,.63f,-.015f),new Vector3(step-.07f,.95f,.025f),.01f,"InteriorCharcoal");
                    Rounded(t,"Team shirt",new Vector3(x,.76f,-.06f),new Vector3(.28f,.4f,.04f),.018f,"InteriorIvory");
                    foreach(float side in new[]{-1f,1f}){var sleeve=Rounded(t,"Jersey sleeve",new Vector3(x+side*.18f,.87f,-.06f),new Vector3(.15f,.14f,.04f),.018f,"InteriorIvory");sleeve.transform.localRotation=Quaternion.Euler(0,0,-side*25);}
                    Rounded(t,"Jersey collar",new Vector3(x,.95f,-.085f),new Vector3(.095f,.035f,.015f),.007f,"TeenFelt");
                    Rounded(t,"Cubby shelf",new Vector3(x,.26f,-.08f),new Vector3(step-.04f,.045f,.35f),.015f,"InteriorOak");
                }
            }
            if(professional){RoleAsset("football",t,new Vector3(-.25f,0,-.4f),.2f);RoleAsset("wooden_stool_01",t,new Vector3(.4f,0,-.35f),.3f);}
            else{Model("cardboardBoxOpen",t,new Vector3(.38f,0,-.4f),.3f);Model("radio",t,new Vector3(.38f,.14f,-.4f),.17f);}
        }
        static void WeightRack(Transform t)
        {
            foreach(float x in new[]{-.5f,.5f})Rounded(t,"Weight rack upright",new Vector3(x,.46f,.2f),new Vector3(.055f,.92f,.055f),.02f,"InteriorCharcoal");
            for(int row=0;row<2;row++)for(int n=0;n<3;n++)
            {
                float x=-.32f+n*.32f,y=.32f+row*.35f;
                Rounded(t,"Dumbbell grip",new Vector3(x,y,.15f),new Vector3(.2f,.025f,.025f),.01f,"DetailedBrass");
                foreach(float dx in new[]{-.09f,.09f}){var weight=Shape(t,"Rubber dumbbell end",PrimitiveType.Cylinder,new Vector3(x+dx,y,.15f),new Vector3(.15f,.035f,.15f),"InteriorCharcoal");weight.transform.localRotation=Quaternion.Euler(0,0,90);}
            }
            Rounded(t,"Training bench cushion",new Vector3(0,.26f,-.32f),new Vector3(.36f,.1f,.8f),.045f,"TeenFelt");
            foreach(float z in new[]{-.58f,-.08f})Rounded(t,"Bench support",new Vector3(0,.12f,z),new Vector3(.35f,.24f,.07f),.025f,"InteriorCharcoal");
        }
        static void BunkStudy(Transform t)
        {
            foreach(float x in new[]{-.42f,.08f})foreach(float z in new[]{-.45f,.45f})Rounded(t,"Bunk post",new Vector3(x,.62f,z),new Vector3(.045f,1.24f,.045f),.016f,"InteriorOak");
            foreach(float y in new[]{.22f,.85f})
            {
                Rounded(t,"Bunk frame",new Vector3(-.17f,y,0),new Vector3(.56f,.065f,1),.025f,"InteriorOak");
                Rounded(t,"Bunk mattress",new Vector3(-.17f,y+.07f,0),new Vector3(.51f,.09f,.94f),.04f,"InteriorLinen");
            }
            for(int i=0;i<5;i++)Rounded(t,"Ladder rung",new Vector3(-.17f,.16f+i*.21f,-.51f),new Vector3(.42f,.025f,.03f),.01f,"InteriorOak");
            foreach(float x in new[]{-.42f,.08f})Rounded(t,"Upper bunk guard rail",new Vector3(x,1.16f,0),new Vector3(.04f,.055f,.94f),.018f,"InteriorOak");
            var desk=Model("desk",t,new Vector3(.45f,0,.03f),.48f);Books(t,new Vector3(.45f,Top(desk),.03f),.23f);
        }
        static void MeetingTable(Transform t)
        {
            var table=Assembly(t,"table");
            Rounded(table,"Oval meeting surface",new Vector3(0,.57f,.1f),new Vector3(1.3f,.06f,.72f),.029f,"InteriorOak");
            foreach(float x in new[]{-.4f,.4f})Rounded(table,"Meeting table pedestal",new Vector3(x,.28f,.1f),new Vector3(.14f,.56f,.42f),.03f,"InteriorCharcoal");
            RoleSeat(t,table.gameObject,"dining_chair_02",-.3f);RoleSeat(t,table.gameObject,"dining_chair_02",.3f,true);
            RoleAsset("clipboard",t,new Vector3(0,.61f,.1f),.29f);
        }
        static void InvestmentDesk(Transform t)
        {
            tableGlass(t);var desk=t.Find("desk").gameObject;RoleSeat(t,desk,"mid_century_lounge_chair");
            RoleAsset("binder_notebook",t,new Vector3(-.25f,.65f,.12f),.28f);Paper(t,new Vector3(.2f,.65f,0));
            Screen(t,new Vector3(0,.88f,.27f),.45f);
        }
        static void tableGlass(Transform t)
        {
            var desk=Assembly(t,"desk");Rounded(desk,"Pale stone contract desk",new Vector3(0,.62f,.1f),new Vector3(1.2f,.045f,.6f),.02f,"QuietStone");
            foreach(float x in new[]{-.5f,.5f}){Rounded(desk,"Brass trestle",new Vector3(x,.31f,.1f),new Vector3(.04f,.62f,.04f),.015f,"DetailedBrass");Rounded(desk,"Brass foot",new Vector3(x,.03f,.1f),new Vector3(.08f,.06f,.5f),.02f,"DetailedBrass");}
        }
        static void StartupDesk(Transform t)
        {
            var desk=Assembly(t,"deskCorner");
            Rounded(desk,"Corner desktop",new Vector3(0,.58f,.15f),new Vector3(1.1f,.05f,.54f),.02f,"InteriorIvory");
            Rounded(desk,"Desk return",new Vector3(.42f,.58f,-.15f),new Vector3(.35f,.05f,.95f),.02f,"InteriorIvory");
            foreach(float x in new[]{-.46f,.43f})Rounded(desk,"Desk storage",new Vector3(x,.28f,.23f),new Vector3(.22f,.56f,.4f),.02f,"InteriorOak");
            RoleSeat(t,desk.gameObject,"painted_wooden_chair_01");Model("laptop",t,new Vector3(-.12f,.61f,.12f),.36f);
            Rounded(t,"Startup planning board",new Vector3(0,.99f,.49f),new Vector3(1,.55f,.035f),.014f,"InteriorIvory");
            for(int i=0;i<6;i++)Rounded(t,"Planning note",new Vector3(-.33f+(i%3)*.33f,.86f+(i/3)*.24f,.465f),new Vector3(.18f,.15f,.008f),.003f,i%2==0 ? "Ochre":"AdultSage");
        }
        static void Workbench(Transform t)
        {
            var table=RoleAsset("industrial_coffee_table",t,Vector3.zero,1.15f,"desk");
            // This source has an open steel frame suitable for a standing work surface.
            float y=Top(table);RoleAsset("bench_vice_01",t,new Vector3(-.34f,y,-.12f),.33f);
            RoleAsset("metal_tool_chest",t,new Vector3(.28f,y,.12f),.4f);
            var shelf=RoleAsset("steel_frame_shelves_01",t,new Vector3(.78f,0,.26f),.42f,"bookcaseOpen");
            CraftTools(t,y);
        }
        static void MovingTrolley(Transform t)
        {
            Rounded(t,"Moving trolley deck",new Vector3(0,.12f,0),new Vector3(.9f,.08f,.65f),.025f,"InteriorOak");
            foreach(float x in new[]{-.36f,.36f})foreach(float z in new[]{-.24f,.24f}){var wheel=Shape(t,"Trolley wheel",PrimitiveType.Cylinder,new Vector3(x,.065f,z),new Vector3(.12f,.025f,.12f),"InteriorCharcoal");wheel.transform.localRotation=Quaternion.Euler(0,0,90);}
            Model("cardboardBoxClosed",t,new Vector3(-.16f,.17f,0),.48f);Model("cardboardBoxOpen",t,new Vector3(.25f,.17f,.04f),.33f);
            Rounded(t,"Trolley handle",new Vector3(0,.6f,.34f),new Vector3(.66f,.035f,.035f),.015f,"DetailedBrass");
            foreach(float x in new[]{-.31f,.31f})Rounded(t,"Trolley upright",new Vector3(x,.38f,.34f),new Vector3(.035f,.48f,.035f),.015f,"DetailedBrass");
        }
        static void Treadmill(Transform t)
        {
            Rounded(t,"Treadmill deck",new Vector3(0,.09f,0),new Vector3(.73f,.18f,1.25f),.055f,"InteriorCharcoal");
            Rounded(t,"Running belt",new Vector3(0,.185f,-.08f),new Vector3(.54f,.025f,.94f),.01f,"TeenFelt");
            foreach(float x in new[]{-.34f,.34f})Rounded(t,"Treadmill upright",new Vector3(x,.56f,.43f),new Vector3(.055f,.85f,.055f),.023f,"DetailedBrass");
            Rounded(t,"Treadmill console",new Vector3(0,.98f,.4f),new Vector3(.79f,.12f,.26f),.04f,"InteriorCharcoal");
            Rounded(t,"Pace display",new Vector3(0,1.047f,.36f),new Vector3(.28f,.012f,.13f),.005f,"CoolGlow");
        }
        static void PokerTable(Transform t)
        {
            var table=Assembly(t,"table");
            Rounded(table,"Card table padded rim",new Vector3(0,.55f,0),new Vector3(1.22f,.09f,.92f),.044f,"Walnut");
            Rounded(table,"Card table felt",new Vector3(0,.6f,0),new Vector3(1.1f,.025f,.8f),.012f,"AdultSage");
            foreach(float x in new[]{-.4f,.4f})Rounded(table,"Card table leg",new Vector3(x,.27f,0),new Vector3(.09f,.54f,.48f),.03f,"InteriorCharcoal");
            RoleSeat(t,table.gameObject,"dining_chair_02");
            for(int i=0;i<5;i++)Rounded(t,"Playing card",new Vector3(-.23f+i*.115f,.62f,.02f),new Vector3(.085f,.005f,.13f),.002f,"Paper");
            for(int i=0;i<6;i++)Shape(t,"Casino chip stack",PrimitiveType.Cylinder,new Vector3(-.4f+(i%3)*.4f,.64f,i<3 ? -.25f:.24f),new Vector3(.07f,.025f,.07f),i%2==0 ? "Coral":"Ochre");
        }
    }
}
