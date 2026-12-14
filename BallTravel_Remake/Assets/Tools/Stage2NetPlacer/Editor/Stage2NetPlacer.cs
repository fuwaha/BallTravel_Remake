using System.Collections.Generic;
using UnityEngine;
using UnityEditor;
using UnityEditor.SceneManagement;
using BallTravel.Remake.scripts.stage.gimmick;

namespace BallTravel_Remake.Tools
{
    //InGame_Stage2のゴールネット(ClearNet)を、フロアの四隅に置き直すエディタ拡張
    //メニュー「Tools/BallTravel/Place Stage2 Nets」で実行する(InGame_Stage2を開いた状態で)
    //今あるClearNetをひな形にして4つ複製し、元からあったClearNetは削除する。何度実行しても同じ結果になる
    //座標は仮置き。実行したあとにUnityで見て、ClearNet_1〜4を動かして調整する
    public static class Stage2NetPlacer
    {
        private const string SCENE_NAME = "InGame_Stage2";
        private const string STAGE_ROOT_NAME = "Stage2";
        private const string NET_NAME_PREFIX = "ClearNet_";

        //四隅の位置(ワールド座標)。高さはひな形のネットのまま
        private static readonly Vector2[] CORNERS =
        {
            new Vector2(-12f, -22f),
            new Vector2( 12f, -22f),
            new Vector2(-12f,  12f),
            new Vector2( 12f,  12f),
        };

        //ネットの正面(ローカルz+)をフロアの中央に向ける
        private static readonly Vector2 FLOOR_CENTER = new Vector2(0f, -5f);

        [MenuItem("Tools/BallTravel/Place Stage2 Nets")]
        public static void Place()
        {
            if (EditorSceneManager.GetActiveScene().name != SCENE_NAME)
            {
                Debug.LogError($"[Stage2NetPlacer] {SCENE_NAME}を開いてから実行してね");
                return;
            }

            var clears = Object.FindObjectsByType<Clear>(FindObjectsInactive.Include, FindObjectsSortMode.None);
            var generatedRoots = new List<GameObject>();
            var oldRoots = new List<GameObject>();
            foreach (var clear in clears)
            {
                var root = PrefabUtility.GetNearestPrefabInstanceRoot(clear.gameObject);
                if (root == null) root = clear.gameObject;
                if (root.name.StartsWith(NET_NAME_PREFIX)) generatedRoots.Add(root);
                else if (!oldRoots.Contains(root)) oldRoots.Add(root);
            }

            //ひな形: 元からあるネットを優先し、なければ前回作ったもの
            GameObject template = oldRoots.Count > 0 ? oldRoots[0] : (generatedRoots.Count > 0 ? generatedRoots[0] : null);
            if (template == null)
            {
                Debug.LogError("[Stage2NetPlacer] ひな形にするClear付きのネットがシーンにない");
                return;
            }

            Transform parent = GameObject.Find(STAGE_ROOT_NAME)?.transform;
            float height = template.transform.position.y;

            var created = new List<GameObject>();
            for (int i = 0; i < CORNERS.Length; i++)
            {
                var net = (GameObject)Object.Instantiate(template);
                Undo.RegisterCreatedObjectUndo(net, "Place Stage2 Nets");
                net.name = NET_NAME_PREFIX + (i + 1);
                net.transform.SetParent(parent, true);
                net.transform.position = new Vector3(CORNERS[i].x, height, CORNERS[i].y);
                Vector2 toCenter = FLOOR_CENTER - CORNERS[i];
                net.transform.rotation = Quaternion.LookRotation(new Vector3(toCenter.x, 0f, toCenter.y));
                net.SetActive(true);
                created.Add(net);
            }

            //前回作ったものと、元からあったものを消す(新しく作ったものは残す)
            foreach (var root in generatedRoots) Undo.DestroyObjectImmediate(root);
            foreach (var root in oldRoots) Undo.DestroyObjectImmediate(root);

            EditorSceneManager.MarkSceneDirty(EditorSceneManager.GetActiveScene());
            Debug.Log($"[Stage2NetPlacer] ネットを{created.Count}つ置いた(元のネット{oldRoots.Count}つを削除)。シーンは保存してない");
        }
    }
}
