using FruitFlyParenting.Fly;
using UnityEngine;
using UnityEngine.UI;
using UnityEngine.Rendering.Universal;

namespace FruitFlyParenting.UI
{
    public sealed class OutfitPreview : MonoBehaviour
    {
        GameObject stage,model;
        Camera cameraView;
        RenderTexture texture;
        RawImage image;
        public string OutfitId { get; private set; }
        public GameObject Model => model;
        public void Build(RawImage target)
        {
            image=target;
            stage=new GameObject("Collection preview studio");stage.transform.position=new Vector3(0,-5000,0);
            cameraView=new GameObject("Collection preview camera").AddComponent<Camera>();cameraView.transform.SetParent(stage.transform,false);
            cameraView.clearFlags=CameraClearFlags.SolidColor;cameraView.backgroundColor=new Color32(32,35,41,255);
            cameraView.cullingMask=1<<30;cameraView.orthographic=true;cameraView.nearClipPlane=.01f;cameraView.farClipPlane=10;
            cameraView.gameObject.AddComponent<UniversalAdditionalCameraData>().allowXRRendering=false;
            cameraView.allowHDR=false;cameraView.allowMSAA=false;
            texture=new RenderTexture(768,512,24,RenderTextureFormat.ARGB32);texture.name="Outfit preview";texture.Create();
            cameraView.targetTexture=texture;image.texture=texture;
            var light=new GameObject("Preview key light").AddComponent<Light>();light.transform.SetParent(stage.transform,false);
            light.type=LightType.Point;light.range=8;light.intensity=2.8f;light.cullingMask=1<<30;light.shadows=LightShadows.None;light.transform.localPosition=new Vector3(-1,2,2);
        }
        public void Show(OutfitEntry entry)
        {
            if(model!=null) { model.SetActive(false);Destroy(model); }
            OutfitId=entry?.Id;
            image.gameObject.SetActive(entry!=null);stage.SetActive(entry!=null && isActiveAndEnabled);
            if(entry==null)return;
            var prefab=Resources.Load<GameObject>("FlyCharacter/"+entry.Stage);
            if(prefab==null)return;
            model=Instantiate(prefab,stage.transform,false);FlyOutfitVisual.Select(model.transform,entry);
            model.transform.localRotation=Quaternion.Euler(0,-35,0);
            foreach(var t in model.GetComponentsInChildren<Transform>(true))t.gameObject.layer=30;
            var renderers=model.GetComponentsInChildren<Renderer>();var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
            var center=bounds.center;
            cameraView.transform.position=center+new Vector3(0,1.5f,2);
            cameraView.transform.LookAt(center);
            cameraView.orthographicSize=Mathf.Max(bounds.size.y,bounds.size.z,bounds.size.x)*.5f;
        }
        public void Rotate(float degrees) { if(model!=null)model.transform.Rotate(0,degrees,0,Space.Self); }
        void OnEnable() { if(stage!=null)stage.SetActive(OutfitId!=null); }
        void OnDisable() { if(stage!=null)stage.SetActive(false); }
        void OnDestroy()
        {
            if(cameraView!=null)cameraView.targetTexture=null;
            if(stage!=null)Destroy(stage);
            if(texture!=null) { texture.Release();Destroy(texture); }
        }
    }
}
