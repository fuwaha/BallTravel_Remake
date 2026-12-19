using System;
using System.Collections.Generic;
using System.Runtime.CompilerServices;
using UnityEngine;
using UnityEngine.Rendering;

namespace BallTravel_Remake.Scripts.Stage.Environment
{
    //草地を、草1本ごとのGameObjectを作らずにまとめて描画する(GPUインスタンシング)
    //このオブジェクトの位置が中心、Y回転が範囲の向き。_size(幅×奥行き)の範囲にランダムに草を生やす(Scaleは使わない)
    //地面への配置は上からのRaycast。草にコライダーは無いので当たり判定には影響しない
    //プレイ中はStartで1回だけ配置を作る。エディタでは値やTransformを変えると作り直す
    [ExecuteAlways]
    public sealed class GrasslandPatch : MonoBehaviour
    {
        public enum LodMode { Off, Instant, CrossFade }
        public enum DrawingMode { Instanced, Individual }

        //草の種類。メッシュ・マテリアル・向き・大きさはprefabから読む
        [Serializable]
        private sealed class GrassType
        {
            [Tooltip("草のprefab。ルートにMeshFilterとMeshRendererが付いたもの(子は見ない)")]
            [SerializeField] private GameObject _prefab;
            [Tooltip("出やすさ。ほかの種類との比で決まる(0なら出ない)")]
            [SerializeField, Min(0f)] private float _weight = 1f;
            [Tooltip("LOD用:中距離で使う軽いメッシュ。中・遠どちらかが空ならこの種類はLODしない")]
            [SerializeField] private Mesh _midMesh;
            [Tooltip("LOD用:遠距離で使う軽いメッシュ。中・遠どちらかが空ならこの種類はLODしない")]
            [SerializeField] private Mesh _farMesh;

            public GameObject Prefab => _prefab;
            public float Weight => _weight;
            public Mesh MidMesh => _midMesh;
            public Mesh FarMesh => _farMesh;
        }

        [Header("描画")]
        [Tooltip("Instanced:まとめて描く(普通はこっち) / Individual:1本ずつ描く(比較用)")]
        [SerializeField] private DrawingMode _drawingMode = DrawingMode.Instanced;
        [Tooltip("草が影を受けるか(影を落とす方は常にOFF)")]
        [SerializeField] private bool _isReceiveShadows = true;

        [Header("草の種類")]
        [SerializeField] private GrassType[] _grassTypes = new GrassType[0];

        [Header("範囲")]
        [Tooltip("草を生やす範囲の幅(X)と奥行き(Z)(m)。このオブジェクトの位置が中心")]
        [SerializeField] private Vector2 _size = new Vector2(8f, 8f);
        [Tooltip("範囲のふちから、草を生やさない幅(m)")]
        [SerializeField, Min(0f)] private float _edgeMargin = 0.18f;

        [Header("密度")]
        [Tooltip("草を置く間隔(m)。小さいほど密になる。範囲が広いときは本数が増えすぎないよう注意")]
        [SerializeField, Min(0.04f)] private float _spacing = 0.3f;
        [Tooltip("全体の生えやすさ。1でそのまま、0.5で約半分")]
        [SerializeField, Range(0f, 1f)] private float _density = 1f;
        [Tooltip("密集・まばらのムラの細かさ。小さいほどムラが大きな塊になる")]
        [SerializeField, Min(0.01f)] private float _clusterScale = 0.42f;
        [Tooltip("乱数のシード。同じ値なら毎回同じ配置になる")]
        [SerializeField] private int _seed = 2409;

        [Header("大きさ・向き")]
        [Tooltip("大きさの倍率の最小(prefabの大きさに掛ける)")]
        [SerializeField, Min(0.01f)] private float _scaleMin = 0.4f;
        [Tooltip("大きさの倍率の最大(prefabの大きさに掛ける)")]
        [SerializeField, Min(0.01f)] private float _scaleMax = 1.2f;
        [Tooltip("地面の傾きに合わせて草を傾けるか")]
        [SerializeField] private bool _isAlignToNormal = false;
        [Tooltip("根元を地面に埋める深さ(m)")]
        [SerializeField, Min(0f)] private float _rootDepth = 0.025f;

        [Header("地面への配置")]
        [Tooltip("上からRaycastして地面に置くか。OFFならこのオブジェクトの高さの平面に置く")]
        [SerializeField] private bool _isRaycast = true;
        [Tooltip("草を生やす地面のLayer。ここに無いLayerに最初に当たった場所には生やさない")]
        [SerializeField] private LayerMask _groundLayers = ~0;
        [Tooltip("Raycastを始める高さ(このオブジェクトの高さから上へm)。これより低い遊具などの下には生えない。これより高い浮き足場は無視される")]
        [SerializeField, Min(0f)] private float _rayStartHeight = 2f;
        [Tooltip("このオブジェクトの高さから上下何mまでの地面に生やすか")]
        [SerializeField, Min(0f)] private float _heightRange = 0.5f;
        [Tooltip("この角度(度)より急な斜面には生やさない")]
        [SerializeField, Range(0f, 90f)] private float _maxSlope = 40f;

        [Header("LOD(中・遠距離用のメッシュがあるときだけ)")]
        [Tooltip("Off:LODなし / Instant:距離でパッと切り替え / CrossFade:溶かして切り替え(シェーダーが_GRASS_CROSSFADEに対応している必要あり)")]
        [SerializeField] private LodMode _lodMode = LodMode.Off;
        [Tooltip("CrossFadeにかける秒数")]
        [SerializeField, Min(0)] private float _fadeDuration = 0.3f;
        [Tooltip("この距離から中距離用メッシュにする(m)")]
        [SerializeField, Min(0)] private float _midDistance = 5f;
        [Tooltip("この距離から遠距離用メッシュにする(m)")]
        [SerializeField, Min(0)] private float _farDistance = 12f;
        [Tooltip("境目を行ったり来たりしたときにチラつかないための余裕(m)")]
        [SerializeField, Min(0)] private float _hysteresis = 0.5f;

        private const float TILE_SIZE = 4f;            //視錐台カリングの単位(m四方)
        private const int MAX_BATCH_SIZE = 500;        //1回の描画でまとめる最大本数
        private const int MAX_CELLS = 4000000;         //これより多い配置候補は作らない(固まり防止)
        private static readonly int FADE_ID = Shader.PropertyToID("_GrassFade");
        private static readonly int WIND_STRENGTH_ID = Shader.PropertyToID("_WindStrength");
        private static readonly int GUST_STRENGTH_ID = Shader.PropertyToID("_GustStrength");

        private readonly List<TypeData> _types = new List<TypeData>();
        private readonly List<Batch> _batches = new List<Batch>();
        private readonly Plane[] _planes = new Plane[6];
        private readonly RaycastHit[] _hitBuffer = new RaycastHit[16];
        private readonly Dictionary<Material, Material> _fadeMaterials = new Dictionary<Material, Material>();
        private ConditionalWeakTable<Camera, Transition[]> _transitions = new ConditionalWeakTable<Camera, Transition[]>();
        private MaterialPropertyBlock _fadeProperties;
        private bool _isDirty;
        private readonly HashSet<Material> _warnedMaterials = new HashSet<Material>();

        private readonly List<int> _plantOrder = new List<int>();
        private int _plantCount;

        private struct Transition
        {
            public Mesh _current;
            public Mesh _outgoing;
            public double _start;
        }

        public LodMode Detail
        {
            get => _lodMode;
            set
            {
                if (_lodMode == value) return;
                _lodMode = value;
                _transitions = new ConditionalWeakTable<Camera, Transition[]>();
            }
        }

        public DrawingMode Mode { get => _drawingMode; set => _drawingMode = value; }
        public int PlantCount => _plantCount;
        public int MaxPlantCount => _plantOrder.Count;
        public float MidDistance => _midDistance;
        public float FarDistance => _farDistance;

        public void SetMidDistance(float value) => _midDistance = Mathf.Clamp(value, 0, _farDistance);
        public void SetFarDistance(float value) => _farDistance = Mathf.Max(value, _midDistance);

        //描く本数を変える(0〜MaxPlantCount)。シャッフル済みなので減らしても列ごと抜けない
        public void SetPlantCount(int count)
        {
            count = Mathf.Clamp(count, 0, _plantOrder.Count);
            while (_plantCount < count)
                _batches[_plantOrder[_plantCount++]]._count++;
            while (_plantCount > count)
                _batches[_plantOrder[--_plantCount]]._count--;
        }

        //配置を作り直す(Inspectorの右上メニューからも呼べる)
        [ContextMenu("草を作り直す")]
        public void Rebuild()
        {
            _isDirty = false;
            _batches.Clear();
            _plantOrder.Clear();
            _types.Clear();
            _transitions = new ConditionalWeakTable<Camera, Transition[]>();
            _plantCount = 0;
            DestroyFadeMaterials();

            CollectTypes();
            if (_types.Count == 0)
                return;

            //Raycastの前に、動かしたオブジェクトの位置を物理側に反映しておく
            if (_isRaycast) Physics.SyncTransforms();
            AppendGrid();
            SetPlantCount(_plantOrder.Count);
        }

        private void OnEnable()
        {
            RenderPipelineManager.beginCameraRendering += Draw;
            //プレイ中はStartで作る(ほかのオブジェクトのコライダーがそろってから)
            if (!Application.isPlaying)
                Rebuild();
        }

        private void Start()
        {
            if (!Application.isPlaying) return;
            Rebuild();
        }

        private void Update()
        {
            //エディタで値やTransformが変わったら作り直す
            if (Application.isPlaying) return;
            if (!_isDirty && !transform.hasChanged) return;
            transform.hasChanged = false;
            Rebuild();
        }

        private void OnDisable()
        {
            RenderPipelineManager.beginCameraRendering -= Draw;
            DestroyFadeMaterials();
        }

        private void OnValidate()
        {
            _scaleMax = Mathf.Max(_scaleMax, _scaleMin);
            _isDirty = true;
        }

        private void OnDrawGizmosSelected()
        {
            //草を生やす範囲を表示
            Gizmos.color = new Color(0.3f, 1f, 0.3f, 0.8f);
            Gizmos.matrix = Matrix4x4.TRS(transform.position, GetAreaRotation(), Vector3.one);
            Gizmos.DrawWireCube(Vector3.zero, new Vector3(_size.x, _heightRange * 2f, _size.y));
            Gizmos.matrix = Matrix4x4.identity;
        }

        private Quaternion GetAreaRotation() => Quaternion.Euler(0f, transform.eulerAngles.y, 0f);

        //prefabから描画に使う情報を読み取る
        private void CollectTypes()
        {
            if (_grassTypes == null) return;
            foreach (var grassType in _grassTypes)
            {
                if (grassType == null || grassType.Prefab == null || grassType.Weight <= 0f) continue;
                if (!grassType.Prefab.TryGetComponent(out MeshFilter filter) || filter.sharedMesh == null) continue;
                if (!grassType.Prefab.TryGetComponent(out MeshRenderer meshRenderer)) continue;
                var materials = meshRenderer.sharedMaterials;
                if (materials.Length == 0 || materials[0] == null) continue;
                WarnIfNoInstancing(materials);

                _types.Add(new TypeData(grassType, filter.sharedMesh, materials,
                    grassType.Prefab.transform.localRotation, grassType.Prefab.transform.localScale));
            }
        }

        //Instancedなのにマテリアルの「Enable GPU Instancing」がOFFだと、1本ずつ描くことになってとても重いので警告する
        //同じマテリアルの警告は1回だけ出す
        private void WarnIfNoInstancing(Material[] materials)
        {
            if (_drawingMode != DrawingMode.Instanced) return;
            foreach (var material in materials)
            {
                if (material == null || material.enableInstancing) continue;
                if (!_warnedMaterials.Add(material)) continue;
                Debug.LogWarning($"{name}: マテリアル「{material.name}」の Enable GPU Instancing がOFFになってる。1本ずつ描くのでとても重くなる。マテリアルのInspectorでONにして", material);
            }
        }

        private void AppendGrid()
        {
            float usableWidth = Mathf.Max(0f, _size.x - 2f * _edgeMargin);
            float usableDepth = Mathf.Max(0f, _size.y - 2f * _edgeMargin);
            int cellsX = Mathf.CeilToInt(usableWidth / _spacing);
            int cellsZ = Mathf.CeilToInt(usableDepth / _spacing);
            if (cellsX <= 0 || cellsZ <= 0) return;
            if ((long)cellsX * cellsZ > MAX_CELLS)
            {
                Debug.LogWarning($"{name}: 草の配置候補が多すぎる({(long)cellsX * cellsZ})。範囲を狭めるか_spacingを大きくして", this);
                return;
            }

            int tilesX = Mathf.Max(1, Mathf.CeilToInt(_size.x / TILE_SIZE));
            int tilesZ = Mathf.Max(1, Mathf.CeilToInt(_size.y / TILE_SIZE));
            int tileCount = tilesX * tilesZ;
            //種類ごと・タイルごとに分ける
            var groups = new List<Matrix4x4>[_types.Count * tileCount];
            for (var i = 0; i < groups.Length; i++)
                groups[i] = new List<Matrix4x4>();

            float totalWeight = 0f;
            foreach (var type in _types)
                totalWeight += type._weight;

            var random = new System.Random(_seed);
            Vector3 center = transform.position;
            Quaternion areaRotation = GetAreaRotation();
            float cellX = usableWidth / cellsX;
            float cellZ = usableDepth / cellsZ;
            float minNormalY = Mathf.Cos(_maxSlope * Mathf.Deg2Rad);

            for (var z = 0; z < cellsZ; z++)
            for (var x = 0; x < cellsX; x++)
            {
                //乱数を使う順番は毎回同じにする(配置がシードで決まるように)
                float px = (x + 0.5f) * cellX - usableWidth * 0.5f + ((float)random.NextDouble() - 0.5f) * cellX * 0.55f;
                float pz = (z + 0.5f) * cellZ - usableDepth * 0.5f + ((float)random.NextDouble() - 0.5f) * cellZ * 0.55f;
                double fill = random.NextDouble();
                double typePick = random.NextDouble() * totalWeight;
                float scale = Mathf.Lerp(_scaleMin, _scaleMax, (float)random.NextDouble());
                float angle = (float)random.NextDouble() * 360f;

                float cluster = Mathf.PerlinNoise((px + 18f) * _clusterScale, (pz + 18f) * _clusterScale);
                if (fill > (0.56f + 0.42f * cluster) * _density)
                    continue;

                Vector3 basePoint = center + areaRotation * new Vector3(px, 0f, pz);
                Vector3 position = basePoint;
                Vector3 normal = Vector3.up;
                if (_isRaycast && !TryFindGround(basePoint, minNormalY, out position, out normal))
                    continue;

                int typeIndex = PickType(typePick);
                var type = _types[typeIndex];
                Quaternion tilt = _isAlignToNormal ? Quaternion.FromToRotation(Vector3.up, normal) : Quaternion.identity;
                Quaternion rotation = tilt * Quaternion.AngleAxis(angle, Vector3.up) * type._baseRotation;
                position -= normal * _rootDepth;
                var matrix = Matrix4x4.TRS(position, rotation, type._baseScale * scale);

                int tileX = Mathf.Clamp(Mathf.FloorToInt((px + _size.x * 0.5f) / TILE_SIZE), 0, tilesX - 1);
                int tileZ = Mathf.Clamp(Mathf.FloorToInt((pz + _size.y * 0.5f) / TILE_SIZE), 0, tilesZ - 1);
                groups[typeIndex * tileCount + tileZ * tilesX + tileX].Add(matrix);
            }

            for (var i = 0; i < groups.Length; i++)
            {
                var matrices = groups[i];
                if (matrices.Count == 0) continue;
                int typeIndex = i / tileCount;
                //タイルの中でシャッフルして、本数を減らしても列ごと抜けないようにする
                for (int j = matrices.Count - 1; j > 0; j--)
                {
                    int other = random.Next(j + 1);
                    (matrices[j], matrices[other]) = (matrices[other], matrices[j]);
                }
                for (var start = 0; start < matrices.Count; start += MAX_BATCH_SIZE)
                {
                    int count = Mathf.Min(MAX_BATCH_SIZE, matrices.Count - start);
                    var copy = new Matrix4x4[count];
                    matrices.CopyTo(start, copy, 0, count);
                    for (int j = 0; j < count; j++)
                        _plantOrder.Add(_batches.Count);
                    _batches.Add(new Batch(typeIndex, _types[typeIndex]._mesh, copy));
                }
            }

            //タイルをまたいで混ぜる
            for (int i = _plantOrder.Count - 1; i > 0; i--)
            {
                int other = random.Next(i + 1);
                (_plantOrder[i], _plantOrder[other]) = (_plantOrder[other], _plantOrder[i]);
            }
        }

        private int PickType(double pick)
        {
            for (int i = 0; i < _types.Count; i++)
            {
                pick -= _types[i]._weight;
                if (pick < 0) return i;
            }
            return _types.Count - 1;
        }

        //basePointの真上から下へRaycastして、草を生やせる地面を探す
        private bool TryFindGround(Vector3 basePoint, float minNormalY, out Vector3 position, out Vector3 normal)
        {
            position = basePoint;
            normal = Vector3.up;
            Vector3 origin = basePoint + Vector3.up * _rayStartHeight;
            float distance = _rayStartHeight + _heightRange;
            int hitCount = Physics.RaycastNonAlloc(origin, Vector3.down, _hitBuffer, distance, ~0, QueryTriggerInteraction.Ignore);

            //一番近いものを探す(ボールなど動く物理オブジェクトは無視)
            int nearest = -1;
            for (int i = 0; i < hitCount; i++)
            {
                var body = _hitBuffer[i].rigidbody;
                if (body != null && !body.isKinematic) continue;
                if (nearest < 0 || _hitBuffer[i].distance < _hitBuffer[nearest].distance)
                    nearest = i;
            }
            if (nearest < 0) return false;

            var hit = _hitBuffer[nearest];
            if ((_groundLayers.value & (1 << hit.collider.gameObject.layer)) == 0) return false;
            if (Mathf.Abs(hit.point.y - basePoint.y) > _heightRange) return false;
            if (hit.normal.y < minNormalY) return false;

            position = hit.point;
            normal = hit.normal;
            return true;
        }

        private Mesh SelectMesh(TypeData type, float distance, Mesh previous)
        {
            if (_lodMode == LodMode.Off || type._midMesh == null || type._farMesh == null)
                return type._mesh;

            //カメラが境目を行ったり来たりしても切り替えが暴れないようにする
            float far = Mathf.Max(_midDistance, _farDistance);
            float margin = Mathf.Min(_hysteresis, Mathf.Min(_midDistance, (far - _midDistance) * 0.5f));
            float nearLimit = _midDistance;
            float farLimit = far;
            if (previous != null)
            {
                nearLimit += previous == type._mesh ? margin : -margin;
                farLimit += previous == type._farMesh ? -margin : margin;
            }
            if (distance < nearLimit)
                return type._mesh;
            return distance < farLimit ? type._midMesh : type._farMesh;
        }

        private void Draw(ScriptableRenderContext context, Camera camera)
        {
            DrawCamera(camera, Time.timeAsDouble);
        }

        private void DrawCamera(Camera camera, double now)
        {
            if (camera.cameraType != CameraType.Game && camera.cameraType != CameraType.SceneView)
                return;
            if (_plantCount == 0)
                return;
            if (_drawingMode == DrawingMode.Instanced && !SystemInfo.supportsInstancing)
                return;

            GeometryUtility.CalculateFrustumPlanes(camera, _planes);
            if (!_transitions.TryGetValue(camera, out var states))
            {
                states = new Transition[_batches.Count];
                _transitions.Add(camera, states);
            }
            Vector3 eye = camera.transform.position;

            for (int i = 0; i < _batches.Count; i++)
            {
                var batch = _batches[i];
                if (batch._count == 0) continue;
                var type = _types[batch._typeIndex];
                //頂点シェーダーで揺れる葉も、カメラの表示範囲の判定に含める
                var bounds = batch._bounds;
                bounds.Expand(new Vector3(type._windMargin * 2f, 0f, type._windMargin * 2f));
                if (!GeometryUtility.TestPlanesAABB(_planes, bounds))
                    continue;

                ref var state = ref states[i];
                var next = SelectMesh(type, Vector3.Distance(eye, bounds.center), state._current);
                if (state._current != next)
                {
                    //途中で戻ったときは、両方のメッシュの見え具合をそのまま引き継ぐ
                    double elapsed = now - state._start;
                    bool isReverse = next == state._outgoing && elapsed < _fadeDuration;
                    state._outgoing = state._current;
                    state._current = next;
                    state._start = isReverse ? now - (_fadeDuration - elapsed) : now;
                }

                if (_lodMode != LodMode.CrossFade || state._outgoing == null ||
                    _fadeDuration <= 0 || now - state._start >= _fadeDuration)
                {
                    state._outgoing = null;
                    Submit(camera, bounds, type, state._current, batch, false);
                    continue;
                }

                if (_fadeProperties == null)
                    _fadeProperties = new MaterialPropertyBlock();
                float progress = Mathf.Clamp01((float)((now - state._start) / _fadeDuration));
                _fadeProperties.SetVector(FADE_ID, new Vector4(progress, 0, 0, 0));
                Submit(camera, bounds, type, state._outgoing, batch, true);
                _fadeProperties.SetVector(FADE_ID, new Vector4(progress, 1, 0, 0));
                Submit(camera, bounds, type, state._current, batch, true);
            }
        }

        private void Submit(Camera camera, Bounds bounds, TypeData type, Mesh mesh, Batch batch, bool isFade)
        {
            for (int subMesh = 0; subMesh < mesh.subMeshCount; subMesh++)
            {
                var material = type._materials[Mathf.Min(subMesh, type._materials.Length - 1)];
                if (material == null) continue;
                if (isFade) material = GetFadeMaterial(material);

                var parameters = new RenderParams(material)
                {
                    camera = camera,
                    layer = gameObject.layer,
                    shadowCastingMode = ShadowCastingMode.Off,
                    receiveShadows = _isReceiveShadows,
                    worldBounds = bounds
                };
                if (isFade) parameters.matProps = _fadeProperties;

                //マテリアルの「Enable GPU Instancing」がOFFなら1本ずつ描く
                if (_drawingMode == DrawingMode.Instanced && material.enableInstancing)
                    Graphics.RenderMeshInstanced(parameters, mesh, subMesh, batch._matrices, batch._count);
                else
                    for (int i = 0; i < batch._count; i++)
                        Graphics.RenderMesh(parameters, mesh, subMesh, batch._matrices[i]);
            }
        }

        //CrossFade中だけ使う、ピクセルを捨てるバリアントのマテリアル
        private Material GetFadeMaterial(Material source)
        {
            if (_fadeMaterials.TryGetValue(source, out var fade) && fade != null)
                return fade;
            fade = new Material(source) { hideFlags = HideFlags.HideAndDontSave };
            fade.EnableKeyword("_GRASS_CROSSFADE");
            _fadeMaterials[source] = fade;
            return fade;
        }

        private void DestroyFadeMaterials()
        {
            foreach (var fade in _fadeMaterials.Values)
            {
                if (fade == null) continue;
                if (Application.isPlaying) Destroy(fade);
                else DestroyImmediate(fade);
            }
            _fadeMaterials.Clear();
        }

        //草の種類ごとの、描画に使う情報
        private sealed class TypeData
        {
            public readonly Mesh _mesh;
            public readonly Mesh _midMesh;
            public readonly Mesh _farMesh;
            public readonly Material[] _materials;
            public readonly Quaternion _baseRotation;
            public readonly Vector3 _baseScale;
            public readonly float _weight;
            public readonly float _windMargin;

            public TypeData(GrassType grassType, Mesh mesh, Material[] materials, Quaternion baseRotation, Vector3 baseScale)
            {
                _mesh = mesh;
                _midMesh = grassType.MidMesh;
                _farMesh = grassType.FarMesh;
                _materials = materials;
                _baseRotation = baseRotation;
                _baseScale = baseScale;
                _weight = grassType.Weight;
                //風のプロパティが無いマテリアル(URP Litなど)は0
                var material = materials[0];
                _windMargin = (material.HasFloat(GUST_STRENGTH_ID) ? material.GetFloat(GUST_STRENGTH_ID) : 0f)
                    + (material.HasFloat(WIND_STRENGTH_ID) ? material.GetFloat(WIND_STRENGTH_ID) : 0f);
            }
        }

        private sealed class Batch
        {
            public int _count;
            public readonly int _typeIndex;
            public readonly Matrix4x4[] _matrices;
            public readonly Bounds _bounds;

            public Batch(int typeIndex, Mesh mesh, Matrix4x4[] matrices)
            {
                _typeIndex = typeIndex;
                _matrices = matrices;
                var bounds = new Bounds(matrices[0].MultiplyPoint3x4(mesh.bounds.center), Vector3.zero);
                foreach (var matrix in matrices)
                {
                    //回転した草も入るように、少し大きめの範囲をとる
                    Vector3 lossyScale = matrix.lossyScale;
                    float maxScale = Mathf.Max(Mathf.Abs(lossyScale.x), Mathf.Abs(lossyScale.y), Mathf.Abs(lossyScale.z));
                    float radius = mesh.bounds.extents.magnitude * maxScale;
                    bounds.Encapsulate(new Bounds(matrix.MultiplyPoint3x4(mesh.bounds.center), Vector3.one * radius * 2f));
                }
                _bounds = bounds;
            }
        }
    }
}
