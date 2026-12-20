using UnityEngine;
using UnityEngine.UI;

// Orthographic puppet. Bones live in illustration units (+y down, +z toward the
// camera); the Canvas mesh projects the joint hierarchy into one draw call.
public sealed class PipMenuRig : MaskableGraphic
{
    const float Pitch = .12f, Step = .36f, Distance = 113f, Half = 5.8f;
    const int Steps = 8;
    Transform root, pelvis, spine, shell, face, pack, aerial, vane, receiver;
    sealed class Side
    {
        public Transform hip,knee,ankle,sole,toe,shoulder,elbow,wrist,thumb,finger,eye,target;
    }
    readonly Side left=new Side(), right=new Side();
    Texture atlas;
    public override Texture mainTexture => atlas;
    float yaw, facing, blink, glance, time, pulse;
    Vector2 look;
    Matrix4x4 inverse;
    VertexHelper mesh;
    static readonly Color Ink=new Color32(40,30,32,255), Brass=new Color32(218,157,79,255),
        Light=new Color32(255,223,158,255), Jade=new Color32(60,110,112,255),
        Dark=new Color32(23,43,53,255), Mint=new Color32(192,255,213,255);
    static Transform Bone(Transform parent,string id,float x=0,float y=0,float z=0)
    {
        var b=new GameObject(id).transform;
        b.SetParent(parent,false); b.localPosition=new Vector3(x,y,z);
        return b;
    }
    void BindSide(Side b,int s)
    {
        string suffix=s<0?".L":".R";
        b.hip=Bone(pelvis,"Hip"+suffix,s*212,-42);
        b.knee=Bone(b.hip,"Piston"+suffix);
        b.ankle=Bone(b.knee,"Ankle"+suffix);
        b.sole=Bone(b.ankle,"Boot"+suffix,0,103,0);
        b.toe=Bone(b.sole,"Toe"+suffix,0,42,116);
        b.target=Bone(root,"Foot IK"+suffix);
        b.shoulder=Bone(shell,"Shoulder"+suffix,357*s,-213,83);
        b.elbow=Bone(b.shoulder,"Elbow"+suffix,49*s,120,30);
        b.wrist=Bone(b.elbow,"Wrist"+suffix,-21*s,37,130);
        b.thumb=Bone(b.wrist,"Upper claw"+suffix,0,-27,48);
        b.finger=Bone(b.wrist,"Lower claw"+suffix,0,28,48);
        b.eye=Bone(face,"Eye"+suffix,s*101,0);
    }
    void Bind()
    {
        atlas=Loopbound.Art("Hero");
        root=Bone(transform,"Pip | Armature");
        pelvis=Bone(root,"Pelvis");
        spine=Bone(pelvis,"Suspension");
        shell=Bone(spine,"Cabin");
        face=Bone(shell,"Optics",0,-391,310);
        pack=Bone(shell,"Magnet",0,-350,-397);
        aerial=Bone(shell,"Antenna",-102,-624,18);
        vane=Bone(aerial,"Signal vane",0,-96);
        receiver=Bone(shell,"Receiver",125,-620,50);
        BindSide(left,-1);BindSide(right,1);
    }
    static float Ease(float x)=>Mathf.SmoothStep(0,1,Mathf.Clamp01(x));
    static float Beat(float x,float w)=>Ease(1-Mathf.Abs(x)/w);
    static float Progress(float phase)
    {
        // Half strides at both ends bring both feet together before the turn.
        float n=Mathf.Clamp(phase,0,Steps);
        return n<1?n*n*.5f:n>Steps-1?Steps-1-(Steps-n)*(Steps-n)*.5f:n-.5f;
    }
    public static float Offset(float clock)
    {
        float p=Progress((clock%Half-.42f)/Step);
        return Distance*(clock%(2*Half)<Half?p:Steps-1-p);
    }
    public void Pose(float clock,Vector2 gaze)
    {
        if(!root)Bind();
        time=clock%(2*Half);
        float t=time%Half,dir=time<Half?1:-1;
        float phase=(t-.42f)/Step;
        float turn=Ease((t-4.27f)/1.09f);
        float travel=Progress(phase);
        float moving=Ease(phase+.5f)*Ease(Steps+.5f-phase);
        float gait=phase*Mathf.PI;
        float sway=moving*Mathf.Sin(gait);
        float load=moving*Mathf.Cos(2*gait-.82f);
        float pivot=Beat(t-4.83f,.58f);
        float anticip=Beat(t-.28f,.25f);
        float settle=Beat(phase-Steps-.29f,.36f);
        float tilt=dir*(3.8f*moving-2.3f*anticip-3*settle+2*Beat(t-3.91f,.42f));
        float baseYaw=dir*(1-2*turn)*43;
        float chestYaw=dir*(1-2*Ease((t-4.1f)/1.01f))*43-5*sway;
        yaw=chestYaw*Mathf.Deg2Rad;
        facing=Mathf.Sin(yaw)/.682f;
        pelvis.localPosition=new Vector3(-13*sway,904+load*12+19*anticip+13*settle+15*pivot+5*Mathf.Sin(time*2*Mathf.PI/Half*2),0);
        pelvis.localRotation=Quaternion.Euler(0,baseYaw+3*sway,0);
        spine.localPosition=new Vector3(0,-6*moving,0);
        spine.localRotation=Quaternion.Euler(0,chestYaw-baseYaw-3*sway,0);
        shell.localRotation=Quaternion.Euler(0,0,-tilt+2.4f*sway);
        glance=dir*(13*Beat(t-.36f,.35f)-29*Beat(t-4.3f,.56f));
        look=Vector2.Lerp(look,gaze+new Vector2(glance,-14*Beat(t-3.86f,.6f)),1-Mathf.Exp(-13*Time.unscaledDeltaTime));
        blink=1-.92f*Mathf.Max(Beat(t-1.46f,.12f),Beat(t-4.66f,.12f));
        face.localPosition=new Vector3(0,-391,310);
        pulse=Mathf.Sin(time*2*Mathf.PI/Half*3);
        aerial.localRotation=Quaternion.Euler(0,0,dir*9*Beat(t-3.97f,.26f)+5*load);
        vane.localRotation=Quaternion.Euler(0,0,26*facing+8*sway+6*pulse);
        receiver.localRotation=Quaternion.Euler(0,0,-6*load+8*pulse);
        pack.localRotation=Quaternion.Euler(0,0,-4*sway);
        inverse=transform.worldToLocalMatrix;
        Solve(left,-1,phase,travel,t,dir);
        Solve(right,1,phase,travel,t,dir);
        SetVerticesDirty();
    }
    Vector3 Pos(Transform node)=>inverse.MultiplyPoint3x4(node.position);
    void Solve(Side b,int s,float phase,float travel,float t,float dir)
    {
        float advance=0,lift=0,rock=0;
        for(int i=0;i<Steps;i++){
            if((i%2==0)!=(s==dir))continue;
            float u=Mathf.Clamp01((phase-i-.04f)/.89f);
            float arc=16*u*u*(1-u)*(1-u);
            advance+=Ease(u)*(i==0||i==Steps-1?1:2);
            lift+=arc*86;
            rock+=arc*(u-.51f)*53;
        }
        float turn=Ease((t-4.19f-(s==dir?0:.52f))/.54f);
        float pick=4*turn*(1-turn);
        float footYaw=dir*43*(1-2*turn)*Mathf.Deg2Rad;
        float x=s*223*Mathf.Cos(footYaw)+dir*(advance-travel)*Distance;
        float z=-s*223*Mathf.Sin(footYaw);
        b.target.localPosition=new Vector3(x,1014-lift-49*pick,z);
        // Solve two telescoping links from the planted ankle toward the hip.
        Vector3 hip=Pos(b.hip),end=Pos(b.target);
        Vector3 knee=(hip+end)*.5f+new Vector3(Mathf.Sin(footYaw),0,Mathf.Cos(footYaw))*(19+lift*.42f);
        b.knee.position=transform.TransformPoint(knee);
        b.ankle.position=b.target.position;
        b.ankle.localRotation=Quaternion.Inverse(pelvis.localRotation)*Quaternion.Euler(0,footYaw*Mathf.Rad2Deg,0);
        b.sole.localRotation=Quaternion.Euler(rock,0,0);
        b.toe.localRotation=Quaternion.Euler(rock*.4f,0,0);
        float swing=s*dir*Mathf.Cos(phase*Mathf.PI)*Ease(phase+.5f)*Ease(Steps+.5f-phase);
        b.shoulder.localRotation=Quaternion.Euler(23*swing+4*pulse,0,-s*4);
        b.elbow.localRotation=Quaternion.Euler(-11*swing+9*Beat(t-3.9f,.45f),0,0);
        b.wrist.localRotation=Quaternion.Euler(-10*swing,0,0);
        float open=10*Beat(t-3.84f,.39f)+3*pulse;
        b.thumb.localRotation=Quaternion.Euler(open,0,0);
        b.finger.localRotation=Quaternion.Euler(-open,0,0);
        b.eye.localScale=new Vector3(1,blink,1);
    }
    Vector2 Project(Transform b)
    {
        var p=Pos(b);return new Vector2(628+p.x,p.y+Pitch*p.z);
    }
    static Vector2 V(float x,float y)=>new Vector2(x,y);
    static Vector2 Rot(Vector2 p,float radians)
    {
        float c=Mathf.Cos(radians),s=Mathf.Sin(radians);
        return V(p.x*c-p.y*s,p.x*s+p.y*c);
    }
    void Vertex(Vector2 p,Vector2 uv,Color c)
    {
        var r=rectTransform.rect;
        mesh.AddVert(new Vector3(p.x*r.width/1254,-p.y*r.height/1254,0),c,V(uv.x/1254,1-uv.y/1254));
    }
    static readonly Vector2 White=V(752,337);
    void Quad(Vector2 a,Vector2 b,Vector2 c,Vector2 d,Vector2 u,Vector2 v,Vector2 w,Vector2 z,Color tint)
    {
        int i=mesh.currentVertCount;
        Vertex(a,u,tint);Vertex(b,v,tint);Vertex(c,w,tint);Vertex(d,z,tint);
        mesh.AddTriangle(i,i+1,i+2);mesh.AddTriangle(i,i+2,i+3);
    }
    void Patch(Vector2 center,float width,float height,float angle,float x,float y,float w,float h)
    {
        Vector2 a=Rot(V(width*.5f,0),angle), b=Rot(V(0,height*.5f),angle);
        Quad(center-a-b,center+a-b,center+a+b,center-a+b,V(x,y),V(x+w,y),V(x+w,y+h),V(x,y+h),Color.white);
    }
    void Disc(Vector2 p,float w,float h,Color color,float angle=0)
    {
        int k=mesh.currentVertCount;
        Vertex(p,White,color);
        for(int i=0;i<=28;i++){
            float a=i*Mathf.PI/14;
            Vertex(p+Rot(V(Mathf.Cos(a)*w,Mathf.Sin(a)*h),angle),White,color);
            if(i>0)mesh.AddTriangle(k,k+i,k+i+1);
        }
    }
    void Rod(Vector2 a,Vector2 b,float radius,Color color)
    {
        Vector2 n=Vector2.Perpendicular((b-a).normalized)*radius;
        Quad(a-n,a+n,b+n,b-n,White,White,White,White,color);
    }
    void Rivet(Vector2 p,float r)
    {
        RoundArt(p,r,r,693,184,35,35);
    }
    void Leg(Side b)
    {
        Vector2 a=Project(b.hip),k=Project(b.knee),z=Project(b.ankle);
        Rod(a,k,56,Ink);Rod(k,z,56,Ink);
        // Each ring is bound to the two adjacent joints along the spring.
        for(int i=4;i>=0;i--){
            float u=i/4f;
            Vector2 p=u<.5f?Vector2.Lerp(a,k,2*u):Vector2.Lerp(k,z,2*u-1);
            Disc(p,72,23,Ink);
            Disc(p-V(0,3),66,18,new Color32(113,75,58,255));
            Disc(p-V(14,8),43,8,new Color32(185,134,91,255));
        }
    }
    void Boot(Side b)
    {
        var ankle=Project(b.ankle);
        var sole=Project(b.sole);
        var toe=Project(b.toe);
        float f=Mathf.Clamp((toe.x-sole.x)/80,-1,1);
        float angle=Mathf.Atan2(ankle.x-sole.x,sole.y-ankle.y);
        float w=283+81*Mathf.Abs(f);
        // The painted toe extends ahead of the ankle. Pivot the heel while
        // the toe passes through the foreshortened front view.
        var center=sole+V(28*f,1);
        // Bring the toe cap in toward the center as the boot turns.
        float side=Ease(Mathf.Abs(f)*1.4f);
        for(int j=-1;j<=1;j+=2){
            float outside=j*f<0?224:607;
            float seam=Mathf.Lerp(464,415,side);
            float edge=outside;
            Vector2 x=Rot(V(w*.5f*j,0),angle),y=Rot(V(0,128),angle);
            Quad(center-y,center+x-y,center+x+y,center+y,V(seam,988),V(edge,988),
                V(edge,1254),V(seam,1254),Color.white);
        }
    }
    static readonly float[] Mend={365,646,404,551,394,541,416,548,455,520,467,503,478,506,533,483,543,498,519,553,537,554,536,567,512,565,502,605,471,618,453,646,446,629,386,655,369,666};

    static readonly float[] ClawTop={655,811,682,795,714,801,742,820,753,849,749,869,728,884,718,860,685,837,668,843};
    static readonly float[] ClawBottom={642,845,669,858,708,871,721,893,709,918,682,927,646,918,622,901,623,866};

    void Cut(float[] shape,Vector2 pivot,Vector2 dest,float sx,float sy,float angle)
    {
        int k=mesh.currentVertCount;
        for(int j=0;j<shape.Length;j+=2){
            Vector2 uv=V(shape[j],shape[j+1]);
            Vertex(dest+Rot(Vector2.Scale(uv-pivot,V(sx,sy)),angle),uv,Color.white);
            if(j>=4)mesh.AddTriangle(k,k+j/2-1,k+j/2);
        }
    }
    void RoundArt(Vector2 dest,float w,float h,float x,float y,float u,float v,float angle=0)
    {
        int k=mesh.currentVertCount;
        Vertex(dest,V(x,y),Color.white);
        for(int i=0;i<=30;i++){
            float a=i*Mathf.PI/15,dx=Mathf.Cos(a),dy=Mathf.Sin(a);
            Vertex(dest+Rot(V(w*dx,h*dy),angle),V(x+u*dx,y+v*dy),Color.white);
            if(i>0)mesh.AddTriangle(k,k+i,k+i+1);
        }
    }
    void Bar(Vector2 a,Vector2 b,float width)
    {
        Rod(a,b,width+5,Ink);
        Vector2 n=Vector2.Perpendicular((b-a).normalized)*width;
        Quad(a-n,a+n,b+n,b-n,V(532,745),V(480,770),V(553,852),V(594,795),Color.white);
    }
    void Arm(Side b,int s)
    {
        var a=Project(b.shoulder);var e=Project(b.elbow);var w=Project(b.wrist);
        float side=-s*facing;
        float r=1+.07f*side;
        Bar(a,e,46*r); Bar(e,w,42*r);
        RoundArt(a,74*r,69*r,495,715,75,68);
        RoundArt(e,52*r,52*r,614,846,53,53);
        Rivet(e-V(3,11),18);
        RoundArt(w,57*r,57*r,614,848,55,56);
        float grip=Mathf.Lerp(-s,facing,Mathf.Abs(facing));
        Vector2 tip=w+V(grip*60,8);
        Disc(tip,52*r,46*r,Dark);
        float sign=grip<0?-1:1;
        for(int j=0;j<2;j++){
            Transform joint=j==0?b.thumb:b.finger;
            float open=Mathf.DeltaAngle(0,joint.localEulerAngles.x)*Mathf.Deg2Rad;
            Vector2 p=Vector2.Lerp(Project(joint),tip,.58f)+V(0,(j==0?-1:1)*18-open*52);
            Cut(j==0?ClawTop:ClawBottom,j==0?V(702,836):V(671,885),p,r*sign,r,open);
        }
    }
    void Magnet()
    {
        var p=Project(pack);
        float f=facing;
        // C magnet behind the cabin, with two turquoise contacts.
        Vector2 center=p+V(-101*f,-15);
        Patch(center,320*(f<0?-1:1),487,pack.localEulerAngles.z*Mathf.Deg2Rad,30,302,325,491);
    }
    void Ears()
    {
        var a=Project(aerial);var b=Project(vane);
        Rod(a,b,31,Ink);Rod(a,b,24,Brass);
        float angle=(aerial.localEulerAngles.z+vane.localEulerAngles.z)*Mathf.Deg2Rad-.61f;
        Patch(b+Rot(V(82,-80),angle),252,207,angle,651,0,252,207);
        Rivet(b,33);Rivet(a,31);
        var c=Project(receiver);
        float turn=receiver.localEulerAngles.z*Mathf.Deg2Rad+facing*.74f-.54f;
        Patch(c+Rot(V(77,1),turn),232,76,turn,862,213,232,76);
        Rivet(c,29);
    }
    Vector2 cabin;
    float roll;
    Vector2 C(float x,float y)=>cabin+Rot(V(x,y),roll);
    void Plate(float y1,float y2,float x1,float x2,float half1,float half2,Color tint,
        float u1=752,float v1=337,float u2=752,float v2=337)
    {
        Quad(C(x1-half1,y1),C(x1+half1,y1),C(x2+half2,y2),C(x2-half2,y2),
            V(u1,v1),V(u2,v1),V(u2,v2),V(u1,v2),tint);
    }
    // Cross-sections of the brass casting, in local cabin coordinates.
    static readonly float[] heights={-648,-642,-625,-592,-539,-475,-397,-281,-120,-38,0,21,32,37};
    static readonly float[] widths={15,99,167,238,290,329,350,367,389,396,389,361,256,44};
    // Rows of the visor mesh: y, left cut, right cut. Keep the painted
    // brow overhanging the optics, with independent controls for each lid.
    static readonly Vector3[] visor={
        new Vector3(308,806,875),new Vector3(317,758,918),
        new Vector3(337,699,963),new Vector3(370,651,1017),
        new Vector3(395,631,1055),new Vector3(416,622,1071),
        new Vector3(437,612,1064),new Vector3(446,607,1030),
        new Vector3(462,601,1033),new Vector3(491,592,1042),
        new Vector3(500,589,1044),new Vector3(536,578,1054),
        new Vector3(559,579,1061),new Vector3(570,620,1064),
        new Vector3(578,618,1065),new Vector3(605,620,1069),
        new Vector3(626,632,1064),new Vector3(640,646,1043),
        new Vector3(652,663,899),new Vector3(665,689,723)};
    Vector2 EyeSkin(Vector2 p,Side side,float x,float y)
    {
        float weight=Ease((59-Mathf.Abs(p.x-x))/31)*Ease((74-Mathf.Abs(p.y-y))/27);
        float h=side.eye.localScale.y;
        return p+weight*(look+V(0,(p.y-y)*(h-1)));
    }
    void Optics(float f)
    {
        float m=Mathf.Abs(f);
        Vector2 v=Project(face)+V(-33*f,-5);
        const int cols=48;
        int start=mesh.currentVertCount;
        for(int row=0;row<visor.Length;row++){
            Vector3 line=visor[row];
            for(int col=0;col<=cols;col++){
                float x=Mathf.Lerp(line.y,line.z,(float)col/cols);
                Vector2 uv=V(x,line.x);
                Vector2 q=EyeSkin(EyeSkin(uv,left,804,536),right,936,491);
    
                float dx=(q.x-838)*(1.19f-.26f*m)+(q.y-515)*(.04f-.14f*f);
                float dy=q.y-515+(.115f-.115f*f)*(q.x-838);
                Vertex(v+Rot(V(dx,dy),roll),uv,Color.white);
                if(col>0&&row>0){
                    int k=start+row*(cols+1)+col;
                    mesh.AddTriangle(k-cols-2,k-cols-1,k);
                    mesh.AddTriangle(k-cols-2,k,k-1);
                }
            }
        }
    }
    void Cabin()
    {
        cabin=Project(shell);
        roll=shell.localEulerAngles.z*Mathf.Deg2Rad;
        float f=Mathf.Clamp(facing,-1,1);
        for(int i=1;i<heights.Length;i++){
            float a=heights[i-1],b=heights[i],l=widths[i-1],r=widths[i];
            float x=-a*.085f*f,y=-b*.085f*f;
            Plate(a-4,b+4,x,y,l+7,r+7,Ink);
        }
        for(int i=1;i<heights.Length;i++){
            float a=heights[i-1],b=heights[i],l=widths[i-1],r=widths[i];
            float x=-a*.085f*f,y=-b*.085f*f;
            float top=358+(a+648)*.158f,bottom=358+(b+648)*.158f;
            Plate(a,b,x,y,l,r,Color.white,506,top,547,bottom);
            Plate(a,b,x-.92f*l,y-.92f*r,l*.08f,r*.08f,new Color(.62f,.32f,.15f,.21f));
            Plate(a,b,x+.958f*l,y+.958f*r,l*.042f,r*.042f,new Color(.5f,.25f,.16f,.29f));
            if(i>=11)Plate(a,b,x,y,l,r,new Color(.54f,.24f,.1f,.44f));
        }
        float center=f*153;
        if(f>.15f)Cut(Mend,V(456,573),C(-185,-361),Ease((f-.15f)/.62f),1,roll);
        Optics(f);
        Vector2 badge=C(center,-207);
        RoundArt(badge,34,36,863,700,34,37,roll);
        Disc(badge+V(2,1),7+3*pulse,8+3*pulse,Mint);
        float size=1.08f-.17f*Mathf.Abs(f);
        // The glove covers the old left edge of the plate. Rebuild the rim and
        // reuse only the painted lettering so the serial stays legible both ways.
        const float middle=-91;
        for(int j=0;j<3;j++){
            float pad=j==0?0:j==1?4:8;
            Color c=j==0?Ink:j==1?Brass:Light;
            float radius=size*121-pad;
            float top=middle-79+pad, low=middle+79-pad;
            Plate(top,top+13,center+9,center+7,radius-13,radius,c);
            Plate(top+13,low-13,center+7,center-7,radius,radius,c);
            Plate(low-13,low,center-7,center-9,radius,radius-13,c);
        }
        Patch(C(center,middle),151*size,94,roll,780,751,140,94);
        for(int j=-1;j<=1;j+=2){
            Rivet(C(center+j*size*94+6,middle-53),11);
            Rivet(C(center+j*size*94-6,middle+53),11);
        }
        Ears();
    }
    protected override void OnPopulateMesh(VertexHelper vh)
    {
        vh.Clear();
        if(!root)return;
        mesh=vh;
        inverse=transform.worldToLocalMatrix;
        bool rightward=facing>=0;
        var near=rightward?left:right;
        var far=rightward?right:left;
        Magnet();
        Leg(far);Boot(far);Leg(near);Boot(near);
        if(Mathf.Abs(facing)>.52f)Arm(far,rightward?1:-1);
        Cabin();
        if(Mathf.Abs(facing)<=.52f)Arm(far,rightward?1:-1);
        Arm(near,rightward?-1:1);
    }
}
