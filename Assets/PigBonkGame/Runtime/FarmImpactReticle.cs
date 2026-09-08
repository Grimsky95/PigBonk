using UnityEngine;
namespace PigBonk.Farm
{
    // Geometry lies on the tabletop. The same radius is used by the impact query.
    public sealed class FarmImpactReticle:MonoBehaviour
    {
        Mesh arcMesh,dashesMesh;Material gray,amber;Vector3[] vertices;int[] triangles;
        const int Segments=96;float radius=.12f;
        public float Progress{get;private set;}
        void Awake()
        {
            var shader=Shader.Find("Universal Render Pipeline/Unlit");
            gray=new Material(shader);gray.SetColor("_BaseColor",new Color(.72f,.70f,.65f));
            amber=new Material(shader);amber.SetColor("_BaseColor",new Color(1,.48f,.09f));
            dashesMesh=new Mesh{name="Dashed target ring"};arcMesh=new Mesh{name="Strike countdown ring"};arcMesh.MarkDynamic();
            Create("Dashed boundary",dashesMesh,gray);Create("Orange countdown",arcMesh,amber);
            vertices=new Vector3[Segments*4];triangles=new int[Segments*6];
            for(int i=0;i<Segments;i++){int v=i*4,k=i*6;triangles[k]=v;triangles[k+1]=v+2;triangles[k+2]=v+1;triangles[k+3]=v;triangles[k+4]=v+3;triangles[k+5]=v+2;}
            arcMesh.vertices=vertices;arcMesh.triangles=triangles;SetRadius(radius);
        }
        void Create(string name,Mesh mesh,Material material)
        {var root=new GameObject(name,typeof(MeshFilter),typeof(MeshRenderer));root.transform.SetParent(transform,false);root.GetComponent<MeshFilter>().sharedMesh=mesh;var r=root.GetComponent<MeshRenderer>();r.sharedMaterial=material;r.shadowCastingMode=UnityEngine.Rendering.ShadowCastingMode.Off;r.receiveShadows=false;}
        static Vector3 Point(float a,float r)=>new Vector3(Mathf.Sin(a)*r,0,Mathf.Cos(a)*r);
        public void SetRadius(float value)
        {
            radius=value;const int total=80;var v=new Vector3[total*4];var tris=new int[total*6];
            for(int i=0;i<total;i++)
            {
                int dash=i/8,segment=i%8;float a=(dash+segment*.075f)/10*Mathf.PI*2,b=(dash+(segment+1)*.075f)/10*Mathf.PI*2;int j=i*4,k=i*6;
                v[j]=Point(a,radius);v[j+1]=Point(a,Mathf.Max(.02f,radius-.012f));v[j+2]=Point(b,Mathf.Max(.02f,radius-.012f));v[j+3]=Point(b,radius);
                tris[k]=j;tris[k+1]=j+2;tris[k+2]=j+1;tris[k+3]=j;tris[k+4]=j+3;tris[k+5]=j+2;
            }
            dashesMesh.Clear();dashesMesh.vertices=v;dashesMesh.triangles=tris;dashesMesh.RecalculateBounds();SetProgress(Progress);
        }
        public void SetProgress(float value)
        {
            Progress=Mathf.Clamp01(value);float outer=radius-.022f,inner=Mathf.Max(.018f,outer-.013f);
            for(int i=0;i<Segments;i++)
            {float a=Mathf.Min((float)i/Segments,Progress)*Mathf.PI*2,b=Mathf.Min((float)(i+1)/Segments,Progress)*Mathf.PI*2;int j=i*4;vertices[j]=Point(a,outer);vertices[j+1]=Point(a,inner);vertices[j+2]=Point(b,inner);vertices[j+3]=Point(b,outer);}
            arcMesh.vertices=vertices;arcMesh.RecalculateBounds();
        }
        void OnDestroy(){if(gray!=null)Destroy(gray);if(amber!=null)Destroy(amber);if(arcMesh!=null)Destroy(arcMesh);if(dashesMesh!=null)Destroy(dashesMesh);}
    }
}
