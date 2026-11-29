#if UNITY_EDITOR
using System.Collections.Generic;
using BTLGame.Board;
using UnityEditor;
using UnityEngine;
using UnityEngine.UI;
using static BTLGame.EditorTools.UiKit;

namespace BTLGame.EditorTools
{
    /// <summary>
    /// Dựng bàn cờ 3D 32 ô (PRESENTATION) cho Scene Gameplay; được GameplaySceneBuilder gọi.
    /// Tên/loại/màu ô lấy từ BoardVisualCatalog (nguồn duy nhất, của nhóm B); luật và giá do Core quản lý.
    /// Mỗi ô là một BoardTileView để BoardView (Codex) đặt quân, chủ sở hữu và công trình theo trạng thái Core.
    /// Bố cục (người dùng đã chọn): ô 0 ở góc dưới-phải, đi theo chiều kim đồng hồ;
    /// góc 0/8/16/24 = Xuất phát / Nhà tù / Tổ chức sự kiện / Dịch chuyển.
    /// </summary>
    internal static class GameplayBoardBuilder
    {
        // Hình học: 4 góc 3x3, mỗi cạnh 7 ô rộng 2 x sâu 3.
        private const float Corner = 3f;
        private const float SideWidth = 2f;
        private const float Depth = 3f;
        private const float Half = 10f;
        private const float EdgeCenter = Half - Depth / 2f; // 8.5
        private const float SlabHeight = 0.4f;
        private const int TileCount = 32;
        private static readonly Color CreamColor = new Color(0.99f, 0.96f, 0.88f);
        private static readonly Color SandYellow = new Color(0.97f, 0.89f, 0.64f);

        private const string BuildingDir = "Assets/_Game/Prefabs/Buildings/";
        private const string TokenDir = "Assets/_Game/Prefabs/Characters/";

        private enum T { Start, City, Beach, Jail, Card, Festival, Teleport, Tax }

        private readonly struct Tile
        {
            public readonly T Type;
            public readonly string Name;
            public readonly Color Color;

            public Tile(T type, string name, Color color)
            {
                Type = type;
                Name = name;
                Color = color;
            }
        }

        private static T ToType(BoardTileAppearance a)
        {
            switch (a)
            {
                case BoardTileAppearance.Start: return T.Start;
                case BoardTileAppearance.City: return T.City;
                case BoardTileAppearance.Beach: return T.Beach;
                case BoardTileAppearance.Jail: return T.Jail;
                case BoardTileAppearance.Event: return T.Card;
                case BoardTileAppearance.Festival: return T.Festival;
                case BoardTileAppearance.Teleport: return T.Teleport;
                default: return T.Tax;
            }
        }

        private static Tile GetTile(int id)
        {
            var def = BoardVisualCatalog.Get(id);
            return new Tile(ToType(def.Appearance), def.DisplayName, def.Color);
        }

        internal static void Build(Transform root)
        {
            var tilesRoot = new GameObject("Tiles").transform;
            tilesRoot.SetParent(root, false);
            var tileViews = BuildTiles(tilesRoot, root);
            BuildCenter(root);
            BuildTitle(tilesRoot.parent.Find("Labels"));
            BuildSurroundings(root);
            var tokens = BuildTokens(root);

            // BoardView (Codex) điều khiển quân/chủ ô/công trình theo snapshot của Core; vị trí lấy từ Transform thật của từng ô.
            var view = root.gameObject.AddComponent<BoardView>();
            var so = new SerializedObject(view);
            var tilesProp = so.FindProperty("_tiles");
            tilesProp.arraySize = tileViews.Length;
            for (int i = 0; i < tileViews.Length; i++) tilesProp.GetArrayElementAtIndex(i).objectReferenceValue = tileViews[i];
            var tokensProp = so.FindProperty("_tokens");
            tokensProp.arraySize = tokens.Length;
            for (int i = 0; i < tokens.Length; i++) tokensProp.GetArrayElementAtIndex(i).objectReferenceValue = tokens[i];
            so.FindProperty("_tokenLift").floatValue = SlabHeight + 0.14f;
            so.FindProperty("_tokenSpread").floatValue = 0.45f;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>4 quân cờ từ prefab của nhóm (PlayerToken_*), phóng to cho vừa ô lớn; BoardView bật/tắt theo số người.</summary>
        private static PlayerTokenView[] BuildTokens(Transform root)
        {
            string[] names = { "Red", "Blue", "Gold", "Green" };
            var result = new PlayerTokenView[4];
            for (int i = 0; i < 4; i++)
            {
                var prefab = AssetDatabase.LoadAssetAtPath<GameObject>(TokenDir + "PlayerToken_" + names[i] + ".prefab");
                var go = (GameObject)PrefabUtility.InstantiatePrefab(prefab);
                go.name = "PlayerTokenSlot_" + i;
                go.transform.SetParent(root, false);
                go.transform.localScale = Vector3.one * 2.5f;
                result[i] = go.GetComponent<PlayerTokenView>();
                AddRoleCharacters(go, result[i]);
            }

            EqualizeCharacters(result);
            return result;
        }

        // Mỗi nghề một hình riêng (Kenney MiniCharacters), đúng thứ tự RoleId.
        private static readonly string[] RoleCharacters =
        {
            "female-c",   // Nhà Đầu Tư: sang trọng, đeo vòng cổ
            "male-d",     // Doanh Nhân: vest đen, cà vạt đỏ
            "male-e",     // Kỹ Sư: kính, đồ bảo hộ
            "female-d",   // Luật Sư: vest công sở
            "male-a",     // Banker: kính, áo xanh màu tiền
            "female-f"    // Nhà Chiến Lược: áo khoác tối
        };

        /// <summary>Thay hình có sẵn của prefab bằng 6 hình theo nghề (ẩn sẵn trừ hình đầu). Vòng màu ghế dưới chân giữ nguyên.</summary>
        private static void AddRoleCharacters(GameObject tokenObject, PlayerTokenView token)
        {
            PrefabUtility.UnpackPrefabInstance(tokenObject, PrefabUnpackMode.OutermostRoot, InteractionMode.AutomatedAction);
            Transform visual = tokenObject.transform.Find("VisualRoot");
            Transform original = visual.GetChild(0);
            Vector3 position = original.localPosition;
            Quaternion rotation = original.localRotation;
            Vector3 scale = original.localScale;
            while (visual.childCount > 0) Object.DestroyImmediate(visual.GetChild(0).gameObject);

            var so = new SerializedObject(token);
            var models = so.FindProperty("_roleModels");
            models.arraySize = RoleCharacters.Length;
            for (int i = 0; i < RoleCharacters.Length; i++)
            {
                var asset = AssetDatabase.LoadAssetAtPath<GameObject>(
                    "Assets/ThirdParty/Kenney/MiniCharacters/Models/FBX/character-" + RoleCharacters[i] + ".fbx");
                var model = (GameObject)PrefabUtility.InstantiatePrefab(asset, visual);
                model.name = "Role" + (i + 1) + "_" + RoleCharacters[i];
                model.transform.localPosition = position;
                model.transform.localRotation = rotation;
                model.transform.localScale = scale;
                models.GetArrayElementAtIndex(i).objectReferenceValue = model;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
        }

        /// <summary>Đưa mọi hình về cùng chiều cao (bằng hình cao nhất, đã tính của prefab cũ), chân chạm cùng một mặt.</summary>
        private static void EqualizeCharacters(PlayerTokenView[] tokens)
        {
            var models = new List<Transform>();
            foreach (PlayerTokenView token in tokens)
                foreach (Transform model in token.transform.Find("VisualRoot")) models.Add(model);

            float tallest = 0f;
            foreach (Transform model in models) tallest = Mathf.Max(tallest, ModelBounds(model).size.y);
            foreach (Transform model in models)
            {
                Bounds before = ModelBounds(model);
                if (before.size.y <= 0f) continue;
                model.localScale *= tallest / before.size.y;
                Bounds after = ModelBounds(model);
                model.position += Vector3.up * (model.parent.position.y - after.min.y);
            }

            foreach (PlayerTokenView token in tokens) token.SetRole(1);
        }

        private static Bounds ModelBounds(Transform model)
        {
            Renderer[] renderers = model.GetComponentsInChildren<Renderer>(true);
            if (renderers.Length == 0) return new Bounds();
            Bounds bounds = renderers[0].bounds;
            for (int i = 1; i < renderers.Length; i++) bounds.Encapsulate(renderers[i].bounds);
            return bounds;
        }

        // ------------------------------------------------------------ vị trí 32 ô

        /// <summary>Tâm ô, kích thước (x,z) và hướng vào trong (đơn vị). Ô 0 ở góc dưới-phải, đi theo kim đồng hồ.</summary>
        private static void Layout(int id, out Vector2 center, out Vector2 size, out Vector2 inward)
        {
            int side = id / 8;     // 0: cạnh dưới, 1: trái, 2: trên, 3: phải
            int index = id % 8;    // 0 = góc bắt đầu của cạnh, 1..7 = ô thường

            if (index == 0)
            {
                float cx = (side == 0 || side == 3) ? EdgeCenter : -EdgeCenter;
                float cz = (side == 0 || side == 1) ? -EdgeCenter : EdgeCenter;
                center = new Vector2(cx, cz);
                size = new Vector2(Corner, Corner);
                inward = new Vector2(-Mathf.Sign(cx), -Mathf.Sign(cz));
                return;
            }

            float along = -7f + (index - 1) * SideWidth + SideWidth / 2f; // -6 … +6
            switch (side)
            {
                case 0: // dưới: từ phải sang trái
                    center = new Vector2(-along, -EdgeCenter);
                    size = new Vector2(SideWidth, Depth);
                    inward = new Vector2(0f, 1f);
                    break;
                case 1: // trái: từ dưới lên
                    center = new Vector2(-EdgeCenter, along);
                    size = new Vector2(Depth, SideWidth);
                    inward = new Vector2(1f, 0f);
                    break;
                case 2: // trên: từ trái sang phải
                    center = new Vector2(along, EdgeCenter);
                    size = new Vector2(SideWidth, Depth);
                    inward = new Vector2(0f, -1f);
                    break;
                default: // phải: từ trên xuống
                    center = new Vector2(EdgeCenter, -along);
                    size = new Vector2(Depth, SideWidth);
                    inward = new Vector2(-1f, 0f);
                    break;
            }
        }

        private static BoardTileView[] BuildTiles(Transform tilesRoot, Transform root)
        {
            var views = new BoardTileView[TileCount];

            // Một Canvas world-space chung cho nhãn + hình in, nằm phẳng trên mặt bàn (đọc được từ camera phía -z).
            var canvasGo = new GameObject("Labels", typeof(RectTransform), typeof(Canvas));
            canvasGo.transform.SetParent(root, false);
            canvasGo.GetComponent<Canvas>().renderMode = RenderMode.WorldSpace;
            var crt = (RectTransform)canvasGo.transform;
            crt.sizeDelta = new Vector2(2200f, 2200f);
            crt.localScale = Vector3.one * 0.01f;
            crt.position = new Vector3(0f, SlabHeight + 0.075f, 0f);
            crt.rotation = Quaternion.Euler(90f, 0f, 0f);

            for (int id = 0; id < views.Length; id++)
            {
                var tile = GetTile(id);
                Layout(id, out var c, out var size, out var inward);
                bool corner = id % 8 == 0;
                Color accent = tile.Color; // = màu của "Body" trong catalog; BoardTileView.Bind tô lại đúng màu này lúc chạy
                string hex = ColorUtility.ToHtmlStringRGB(accent);
                Vector3 inward3 = new Vector3(inward.x, 0f, inward.y);

                var tileGo = new GameObject($"Tile_{id:00}_{tile.Name}");
                tileGo.transform.SetParent(tilesRoot, false);
                tileGo.transform.position = new Vector3(c.x, 0f, c.y);

                // "Body" = mặt ô, BoardTileView.Bind tô màu theo catalog. Mọi ô (kể cả thành phố/bãi biển) phủ KÍN màu cả ô.
                var bodyRenderer = SceneKit.Primitive(PrimitiveType.Cube, "Body", tileGo.transform, new Vector3(0f, SlabHeight / 2f, 0f),
                    new Vector3(size.x - 0.08f, SlabHeight, size.y - 0.08f), SceneKit.Mat("Tile_" + hex, accent)).GetComponent<Renderer>();

                // Bãi biển: nửa trong là biển (màu Body), nửa ngoài là cát vàng (nơi in chữ).
                if (tile.Type == T.Beach)
                {
                    bool alongZ = Mathf.Abs(inward.y) > 0.5f;
                    float half = ((alongZ ? size.y : size.x) - 0.08f) / 2f;
                    var sandSize = alongZ ? new Vector3(size.x - 0.08f, 0.02f, half) : new Vector3(half, 0.02f, size.y - 0.08f);
                    SceneKit.Primitive(PrimitiveType.Cube, "Sand", tileGo.transform,
                        -inward3 * (half / 2f) + new Vector3(0f, SlabHeight + 0.006f, 0f), sandSize, SceneKit.Mat("TileBase_Sand", SandYellow));
                }

                if (corner)
                {
                    AddCornerProp(tileGo.transform, tile.Type);
                }

                // Chủ sở hữu (thành phố/bãi biển): thanh màu mỏng ở mép ô, ẩn cho tới khi có chủ (BoardTileView.SetOwner).
                Renderer owner = null;
                Transform[] stages = new Transform[5];
                if (tile.Type == T.City || tile.Type == T.Beach)
                {
                    bool horizontal = Mathf.Abs(inward.y) > 0.5f;
                    var markerSize = horizontal ? new Vector3(size.x - 0.3f, 0.1f, 0.16f) : new Vector3(0.16f, 0.1f, size.y - 0.3f);
                    // Thanh màu chủ nằm dưới chân dòng giá: hàng dưới là mép ngoài, ba cạnh còn lại là mép trong (phía giữa bàn).
                    Vector3 footDirection = inward.y > 0.5f ? -inward3 : inward3;
                    var markerGo = SceneKit.Primitive(PrimitiveType.Cube, "OwnerMarker", tileGo.transform,
                        footDirection * (Depth / 2f - 0.14f) + new Vector3(0f, SlabHeight + 0.05f, 0f), markerSize, SceneKit.Mat("OwnerMarker", Color.white));
                    owner = markerGo.GetComponent<Renderer>();
                    markerGo.SetActive(false);
                }

                // Công trình Cọc/Nhà 1–3/Khách sạn từ prefab của nhóm, ẩn cho tới khi Core báo cấp tương ứng (chỉ thành phố).
                if (tile.Type == T.City)
                {
                    string[] names = { "Stake", "House1", "House2", "House3", "Hotel" };
                    float[] heights = { 1.0f, 0.8f, 1.29f, 1.77f, 2.48f }; // chiều cao thiết kế x 1,15 cho MỌI cấp (cùng tỉ lệ ngang)
                    for (int k = 0; k < 5; k++)
                    {
                        var holder = SceneKit.Spawn(BuildingDir + "Building_" + names[k] + ".prefab", tileGo.transform,
                            tileGo.transform.position + StructureOffset(inward) + new Vector3(0f, SlabHeight, 0f),
                            heights[k], StructureYaw(inward));
                        if (holder != null)
                        {
                            stages[k] = holder.transform;
                            holder.SetActive(false);
                        }
                    }
                }

                var view = tileGo.AddComponent<BoardTileView>();
                var so = new SerializedObject(view);
                so.FindProperty("_tileId").intValue = id;
                so.FindProperty("_bodyRenderer").objectReferenceValue = bodyRenderer;
                so.FindProperty("_ownerMarker").objectReferenceValue = owner;
                if (tile.Type == T.City) so.FindProperty("_festivalMarker").objectReferenceValue = BuildFestivalMarker(tileGo.transform, size, inward3);
                if (tile.Type == T.Beach)
                {
                    var accents = new System.Collections.Generic.List<Renderer>();
                    so.FindProperty("_ownerHut").objectReferenceValue = BuildBeachHut(tileGo.transform, inward3, accents);
                    var accentProp = so.FindProperty("_ownerHutAccents");
                    accentProp.arraySize = accents.Count;
                    for (int k = 0; k < accents.Count; k++) accentProp.GetArrayElementAtIndex(k).objectReferenceValue = accents[k];
                }
                var stagesProp = so.FindProperty("_propertyStages");
                stagesProp.arraySize = stages.Length;
                for (int k = 0; k < stages.Length; k++) stagesProp.GetArrayElementAtIndex(k).objectReferenceValue = stages[k];
                so.ApplyModifiedPropertiesWithoutUndo();
                views[id] = view;

                AddTileLabel(canvasGo.transform, view, tile, c, size, inward);
                if (tile.Type == T.City || tile.Type == T.Beach) AddRentBadge(canvasGo.transform, view, c, inward);
            }

            return views;
        }

        /// <summary>
        /// Nhãn/biểu tượng in trên mặt ô (đơn vị canvas = 100 × mét). Ô Xuất phát/Nhà tù/Tổ chức sự kiện/Dịch chuyển/Thẻ
        /// KHÔNG có chữ: Xuất phát = mũi tên chỉ chiều đi, Thẻ = vòng tròn nhiều màu, ba ô còn lại có mô hình 3D riêng.
        /// Thành phố chỉ có tên (không cờ). Ô cạnh trái/phải: chữ lệch ra ngoài, icon nằm trên dải màu phía trong.
        /// </summary>
        /// <summary>Chòi bãi biển (sàn gỗ, 4 cột, mái bậc và cờ) đặt phía biển của ô; mái và cờ được tô theo màu chủ lúc chạy. Mặc định ẩn.</summary>
        private static GameObject BuildBeachHut(Transform tile, Vector3 inward, System.Collections.Generic.List<Renderer> accents)
        {
            var hut = new GameObject("BeachHut").transform;
            hut.SetParent(tile, false);
            hut.localPosition = StructureOffset(new Vector2(inward.x, inward.z)) + new Vector3(0f, SlabHeight, 0f);
            hut.localRotation = Quaternion.Euler(0f, StructureYaw(new Vector2(inward.x, inward.z)), 0f);

            var wood = SceneKit.Mat("Hut_Wood", new Color(0.62f, 0.42f, 0.22f));
            var roof = SceneKit.Mat("Hut_Roof", Color.white);
            SceneKit.Primitive(PrimitiveType.Cube, "Floor", hut, new Vector3(0f, 0.1f, 0f), new Vector3(1.1f, 0.12f, 1.1f), wood);
            foreach (var p in new[] { new Vector2(-0.42f, -0.42f), new Vector2(0.42f, -0.42f), new Vector2(-0.42f, 0.42f), new Vector2(0.42f, 0.42f) })
                SceneKit.Primitive(PrimitiveType.Cylinder, "Post", hut, new Vector3(p.x, 0.5f, p.y), new Vector3(0.1f, 0.35f, 0.1f), wood);

            // Mái ba bậc thu nhỏ dần, trên đỉnh có cột cờ.
            float[] widths = { 1.35f, 0.95f, 0.55f };
            for (int i = 0; i < widths.Length; i++)
                accents.Add(SceneKit.Primitive(PrimitiveType.Cube, "Roof" + i, hut, new Vector3(0f, 0.92f + i * 0.17f, 0f),
                    new Vector3(widths[i], 0.17f, widths[i]), roof).GetComponent<Renderer>());
            SceneKit.Primitive(PrimitiveType.Cylinder, "Pole", hut, new Vector3(0f, 1.55f, 0f), new Vector3(0.06f, 0.2f, 0.06f), wood);
            accents.Add(SceneKit.Primitive(PrimitiveType.Cube, "Flag", hut, new Vector3(0.18f, 1.65f, 0f), new Vector3(0.32f, 0.2f, 0.05f), roof).GetComponent<Renderer>());

            hut.gameObject.SetActive(false);
            return hut.gameObject;
        }

        /// <summary>Dấu thành phố lễ hội cố định: viền đèn đỏ–vàng quanh ô và chùm bóng bay ở góc phía trong. Mặc định ẩn.</summary>
        private static GameObject BuildFestivalMarker(Transform tile, Vector2 size, Vector3 inward)
        {
            var marker = new GameObject("FestivalMarker").transform;
            marker.SetParent(tile, false);

            var red = SceneKit.Mat("Fest_Red", new Color(0.95f, 0.22f, 0.3f), 0.5f);
            var gold = SceneKit.Mat("Fest_Gold", new Color(1f, 0.78f, 0.1f), 0.5f);
            var pink = SceneKit.Mat("Fest_Pink", new Color(0.95f, 0.45f, 0.8f), 0.5f);
            var cord = SceneKit.Mat("Fest_String", new Color(0.35f, 0.35f, 0.4f));

            // Viền đèn: các chấm xen kẽ đỏ/vàng dọc bốn cạnh ô.
            float halfX = size.x / 2f - 0.14f;
            float halfZ = size.y / 2f - 0.14f;
            int index = 0;
            void Light(float x, float z)
                => SceneKit.Primitive(PrimitiveType.Sphere, "Light", marker, new Vector3(x, SlabHeight + 0.07f, z), Vector3.one * 0.17f,
                    index++ % 2 == 0 ? red : gold);
            int alongX = Mathf.RoundToInt(halfX * 2f / 0.34f);
            int alongZ = Mathf.RoundToInt(halfZ * 2f / 0.34f);
            for (int i = 0; i <= alongX; i++) Light(-halfX + i * halfX * 2f / alongX, -halfZ);
            for (int i = 1; i <= alongZ; i++) Light(halfX, -halfZ + i * halfZ * 2f / alongZ);
            for (int i = 1; i <= alongX; i++) Light(halfX - i * halfX * 2f / alongX, halfZ);
            for (int i = 1; i < alongZ; i++) Light(-halfX, halfZ - i * halfZ * 2f / alongZ);

            // Chùm ba bóng bay ở góc phía trong (không che chữ ở phía ngoài).
            bool alongZAxis = Mathf.Abs(inward.z) > 0.5f;
            Vector3 side = alongZAxis ? Vector3.right : Vector3.forward;
            float sideHalf = (alongZAxis ? size.x : size.y) / 2f;
            Vector3 corner = inward * (Depth / 2f - 0.32f) + side * (sideHalf - 0.32f);
            var offsets = new[] { new Vector3(-0.17f, 1.35f, 0f), new Vector3(0.17f, 1.5f, 0.05f), new Vector3(0f, 1.72f, -0.05f) };
            var colors = new[] { red, gold, pink };
            for (int i = 0; i < offsets.Length; i++)
            {
                Vector3 top = corner + offsets[i] + new Vector3(0f, SlabHeight, 0f);
                SceneKit.Primitive(PrimitiveType.Sphere, "Balloon", marker, top, new Vector3(0.34f, 0.42f, 0.34f), colors[i]);
                Vector3 root = corner + new Vector3(0f, SlabHeight, 0f);
                var line = SceneKit.Primitive(PrimitiveType.Cylinder, "String", marker, (top + root) / 2f,
                    new Vector3(0.025f, (top - root).magnitude / 2f, 0.025f), cord);
                line.transform.localRotation = Quaternion.FromToRotation(Vector3.up, top - root);
            }

            marker.gameObject.SetActive(false);
            return marker.gameObject;
        }

        // Cách xếp trên ô thành phố/bãi biển: công trình ở phía NGOÀI, rồi tên, rồi giá thuê. Hàng trên/dưới chữ nằm ngang;
        // cạnh trái/phải chữ xoay 90 độ chạy dọc theo cạnh, chân chữ hướng vào giữa bàn.
        private static bool IsSideTile(Vector2 inward) => Mathf.Abs(inward.x) > 0.5f;

        private static Vector3 StructureOffset(Vector2 inward)
            => IsSideTile(inward) ? new Vector3(-inward.x * 0.88f, 0f, 0f) : new Vector3(0f, 0f, 0.8f);

        // Mặt trước (cửa) của công trình quay vào giữa bàn ở hai cạnh bên.
        private static float StructureYaw(Vector2 inward) => IsSideTile(inward) ? (inward.x > 0f ? -90f : 90f) : 0f;

        // Hàng trên/dưới: chữ canh theo đáy khung, đáy nằm ngay trên ô giá thuê, nên tên dài hai dòng mọc lên trên chứ không bị che.
        private const float NameBottomY = -49f;
        private const float NameBoxHeight = 120f;

        private static Vector2 NamePosition(Vector2 center, Vector2 inward)
            => IsSideTile(inward) ? center + inward * 12f : center + new Vector2(0f, NameBottomY + NameBoxHeight / 2f);

        private static Vector2 RentPosition(Vector2 center, Vector2 inward)
            => IsSideTile(inward) ? center + inward * 78f : center + new Vector2(0f, -78f);

        private static Quaternion TileTextRotation(Vector2 inward)
            => IsSideTile(inward) ? Quaternion.Euler(0f, 0f, inward.x > 0f ? 90f : -90f) : Quaternion.identity;

        private static void AddTileLabel(Transform labelCanvas, BoardTileView view, Tile tile, Vector2 c, Vector2 size, Vector2 inward)
        {
            Vector2 center = c * 100f;

            switch (tile.Type)
            {
                case T.Start:
                    // Ô 0 → ô 1 đi về phía -x: mũi tên trắng quay 180°.
                    NewBadge(labelCanvas, "Arrow", Icon("arrow_right"), center, new Vector2(120f, 120f)).rectTransform.localRotation = Quaternion.Euler(0f, 0f, 180f);
                    return;
                case T.Jail:
                case T.Festival:
                case T.Teleport:
                    return; // mô hình 3D, không chữ
                case T.Card:
                    NewBadge(labelCanvas, "CardWheel", CardWheel, center, new Vector2(130f, 130f));
                    return;
                case T.Tax:
                    // Tờ giấy kẹp bút in phẳng lên mặt ô, không chữ.
                    NewBadge(labelCanvas, "TaxPaper", TaxPaper, center, new Vector2(150f, 150f));
                    return;
            }

            Vector2 textPos = NamePosition(center, inward);
            Vector2 textBox = IsSideTile(inward) ? new Vector2(190f, 60f) : new Vector2(Mathf.Min(size.x * 100f, 220f) - 10f, NameBoxHeight);

            // Thành phố và bãi biển chỉ có tên (không cờ, không icon).
            Text label = NewLabel(labelCanvas, "Name", tile.Name, Bold, 34, TextDark, textPos, textBox);
            label.rectTransform.localRotation = TileTextRotation(inward);
            if (!IsSideTile(inward))
            {
                label.alignment = TextAnchor.LowerCenter;
                label.lineSpacing = 0.85f;
            }
        }

        /// <summary>Ô giá thuê nền trắng, đặt ở chỗ không bị công trình che.</summary>
        private static void AddRentBadge(Transform labelCanvas, BoardTileView view, Vector2 c, Vector2 inward)
        {
            Vector2 position = RentPosition(c * 100f, inward);

            var badge = NewImage("Rent", labelCanvas, BtnGrey, Color.white, Vector2.zero, new Vector2(140f, 46f));
            badge.rectTransform.localPosition = new Vector3(position.x, position.y, 0f);
            badge.rectTransform.localRotation = TileTextRotation(inward);
            badge.raycastTarget = false;
            if (inward.y < -0.5f) badge.rectTransform.localScale = Vector3.one * 1.2f;   // hàng xa camera: phóng to cho dễ đọc
            var text = NewText("Value", badge.transform, string.Empty, Black, 28, Color.black, TextAnchor.MiddleCenter,
                new Vector2(0f, 2f), new Vector2(132f, 40f));
            text.resizeTextForBestFit = true;
            text.resizeTextMinSize = 16;
            text.resizeTextMaxSize = 28;
            text.raycastTarget = false;
            badge.gameObject.SetActive(false);

            var so = new SerializedObject(view);
            so.FindProperty("_rentBadge").objectReferenceValue = badge.gameObject;
            so.FindProperty("_rentText").objectReferenceValue = text;
            so.ApplyModifiedPropertiesWithoutUndo();
        }

        // ------------------------------------------------------------ mô hình 3D ở bốn góc

        private static void AddCornerProp(Transform tile, T type)
        {
            switch (type)
            {
                case T.Jail: BuildCage(tile); break;
                case T.Festival: BuildStadium(tile); break;
                case T.Teleport: BuildAirplane(tile); break;
            }
        }

        private static Transform PropRoot(Transform tile, string name)
        {
            var root = new GameObject(name).transform;
            root.SetParent(tile, false);
            root.localPosition = new Vector3(0f, SlabHeight, 0f);
            return root;
        }

        /// <summary>
        /// Sân vận động bầu dục (ô Tổ chức sự kiện), màu đặc pastel: tường ngoài xanh trời, khán đài trong hồng phấn,
        /// sân cỏ xanh có vòng giữa sân trắng, bốn cột đèn trắng đầu vàng bơ.
        /// </summary>
        private static void BuildStadium(Transform tile)
        {
            var root = PropRoot(tile, "Stadium");
            var wall = SceneKit.Mat("Stadium_Wall", new Color(0.6f, 0.78f, 0.95f), 0.4f);
            var seat = SceneKit.Mat("Stadium_Seat", new Color(0.95f, 0.7f, 0.78f), 0.3f);
            var field = SceneKit.Mat("Stadium_Field", new Color(0.5f, 0.82f, 0.52f), 0.3f);
            var line = SceneKit.Mat("Stadium_Line", new Color(0.97f, 0.98f, 1f), 0.3f);
            var pole = SceneKit.Mat("Stadium_Pole", new Color(0.96f, 0.96f, 1f), 0.5f);
            var lamp = SceneKit.Mat("Stadium_Lamp", new Color(0.99f, 0.9f, 0.55f), 0.6f);

            SceneKit.Primitive(PrimitiveType.Cylinder, "Field", root, new Vector3(0f, 0.04f, 0f), new Vector3(1.55f, 0.04f, 1.2f), field);
            SceneKit.Primitive(PrimitiveType.Cylinder, "CenterCircle", root, new Vector3(0f, 0.065f, 0f), new Vector3(0.55f, 0.01f, 0.42f), line);
            SceneKit.Primitive(PrimitiveType.Cylinder, "CenterFill", root, new Vector3(0f, 0.07f, 0f), new Vector3(0.48f, 0.01f, 0.36f), field);
            EllipseRing(root, "Wall", 22, 1.2f, 0.96f, 0.55f, 0.14f, 0.34f, wall);
            EllipseRing(root, "Seats", 18, 0.95f, 0.74f, 0.32f, 0.22f, 0.33f, seat);

            for (int i = 0; i < 4; i++)
            {
                float a = (45f + 90f * i) * Mathf.Deg2Rad;
                var p = new Vector3(Mathf.Cos(a) * 1.2f, 0f, Mathf.Sin(a) * 0.96f);
                SceneKit.Primitive(PrimitiveType.Cylinder, "Pole", root, p + new Vector3(0f, 0.5f, 0f), new Vector3(0.05f, 0.5f, 0.05f), pole);
                SceneKit.Primitive(PrimitiveType.Cube, "Light", root, p + new Vector3(0f, 1.03f, 0f), new Vector3(0.22f, 0.1f, 0.14f), lamp);
            }
        }

        /// <summary>Dựng một vòng elip bằng các khối ngắn xếp theo tiếp tuyến.</summary>
        private static void EllipseRing(Transform parent, string name, int count, float a, float b, float height, float thickness, float length, Material mat)
        {
            for (int i = 0; i < count; i++)
            {
                float t = Mathf.PI * 2f * i / count;
                var tangent = new Vector3(-a * Mathf.Sin(t), 0f, b * Mathf.Cos(t)).normalized;
                var go = SceneKit.Primitive(PrimitiveType.Cube, name + i, parent, new Vector3(a * Mathf.Cos(t), height / 2f, b * Mathf.Sin(t)), new Vector3(thickness, height, length), mat);
                go.transform.localRotation = Quaternion.LookRotation(tangent, Vector3.up);
            }
        }

        /// <summary>
        /// Máy bay dân dụng trên bệ đáp (ô Dịch chuyển): thân trắng, cánh/đuôi xanh pastel, cửa sổ xanh đậm, động cơ xám nhạt,
        /// ba bánh xe. Mũi hướng về phía +x, xoay nhẹ để nhìn đẹp từ camera.
        /// </summary>
        private static void BuildAirplane(Transform tile)
        {
            var root = PropRoot(tile, "Airplane");
            var pad = SceneKit.Mat("Plane_Pad", new Color(0.82f, 0.86f, 0.93f), 0.3f);
            var padRing = SceneKit.Mat("Plane_PadRing", new Color(0.97f, 0.97f, 1f), 0.3f);
            var body = SceneKit.Mat("Plane_Body", new Color(0.98f, 0.98f, 1f), 0.55f);
            var wing = SceneKit.Mat("Plane_Wing", new Color(0.55f, 0.76f, 0.95f), 0.5f);
            var accent = SceneKit.Mat("Plane_Accent", new Color(0.98f, 0.86f, 0.5f), 0.4f);
            var glass = SceneKit.Mat("Plane_Glass", new Color(0.25f, 0.33f, 0.5f), 0.8f);
            var engine = SceneKit.Mat("Plane_Engine", new Color(0.86f, 0.88f, 0.94f), 0.5f);
            var tyre = SceneKit.Mat("Plane_Tyre", new Color(0.25f, 0.27f, 0.33f), 0.2f);

            // Bệ đáp tròn có viền sáng.
            SceneKit.Primitive(PrimitiveType.Cylinder, "PadRing", root, new Vector3(0f, 0.025f, 0f), new Vector3(2.4f, 0.025f, 2.4f), padRing);
            SceneKit.Primitive(PrimitiveType.Cylinder, "Pad", root, new Vector3(0f, 0.035f, 0f), new Vector3(2.2f, 0.03f, 2.2f), pad);

            var plane = new GameObject("Plane").transform;
            plane.SetParent(root, false);
            plane.localRotation = Quaternion.Euler(0f, -22f, 0f);

            const float y = 0.4f; // cao độ trục thân

            // Thân (viên nang nằm dọc trục x) + kính buồng lái + cửa sổ khoang.
            var fuselage = SceneKit.Primitive(PrimitiveType.Capsule, "Fuselage", plane, new Vector3(0f, y, 0f), new Vector3(0.42f, 0.95f, 0.42f), body);
            fuselage.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            SceneKit.Primitive(PrimitiveType.Cube, "Cockpit", plane, new Vector3(0.66f, y + 0.1f, 0f), new Vector3(0.14f, 0.09f, 0.3f), glass);
            for (int i = 0; i < 5; i++)
            {
                float x = -0.55f + i * 0.2f;
                SceneKit.Primitive(PrimitiveType.Sphere, "WindowL" + i, plane, new Vector3(x, y + 0.06f, -0.205f), new Vector3(0.08f, 0.09f, 0.03f), glass);
                SceneKit.Primitive(PrimitiveType.Sphere, "WindowR" + i, plane, new Vector3(x, y + 0.06f, 0.205f), new Vector3(0.08f, 0.09f, 0.03f), glass);
            }

            // Cánh chính hơi xuôi sau + động cơ dưới cánh.
            var wingL = SceneKit.Primitive(PrimitiveType.Cube, "WingL", plane, new Vector3(0.05f, y - 0.06f, -0.62f), new Vector3(0.55f, 0.05f, 1.05f), wing);
            wingL.transform.localRotation = Quaternion.Euler(0f, 18f, 0f);
            var wingR = SceneKit.Primitive(PrimitiveType.Cube, "WingR", plane, new Vector3(0.05f, y - 0.06f, 0.62f), new Vector3(0.55f, 0.05f, 1.05f), wing);
            wingR.transform.localRotation = Quaternion.Euler(0f, -18f, 0f);
            foreach (float z in new[] { -0.6f, 0.6f })
            {
                var eng = SceneKit.Primitive(PrimitiveType.Cylinder, "Engine", plane, new Vector3(0.15f, y - 0.2f, z), new Vector3(0.17f, 0.2f, 0.17f), engine);
                eng.transform.localRotation = Quaternion.Euler(0f, 0f, 90f);
            }

            // Đuôi đứng (có vạch vàng nhạt) + cánh đuôi ngang.
            var fin = SceneKit.Primitive(PrimitiveType.Cube, "TailFin", plane, new Vector3(-0.8f, y + 0.32f, 0f), new Vector3(0.42f, 0.5f, 0.06f), wing);
            fin.transform.localRotation = Quaternion.Euler(0f, 0f, 18f);
            SceneKit.Primitive(PrimitiveType.Cube, "TailStripe", plane, new Vector3(-0.86f, y + 0.5f, 0f), new Vector3(0.2f, 0.12f, 0.075f), accent);
            var stabL = SceneKit.Primitive(PrimitiveType.Cube, "StabL", plane, new Vector3(-0.86f, y + 0.04f, -0.28f), new Vector3(0.3f, 0.04f, 0.46f), wing);
            stabL.transform.localRotation = Quaternion.Euler(0f, 15f, 0f);
            var stabR = SceneKit.Primitive(PrimitiveType.Cube, "StabR", plane, new Vector3(-0.86f, y + 0.04f, 0.28f), new Vector3(0.3f, 0.04f, 0.46f), wing);
            stabR.transform.localRotation = Quaternion.Euler(0f, -15f, 0f);

            // Ba bánh xe có trụ.
            foreach (var p in new[] { new Vector3(0.5f, 0f, 0f), new Vector3(-0.25f, 0f, -0.24f), new Vector3(-0.25f, 0f, 0.24f) })
            {
                SceneKit.Primitive(PrimitiveType.Cylinder, "Strut", plane, new Vector3(p.x, 0.2f, p.z), new Vector3(0.04f, 0.1f, 0.04f), engine);
                SceneKit.Primitive(PrimitiveType.Sphere, "Wheel", plane, new Vector3(p.x, 0.11f, p.z), Vector3.one * 0.13f, tyre);
            }
        }

        /// <summary>Lồng sắt: sàn thép, song đứng quanh 4 cạnh, khung đỉnh và ổ khóa vàng phía trước.</summary>
        private static void BuildCage(Transform tile)
        {
            var root = PropRoot(tile, "Cage");
            var metal = SceneKit.Mat("Cage_Metal", new Color(0.38f, 0.4f, 0.48f), 0.55f);
            var gold = SceneKit.Mat("Cage_Lock", new Color(0.96f, 0.78f, 0.3f), 0.6f);
            const float half = 0.85f, barY = 0.51f, topY = 0.97f;

            SceneKit.Primitive(PrimitiveType.Cube, "Floor", root, new Vector3(0f, 0.03f, 0f), new Vector3(1.9f, 0.06f, 1.9f), metal);

            for (int k = 0; k < 7; k++)
            {
                float t = -half + k * (half * 2f / 6f);
                SceneKit.Primitive(PrimitiveType.Cylinder, "BarF", root, new Vector3(t, barY, -half), new Vector3(0.07f, 0.45f, 0.07f), metal);
                SceneKit.Primitive(PrimitiveType.Cylinder, "BarB", root, new Vector3(t, barY, half), new Vector3(0.07f, 0.45f, 0.07f), metal);
                if (k > 0 && k < 6)
                {
                    SceneKit.Primitive(PrimitiveType.Cylinder, "BarL", root, new Vector3(-half, barY, t), new Vector3(0.07f, 0.45f, 0.07f), metal);
                    SceneKit.Primitive(PrimitiveType.Cylinder, "BarR", root, new Vector3(half, barY, t), new Vector3(0.07f, 0.45f, 0.07f), metal);
                }
            }

            foreach (float y in new[] { 0.5f, topY })
            {
                SceneKit.Primitive(PrimitiveType.Cube, "BeamF", root, new Vector3(0f, y, -half), new Vector3(1.8f, 0.06f, 0.06f), metal);
                SceneKit.Primitive(PrimitiveType.Cube, "BeamB", root, new Vector3(0f, y, half), new Vector3(1.8f, 0.06f, 0.06f), metal);
                SceneKit.Primitive(PrimitiveType.Cube, "BeamL", root, new Vector3(-half, y, 0f), new Vector3(0.06f, 0.06f, 1.8f), metal);
                SceneKit.Primitive(PrimitiveType.Cube, "BeamR", root, new Vector3(half, y, 0f), new Vector3(0.06f, 0.06f, 1.8f), metal);
            }

            SceneKit.Primitive(PrimitiveType.Cube, "TopCrossX", root, new Vector3(0f, topY, 0f), new Vector3(1.8f, 0.05f, 0.05f), metal);
            SceneKit.Primitive(PrimitiveType.Cube, "TopCrossZ", root, new Vector3(0f, topY, 0f), new Vector3(0.05f, 0.05f, 1.8f), metal);
            SceneKit.Primitive(PrimitiveType.Cube, "Lock", root, new Vector3(0f, 0.42f, -half - 0.05f), new Vector3(0.2f, 0.22f, 0.08f), gold);
        }

        // ------------------------------------------------------------ khu trung tâm + xung quanh

        /// <summary>Giữa bàn: quảng trường tròn quanh đài phun, bốn lối đi, hoa viền quanh và bốn khu phố đối xứng.</summary>
        private static void BuildCenter(Transform root)
        {
            var center = new GameObject("Center").transform;
            center.SetParent(root, false);
            const float ground = 0.24f;

            var grass = SceneKit.Mat("Lawn", new Color(0.45f, 0.78f, 0.38f));
            var paving = SceneKit.Mat("Paving", new Color(0.93f, 0.87f, 0.72f));
            var curb = SceneKit.Mat("Stone", new Color(0.85f, 0.83f, 0.78f));
            SceneKit.Primitive(PrimitiveType.Cube, "Lawn", center, new Vector3(0f, 0.12f, 0f), new Vector3(13.6f, 0.24f, 13.6f), grass);

            // Bốn lối đi lát đá nối quảng trường ra bốn cạnh bàn.
            SceneKit.Primitive(PrimitiveType.Cube, "WalkX", center, new Vector3(0f, ground + 0.01f, 0f), new Vector3(13.6f, 0.02f, 1.3f), paving);
            SceneKit.Primitive(PrimitiveType.Cube, "WalkZ", center, new Vector3(0f, ground + 0.012f, 0f), new Vector3(1.3f, 0.02f, 13.6f), paving);
            SceneKit.Primitive(PrimitiveType.Cylinder, "Plaza", center, new Vector3(0f, ground + 0.025f, 0f), new Vector3(6.6f, 0.025f, 6.6f), paving);

            // Đài phun nước + quả địa cầu.
            SceneKit.Primitive(PrimitiveType.Cylinder, "FountainBase", center, new Vector3(0f, 0.38f, 0f), new Vector3(4.2f, 0.13f, 4.2f), curb);
            SceneKit.Primitive(PrimitiveType.Cylinder, "FountainWater", center, new Vector3(0f, 0.49f, 0f), new Vector3(3.5f, 0.05f, 3.5f), SceneKit.Mat("Water", new Color(0.3f, 0.72f, 0.95f), 0.9f));
            SceneKit.Primitive(PrimitiveType.Cylinder, "Pedestal", center, new Vector3(0f, 0.9f, 0f), new Vector3(1.0f, 0.45f, 1.0f), SceneKit.Mat("Gold", new Color(0.95f, 0.75f, 0.2f), 0.6f));
            SceneKit.Primitive(PrimitiveType.Sphere, "Globe", center, new Vector3(0f, 2.15f, 0f), new Vector3(1.9f, 1.9f, 1.9f), SceneKit.Mat("Globe", new Color(0.2f, 0.55f, 0.95f), 0.7f));

            // Vòng hoa quanh quảng trường (chừa bốn lối đi).
            var petals = new[]
            {
                SceneKit.Mat("Flower_Red", new Color(0.95f, 0.32f, 0.38f)), SceneKit.Mat("Flower_Yellow", new Color(1f, 0.82f, 0.2f)),
                SceneKit.Mat("Flower_Pink", new Color(0.95f, 0.55f, 0.85f))
            };
            for (int i = 0; i < 48; i++)
            {
                float a = i / 48f * Mathf.PI * 2f;
                var p = new Vector3(Mathf.Cos(a) * 3.6f, ground + 0.12f, Mathf.Sin(a) * 3.6f);
                if (Mathf.Abs(p.x) < 0.85f || Mathf.Abs(p.z) < 0.85f) continue;
                SceneKit.Primitive(PrimitiveType.Sphere, "Flower", center, p, Vector3.one * 0.26f, petals[i % 3]);
            }

            // Bốn khu phố đối xứng. Nhà thấp để không che hàng ô phía xa.
            string[] houses = { "building-b", "building-e", "building-j", "building-l" };
            Vector2[] quadrant = { new Vector2(-1f, -1f), new Vector2(1f, -1f), new Vector2(-1f, 1f), new Vector2(1f, 1f) };
            for (int i = 0; i < 4; i++)
            {
                Vector2 q = quadrant[i];
                SceneKit.Spawn(SceneKit.Commercial + houses[i] + ".fbx", center, new Vector3(q.x * 4.6f, ground, q.y * 4.3f), 1.35f, q.y < 0f ? 180f : 0f);
                SceneKit.Spawn(SceneKit.Suburban + "tree-large.fbx", center, new Vector3(q.x * 6.0f, ground, q.y < 0f ? -5.9f : 4.7f), 1.3f, i * 37f);
                SceneKit.Spawn(SceneKit.Suburban + "tree-small.fbx", center, new Vector3(q.x * 2.2f, ground, q.y < 0f ? -5.7f : 4.5f), 1.0f, i * 53f);
                SceneKit.Spawn(SceneKit.Suburban + "tree-small.fbx", center, new Vector3(q.x * 5.9f, ground, q.y * 2.0f), 1.0f, i * 71f);
            }
        }

        /// <summary>Biển tên game in phẳng trên lối đi phía gần camera.</summary>
        private static void BuildTitle(Transform labelCanvas)
        {
            var plate = NewImage("Title", labelCanvas, BtnBlue, new Color(0.35f, 0.4f, 0.85f), Vector2.zero, new Vector2(460f, 120f));
            plate.rectTransform.localPosition = new Vector3(0f, -520f, 0f);
            plate.raycastTarget = false;
            var text = NewText("Text", plate.transform, "CỜ TỶ PHÚ", Black, 62, Gold, TextAnchor.MiddleCenter, new Vector2(0f, 4f), new Vector2(440f, 90f));
            text.raycastTarget = false;
        }

        /// <summary>Quanh bàn: viền đá ôm bàn cờ, hai hàng cây hai bên và phía sau, khu nhà dân ở ngoài cùng - tất cả đối xứng.</summary>
        private static void BuildSurroundings(Transform root)
        {
            var env = new GameObject("Surroundings").transform;
            env.SetParent(root, false);

            SceneKit.Primitive(PrimitiveType.Cube, "Ground", env, new Vector3(0f, -0.25f, 0f), new Vector3(80f, 0.5f, 60f), SceneKit.Mat("Ground", new Color(0.5f, 0.8f, 0.42f)));
            SceneKit.Primitive(PrimitiveType.Cube, "Frame", env, new Vector3(0f, 0.02f, 0f), new Vector3(21.6f, 0.08f, 21.6f), SceneKit.Mat("Paving", new Color(0.93f, 0.87f, 0.72f)));

            // Hàng cây sát viền bàn: hai bên và phía sau (phía trước để trống cho cụm xúc xắc).
            for (int i = 0; i < 7; i++)
            {
                float z = -9f + i * 3f;
                foreach (float x in new[] { -12.2f, 12.2f })
                    SceneKit.Spawn(SceneKit.Suburban + (i % 2 == 0 ? "tree-large" : "tree-small") + ".fbx", env, new Vector3(x, 0f, z), i % 2 == 0 ? 1.9f : 1.4f, i * 41f);
            }

            for (int i = 0; i < 9; i++)
            {
                float x = -12f + i * 3f;
                SceneKit.Spawn(SceneKit.Suburban + (i % 2 == 0 ? "tree-large" : "tree-small") + ".fbx", env, new Vector3(x, 0f, 12.6f), i % 2 == 0 ? 1.9f : 1.4f, i * 29f);
            }

            // Khu nhà dân: hai dãy hai bên và một dãy phía sau.
            string[] homes = { "building-type-a", "building-type-d", "building-type-g", "building-type-k", "building-type-n" };
            for (int i = 0; i < 5; i++)
            {
                float z = -8f + i * 5f;
                SceneKit.Spawn(SceneKit.Suburban + homes[i] + ".fbx", env, new Vector3(-17f, 0f, z), 2.4f, 90f);
                SceneKit.Spawn(SceneKit.Suburban + homes[(i + 2) % 5] + ".fbx", env, new Vector3(17f, 0f, z), 2.4f, 270f);
            }

            for (int i = 0; i < 7; i++)
                SceneKit.Spawn(SceneKit.Suburban + homes[(i + 1) % 5] + ".fbx", env, new Vector3(-15f + i * 5f, 0f, 17.5f), 2.4f, 180f);
        }

        // ------------------------------------------------------------ helper nhãn

        private static Text NewLabel(Transform parent, string name, string content, Font font, int size, Color color, Vector2 pos, Vector2 box)
        {
            var t = NewText(name, parent, content, font, size, color, TextAnchor.MiddleCenter, Vector2.zero, box);
            var rt = (RectTransform)t.transform;
            rt.localPosition = new Vector3(pos.x, pos.y, 0f);
            t.verticalOverflow = VerticalWrapMode.Truncate;
            t.resizeTextForBestFit = true;
            t.resizeTextMinSize = 12;
            t.resizeTextMaxSize = size;
            return t;
        }

        private static Image NewBadge(Transform parent, string name, Sprite sprite, Vector2 pos, Vector2 size)
        {
            var img = NewImage(name, parent, sprite, Color.white, Vector2.zero, size);
            img.rectTransform.localPosition = new Vector3(pos.x, pos.y, 0f);
            img.preserveAspect = true;
            img.raycastTarget = false;
            return img;
        }
    }
}
#endif
