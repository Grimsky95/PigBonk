using System;
using System.IO;
using System.Linq;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;

namespace PigBonk.Farm.Editor
{
    public sealed class FarmImport : AssetPostprocessor
    {
        public override uint GetVersion()=>4;
        void OnPreprocessModel()
        {
            if (!assetPath.StartsWith("Assets/PigBonkGame/Resources/PigBonkGame/Models/")) return;
            var importer = (ModelImporter)assetImporter;
            importer.importAnimation = false; importer.importCameras = false; importer.importLights = false;
            if(Path.GetFileName(assetPath).StartsWith("PIG_")||Path.GetFileName(assetPath)=="HAND_Player.fbx")
            { importer.importAnimation=true;importer.animationType=ModelImporterAnimationType.Legacy;importer.optimizeGameObjects=false; }
            importer.bakeAxisConversion = true; importer.useFileScale = true; importer.globalScale = 1;
            importer.materialImportMode = ModelImporterMaterialImportMode.ImportStandard;
            importer.meshCompression = ModelImporterMeshCompression.Off;
            if(Path.GetFileName(assetPath).StartsWith("HAMMER_"))importer.isReadable=true;
        }
        void OnPreprocessTexture()
        {
            if(!assetPath.StartsWith("Assets/PigBonkGame/Resources/PigBonkGame/Portraits/"))return;
            var importer=(TextureImporter)assetImporter;importer.textureType=TextureImporterType.Sprite;importer.spriteImportMode=SpriteImportMode.Single;importer.alphaIsTransparency=true;importer.mipmapEnabled=false;importer.maxTextureSize=512;
        }
        void OnPreprocessAnimation()
        {
            if(assetPath=="Assets/PigBonkGame/Resources/PigBonkGame/Models/HAND_Player.fbx")
            {var hand=(ModelImporter)assetImporter;string handTake=hand.defaultClipAnimations.Length>0?hand.defaultClipAnimations[0].takeName:"";hand.clipAnimations=new[]{Clip("Grip",handTake,1,10,false),Clip("Release",handTake,11,30,false)};return;}
            if(!assetPath.StartsWith("Assets/PigBonkGame/Resources/PigBonkGame/Models/PIG_"))return;
            var importer=(ModelImporter)assetImporter;
            string take=importer.defaultClipAnimations.Length>0?importer.defaultClipAnimations[0].takeName:"";
            importer.clipAnimations=new[]{
                Clip("Walk",take,1,31,true),Clip("Hit",take,32,46,false),
                Clip("HeavyHit",take,47,65,false),Clip("Idle",take,66,100,true)};
        }
        static ModelImporterClipAnimation Clip(string name,string take,float first,float last,bool loop)
        {return new ModelImporterClipAnimation{name=name,takeName=take,firstFrame=first,lastFrame=last,loopTime=loop,wrapMode=loop?WrapMode.Loop:WrapMode.ClampForever};}
    }
    public static class FarmSetup
    {
        public const string ScenePath = "Assets/PigBonkGame/Scenes/PigBonkFarm.unity";
        const string Root = "Assets/PigBonkGame/Resources/PigBonkGame/";
        [Serializable] class CollectionColor {public string name;public float r,g,b,metallic,smoothness;}
        [Serializable] class CollectionPalette {public CollectionColor[] colors;}
        [Serializable] class MotionSample {public float time,value;}
        [Serializable] class MotionTrack {public string name;public MotionSample[] samples;}
        [Serializable] class MotionFile {public MotionTrack[] clips;}
        [InitializeOnLoadMethod]
        static void OpenInstalledScene()
        {
            EditorApplication.delayCall += () =>
            {
                if (!File.Exists("PigBonkFarm.open") || EditorApplication.isPlayingOrWillChangePlaymode || EditorApplication.isCompiling) return;
                Prepare();
                bool dirty = false;
                for (int i=0;i<SceneManager.sceneCount;i++) dirty |= SceneManager.GetSceneAt(i).isDirty;
                if (!dirty) EditorSceneManager.OpenScene(ScenePath);
                EditorBuildSettings.scenes = new[] { new EditorBuildSettingsScene(ScenePath,true) }
                    .Concat(EditorBuildSettings.scenes.Where(s=>s.path!=ScenePath)).ToArray();
                File.Delete("PigBonkFarm.open");
            };
        }
        [MenuItem("PigBonk/1 - Ouvrir le jeu FARM")]
        public static void Open()
        {
            if (EditorApplication.isPlaying) { Debug.LogWarning("Arrêter Play avant de changer de scène."); return; }
            if (!EditorSceneManager.SaveCurrentModifiedScenesIfUserWantsTo()) return;
            Prepare(); EditorSceneManager.OpenScene(ScenePath); Selection.activeObject = GameObject.Find("PIG BONK - FARM");
        }
        [MenuItem("PigBonk/Préparer FARM")]
        public static void Prepare()
        {
            Directory.CreateDirectory(Root+"Materials");
            Shader shader = Shader.Find("Universal Render Pipeline/Lit");
            if (shader == null) throw new InvalidOperationException("URP Lit introuvable");
            if(AssetDatabase.LoadAssetAtPath<Material>(Root+"Materials/DamageTemplate.mat")==null)
            {
                Shader damage=Shader.Find("PigBonk/CeramicDamage");if(damage==null)throw new InvalidOperationException("Shader de craquelures manquant");
                AssetDatabase.CreateAsset(new Material(damage),Root+"Materials/DamageTemplate.mat");
            }
            if(File.Exists(Root+"CollectionPalette.json"))
            foreach(var entry in JsonUtility.FromJson<CollectionPalette>(File.ReadAllText(Root+"CollectionPalette.json")).colors)
            {
                string target=Root+"Materials/"+entry.name+".mat";var material=AssetDatabase.LoadAssetAtPath<Material>(target);
                if(material==null){material=new Material(shader);AssetDatabase.CreateAsset(material,target);}
                material.color=new Color(entry.r,entry.g,entry.b);material.SetFloat("_Metallic",entry.metallic);material.SetFloat("_Smoothness",entry.smoothness);EditorUtility.SetDirty(material);
            }
            foreach (string path in Directory.GetFiles(Root+"Models", "*.fbx"))
            {
                var modelImporter=(ModelImporter)AssetImporter.GetAtPath(path.Replace('\\','/'));
                if((Path.GetFileName(path).StartsWith("PIG_")||Path.GetFileName(path)=="HAND_Player.fbx")&&(!modelImporter.importAnimation||modelImporter.animationType!=ModelImporterAnimationType.Legacy))
                {modelImporter.importAnimation=true;modelImporter.animationType=ModelImporterAnimationType.Legacy;modelImporter.SaveAndReimport();}
                if(Path.GetFileName(path).StartsWith("HAMMER_")&&!modelImporter.isReadable){modelImporter.isReadable=true;modelImporter.SaveAndReimport();}
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
                if (prefab == null) throw new InvalidOperationException("FBX non importé : "+path);
                foreach (var renderer in prefab.GetComponentsInChildren<Renderer>())
                    foreach (var source in renderer.sharedMaterials)
                    {
                        string name = source == null ? "Charcoal" : source.name;
                        string target = Root+"Materials/"+name+".mat";
                        if (AssetDatabase.LoadAssetAtPath<Material>(target) != null) continue;
                        var mat = new Material(shader) { name = name, color = Palette(name) };
                        mat.SetFloat("_Smoothness", name.Contains("Ceramic") ? .38f : .18f);
                        mat.SetFloat("_Metallic",name.Contains("Gold")||name.Contains("steel")||name.Contains("Bronze")?.65f:0);
                        if (name.Contains("Walnut")) { mat.mainTexture=AssetDatabase.LoadAssetAtPath<Texture2D>(Root+"Textures/Walnut.png"); mat.color=Color.white; }
                        AssetDatabase.CreateAsset(mat,target);
                    }
            }
            AssetDatabase.SaveAssets();
            Directory.CreateDirectory(Root+"Motion");
            var authored=JsonUtility.FromJson<MotionFile>(File.ReadAllText(Root+"HammerKeyframes.json"));
            foreach(var track in authored.clips)
            {
                string path=Root+"Motion/"+track.name+".anim";
                var clip=AssetDatabase.LoadAssetAtPath<AnimationClip>(path);
                if(clip==null){clip=new AnimationClip{legacy=true,name=track.name};AssetDatabase.CreateAsset(clip,path);}
                var keys=track.samples.Select(s=>new Keyframe(s.time,s.value)).ToArray();var curve=new AnimationCurve(keys);
                for(int i=0;i<curve.length;i++){AnimationUtility.SetKeyLeftTangentMode(curve,i,AnimationUtility.TangentMode.Linear);AnimationUtility.SetKeyRightTangentMode(curve,i,AnimationUtility.TangentMode.Linear);}
                clip.SetCurve("",typeof(Transform),"localPosition.x",curve);EditorUtility.SetDirty(clip);
            }
            AssetDatabase.SaveAssets();
            if (!File.Exists(ScenePath))
            {
                Directory.CreateDirectory("Assets/PigBonkGame/Scenes");
                Scene previous=SceneManager.GetActiveScene();
                Scene scene=EditorSceneManager.NewScene(NewSceneSetup.EmptyScene,NewSceneMode.Additive);
                var go=new GameObject("PIG BONK - FARM");SceneManager.MoveGameObjectToScene(go,scene);go.AddComponent<FarmGame>();
                EditorSceneManager.SaveScene(scene,ScenePath);EditorSceneManager.CloseScene(scene,true);
                if(previous.IsValid()) SceneManager.SetActiveScene(previous);
            }
            Debug.Log("FARM prêt : PigBonk > 1 - Ouvrir le jeu FARM, puis Play.");
        }
        static Color Palette(string n)
        {
            if(n=="Player skin")return new Color(.91f,.43f,.26f);
            if(n.Contains("warm coral"))return new Color(.96f,.48f,.43f);
            if(n.Contains("blush"))return new Color(1,.64f,.58f);
            if(n.Contains("ear inset"))return new Color(.73f,.28f,.29f);
            if(n.Contains("ivory"))return new Color(.96f,.90f,.76f);
            if(n.Contains("Gold"))return new Color(.93f,.57f,.13f);
            if(n.Contains("Bronze"))return new Color(.43f,.26f,.10f);
            if(n.Contains("steel"))return new Color(.42f,.48f,.51f);
            if(n.Contains("iron"))return new Color(.105f,.12f,.125f);
            if(n.Contains("Orange"))return new Color(.98f,.25f,.075f);
            if(n.Contains("Crimson"))return new Color(.60f,.045f,.03f);
            if(n.Contains("paper"))return new Color(.68f,.60f,.43f);
            if(n.Contains("Coffee"))return new Color(.035f,.016f,.006f);
            if(n.Contains("Honey"))return new Color(.49f,.28f,.115f);
            if(n.Contains("straw"))return new Color(.53f,.36f,.12f);
            if(n.Contains("green"))return new Color(.19f,.29f,.16f);
            if(n.Contains("foliage"))return new Color(.23f,.29f,.10f);
            if(n.Contains("earth"))return new Color(.21f,.13f,.075f);
            return new Color(.035f,.028f,.022f);
        }
        // Run only in the isolated validation project via -executeMethod.
        public static void ValidateUIBatch()
        {
            SessionState.SetBool("FarmUIValidation", true);
            ValidateBatch();
        }
        public static void ValidateMotionBatch()
        {
            SessionState.SetBool("FarmMotionValidation", true);
            ValidateBatch();
        }
        public static void ValidateBatch()
        {
            try
            {
                if (string.IsNullOrEmpty(SceneManager.GetActiveScene().path))
                {
                    Directory.CreateDirectory("Assets/PigBonkGame/Scenes");
                    EditorSceneManager.SaveScene(SceneManager.GetActiveScene(), "Assets/PigBonkGame/Scenes/ValidationBootstrap.unity");
                }
                Prepare(); FarmRulesChecks.Run(); FarmRigChecks.Run();
                EditorSceneManager.OpenScene(ScenePath);
                FarmGame game=UnityEngine.Object.FindAnyObjectByType<FarmGame>(); game.validationMode=true;
                EditorSceneManager.SaveScene(SceneManager.GetActiveScene());
                foreach(string path in Directory.GetFiles(Root+"Models","*.fbx"))
                {
                    var model=AssetDatabase.LoadAssetAtPath<GameObject>(path.Replace('\\','/'));
                    var renderers=model.GetComponentsInChildren<Renderer>();
                    if(renderers.Length==0) throw new Exception("Modèle vide : "+path);
                    var bounds=renderers[0].bounds;foreach(var r in renderers)bounds.Encapsulate(r.bounds);
                    Debug.Log("FARM BOUNDS "+model.name+" "+bounds);
                    foreach(var t in model.GetComponentsInChildren<Transform>())if(t.name=="SOCKET_HIT")Debug.Log("FARM SOCKET "+model.name+" "+t.position);
                }
                SessionState.SetBool("FarmValidation",true);EditorApplication.playModeStateChanged+=OnPlay;
                EditorApplication.isPlaying=true;
            }
            catch(Exception e){Debug.LogException(e);EditorApplication.Exit(1);}
        }
        [InitializeOnLoadMethod]
        static void Resume(){if(SessionState.GetBool("FarmValidation",false))EditorApplication.playModeStateChanged+=OnPlay;}
        static void OnPlay(PlayModeStateChange state)
        {
            if(state!=PlayModeStateChange.EnteredPlayMode)return;
            EditorApplication.playModeStateChanged-=OnPlay;
            var game=UnityEngine.Object.FindAnyObjectByType<FarmGame>();
            if (SessionState.GetBool("FarmMotionValidation",false)) game.StartCoroutine(FarmMotionChecks.Run(game));
            else if (SessionState.GetBool("FarmUIValidation",false)) game.StartCoroutine(FarmUIChecks.Run(game));
            else game.StartCoroutine(new FarmPlayChecks(game).Run());
        }
    }
}



