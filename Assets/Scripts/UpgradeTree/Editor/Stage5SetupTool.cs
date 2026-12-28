using System;
using System.Collections.Generic;
using System.IO;
using System.Text;
using TMPro;
using UnityEditor;
using UnityEditor.SceneManagement;
using UnityEngine;
using UnityEngine.SceneManagement;
using UnityEngine.UI;

public static class Stage5SetupTool
{
    private const string NodesRootPath = "Assets/Data/UpgradeTree/Nodes";
    private const string TreeRootPath = "Assets/Data/UpgradeTree";
    private const string DefaultNodePrefabPath = "Assets/Prefabs/UI/UpgradeNodePrefab.prefab";

    private static readonly Color StoneDark = new(0.08f, 0.085f, 0.12f, 0.96f);
    private static readonly Color StonePanel = new(0.11f, 0.115f, 0.16f, 0.98f);
    private static readonly Color StoneCard = new(0.14f, 0.15f, 0.21f, 0.98f);
    private static readonly Color StoneInset = new(0.075f, 0.08f, 0.115f, 0.98f);
    private static readonly Color StoneOutline = new(0.03f, 0.035f, 0.055f, 1f);
    private static readonly Color StoneBorder = new(0.27f, 0.28f, 0.36f, 0.9f);
    private static readonly Color WarmCream = new(0.93f, 0.9f, 0.84f, 1f);
    private static readonly Color MutedSlate = new(0.64f, 0.64f, 0.7f, 1f);
    private static readonly Color WarmAmber = new(0.84f, 0.65f, 0.32f, 1f);

    private sealed class ModifierDef
    {
        public StatType StatType;
        public StatModifierOperation Operation;
        public float[] Values;
        public string Label;
        public string Suffix;
        public bool Negative;
        public string[] CustomDisplay;
    }

    private sealed class NodeDef
    {
        public string Id;
        public string FileName;
        public string Title;
        public string Description;
        public UpgradeBranchType Branch;
        public bool IsKeystone;
        public int MaxLevel;
        public int[] Costs;
        public float Radius;
        public float Angle;
        public RequirementLogicMode LogicMode = RequirementLogicMode.AND;
        public (string reqId, int reqLevel)[] Requirements;
        public ModifierDef[] Modifiers;
    }

    [MenuItem("Tools/Mayak/Stage 5: Собрать всё (24 узла + сцена + фиксы)")]
    public static void RunFullStage5Setup()
    {
        var nodes = GenerateAll24NodeAssets(CurrencyType.SleepAmber);
        var treeAsset = BindNodesToTreeAsset(nodes);
        var nodePrefab = SetupUpgradeNodePrefab();

        SetupTreePanelInScene(treeAsset, nodePrefab);
        FixRunResultUIInScene();
        FixHudAndOverlaysInScene();
        SetupEnemyPrefabs();
        SetupAmberPrefabs();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[Stage5SetupTool] Готово! Обновлены UI дерева, HUD/DamageOverlay, 24 узла и префабы. Сохрани сцену (Ctrl+S).");
    }

    [MenuItem("Tools/Mayak/Обновить только UI дерева и HUD")]
    public static void RefreshTreeUiAndHudOnly()
    {
        var nodePrefab = SetupUpgradeNodePrefab();
        var manager = UnityEngine.Object.FindFirstObjectByType<UpgradeTreeManager>(FindObjectsInactive.Include);
        var treeAsset = manager != null ? manager.TreeConfig : null;

        SetupTreePanelInScene(treeAsset, nodePrefab);
        FixRunResultUIInScene();
        FixHudAndOverlaysInScene();

        AssetDatabase.SaveAssets();
        AssetDatabase.Refresh();
        EditorSceneManager.MarkSceneDirty(SceneManager.GetActiveScene());

        Debug.Log("[Stage5SetupTool] UI дерева, DamageOverlay и StatusText обновлены. Сохрани сцену (Ctrl+S).");
    }

    [MenuItem("Tools/Mayak/Экспорт структуры сцены (scene_dump.txt)")]
    public static void ExportSceneDump()
    {
        var scene = SceneManager.GetActiveScene();
        var roots = scene.GetRootGameObjects();
        var sb = new StringBuilder(8192);

        sb.AppendLine($"SCENE: {scene.name} ({scene.path})");
        sb.AppendLine($"ROOT OBJECTS: {roots.Length}");
        sb.AppendLine(new string('=', 60));

        for (var i = 0; i < roots.Length; i++)
            DumpGameObjectRecursive(roots[i], 0, sb);

        var outPath = Path.GetFullPath(Path.Combine(Application.dataPath, "..", "scene_dump.txt"));
        File.WriteAllText(outPath, sb.ToString(), Encoding.UTF8);

        Debug.Log($"[Stage5SetupTool] Структура сцены сохранена в: {outPath} ({sb.Length} символов). Прикрепи этот файл в чат.");
        EditorUtility.RevealInFinder(outPath);
    }

    [MenuItem("Tools/Mayak/Валюта дерева → SleepAmber (для тестов Этапа 5)")]
    public static void SetAllNodesCurrencyToAmber() => SetAllNodesCurrency(CurrencyType.SleepAmber);

    [MenuItem("Tools/Mayak/Валюта дерева → PureLight (для Этапа 6)")]
    public static void SetAllNodesCurrencyToPureLight() => SetAllNodesCurrency(CurrencyType.PureLight);

    private static void DumpGameObjectRecursive(GameObject obj, int depth, StringBuilder sb)
    {
        var indent = new string(' ', depth * 2);
        var activeTag = obj.activeSelf ? string.Empty : " [OFF]";
        var layerName = LayerMask.LayerToName(obj.layer);
        sb.Append(indent).Append("- ").Append(obj.name).Append(activeTag);
        if (!string.IsNullOrEmpty(layerName) && layerName != "Default")
            sb.Append(" {layer:").Append(layerName).Append('}');

        if (obj.transform is RectTransform rt)
        {
            sb.Append($" rect(pos={rt.anchoredPosition.x:0.#},{rt.anchoredPosition.y:0.#} size={rt.sizeDelta.x:0.#}x{rt.sizeDelta.y:0.#})");
        }
        else
        {
            var p = obj.transform.localPosition;
            sb.Append($" pos({p.x:0.##},{p.y:0.##})");
        }

        sb.AppendLine();

        var components = obj.GetComponents<Component>();
        for (var i = 0; i < components.Length; i++)
        {
            var comp = components[i];
            if (comp == null)
            {
                sb.Append(indent).AppendLine("    * [MISSING SCRIPT]");
                continue;
            }

            if (comp is Transform || comp is CanvasRenderer) continue;

            var compType = comp.GetType();
            var enabledTag = comp is Behaviour b && !b.enabled ? " [disabled]" : string.Empty;
            sb.Append(indent).Append("    * ").Append(compType.Name).Append(enabledTag);

            if (comp is Image img)
            {
                var spr = img.sprite != null ? img.sprite.name : "none";
                sb.Append($" sprite={spr} color=({img.color.r:0.##},{img.color.g:0.##},{img.color.b:0.##},{img.color.a:0.##})");
            }
            else if (comp is SpriteRenderer sr)
            {
                var spr = sr.sprite != null ? sr.sprite.name : "none";
                sb.Append($" sprite={spr} sort={sr.sortingLayerName}:{sr.sortingOrder}");
            }
            else if (comp is TMP_Text tmp)
            {
                var preview = string.IsNullOrEmpty(tmp.text) ? string.Empty : tmp.text.Replace("\n", "\\n");
                if (preview.Length > 36) preview = preview.Substring(0, 36) + "...";
                sb.Append($" text=\"{preview}\" size={tmp.fontSize:0.#}");
            }
            else if (comp is MonoBehaviour && compType.Assembly.GetName().Name is "Assembly-CSharp" or "Game.Core")
            {
                DumpCustomMonoFields(comp, sb);
            }

            sb.AppendLine();
        }

        for (var c = 0; c < obj.transform.childCount; c++)
            DumpGameObjectRecursive(obj.transform.GetChild(c).gameObject, depth + 1, sb);
    }

    private static void DumpCustomMonoFields(Component comp, StringBuilder sb)
    {
        var so = new SerializedObject(comp);
        var prop = so.GetIterator();
        var enterChildren = true;
        var count = 0;

        while (prop.NextVisible(enterChildren))
        {
            enterChildren = false;
            if (prop.name == "m_Script") continue;

            if (prop.propertyType == SerializedPropertyType.ObjectReference)
            {
                var refName = prop.objectReferenceValue != null ? prop.objectReferenceValue.name : "NULL";
                sb.Append(count == 0 ? " [" : ", ").Append(prop.name).Append('=').Append(refName);
                count++;
            }
            else if (prop.propertyType == SerializedPropertyType.Enum)
            {
                var enumVal = prop.enumValueIndex >= 0 && prop.enumValueIndex < prop.enumDisplayNames.Length
                    ? prop.enumDisplayNames[prop.enumValueIndex]
                    : prop.enumValueIndex.ToString();
                sb.Append(count == 0 ? " [" : ", ").Append(prop.name).Append('=').Append(enumVal);
                count++;
            }
            else if (prop.propertyType == SerializedPropertyType.Boolean)
            {
                sb.Append(count == 0 ? " [" : ", ").Append(prop.name).Append('=').Append(prop.boolValue ? "1" : "0");
                count++;
            }
            else if (prop.propertyType == SerializedPropertyType.String && !string.IsNullOrEmpty(prop.stringValue))
            {
                var val = prop.stringValue.Length > 24 ? prop.stringValue.Substring(0, 24) + "..." : prop.stringValue;
                sb.Append(count == 0 ? " [" : ", ").Append(prop.name).Append("=\"").Append(val).Append('"');
                count++;
            }
        }

        if (count > 0) sb.Append(']');
    }

    private static void SetAllNodesCurrency(CurrencyType currency)
    {
        var guids = AssetDatabase.FindAssets("t:UpgradeNodeSO", new[] { NodesRootPath });
        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var node = AssetDatabase.LoadAssetAtPath<UpgradeNodeSO>(path);
            if (node == null) continue;

            var so = new SerializedObject(node);
            so.FindProperty("costCurrency").enumValueIndex = (int)currency;
            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(node);
        }

        AssetDatabase.SaveAssets();
        Debug.Log($"[Stage5SetupTool] Валюта обновлена на {currency} у узлов: {guids.Length}.");
    }

    private static List<UpgradeNodeSO> GenerateAll24NodeAssets(CurrencyType defaultCurrency)
    {
        var defs = BuildNodeDefinitions();
        var createdMap = new Dictionary<string, UpgradeNodeSO>(defs.Count);
        var result = new List<UpgradeNodeSO>(defs.Count);

        for (var i = 0; i < defs.Count; i++)
        {
            var def = defs[i];
            var folder = $"{NodesRootPath}/{GetBranchFolder(def.Branch)}";
            EnsureFolder(folder);

            var assetPath = $"{folder}/{def.FileName}.asset";
            var node = AssetDatabase.LoadAssetAtPath<UpgradeNodeSO>(assetPath);
            if (node == null)
            {
                node = ScriptableObject.CreateInstance<UpgradeNodeSO>();
                AssetDatabase.CreateAsset(node, assetPath);
            }

            var so = new SerializedObject(node);
            so.FindProperty("id").stringValue = def.Id;
            so.FindProperty("title").stringValue = def.Title;
            so.FindProperty("description").stringValue = def.Description;
            so.FindProperty("branch").enumValueIndex = (int)def.Branch;
            so.FindProperty("isKeystone").boolValue = def.IsKeystone;
            so.FindProperty("maxLevel").intValue = def.MaxLevel;
            so.FindProperty("costCurrency").enumValueIndex = (int)defaultCurrency;
            so.FindProperty("baseCost").intValue = def.Costs.Length > 0 ? def.Costs[0] : 10;
            so.FindProperty("costMultiplier").floatValue = 1.5f;

            var costsProp = so.FindProperty("costsByLevel");
            costsProp.arraySize = def.Costs.Length;
            for (var c = 0; c < def.Costs.Length; c++)
                costsProp.GetArrayElementAtIndex(c).intValue = def.Costs[c];

            so.FindProperty("coordinates.radius").floatValue = def.Radius;
            so.FindProperty("coordinates.angleDegrees").floatValue = def.Angle;
            so.FindProperty("logicMode").enumValueIndex = (int)def.LogicMode;

            var modsProp = so.FindProperty("modifiers");
            modsProp.arraySize = def.Modifiers.Length;
            for (var m = 0; m < def.Modifiers.Length; m++)
            {
                var modDef = def.Modifiers[m];
                var elem = modsProp.GetArrayElementAtIndex(m);
                elem.FindPropertyRelative("statType").intValue = (int)modDef.StatType;
                elem.FindPropertyRelative("operation").enumValueIndex = (int)modDef.Operation;
                elem.FindPropertyRelative("valuePerLevel").floatValue = modDef.Values.Length > 0 ? modDef.Values[0] : 0f;
                elem.FindPropertyRelative("effectLabel").stringValue = modDef.Label ?? string.Empty;
                elem.FindPropertyRelative("valueSuffix").stringValue = modDef.Suffix ?? string.Empty;
                elem.FindPropertyRelative("displayAsNegative").boolValue = modDef.Negative;

                var valsProp = elem.FindPropertyRelative("valuesByLevel");
                valsProp.arraySize = modDef.Values.Length;
                for (var v = 0; v < modDef.Values.Length; v++)
                    valsProp.GetArrayElementAtIndex(v).floatValue = modDef.Values[v];

                var customProp = elem.FindPropertyRelative("customDisplayByLevel");
                var customCount = modDef.CustomDisplay != null ? modDef.CustomDisplay.Length : 0;
                customProp.arraySize = customCount;
                for (var d = 0; d < customCount; d++)
                    customProp.GetArrayElementAtIndex(d).stringValue = modDef.CustomDisplay[d];
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(node);

            createdMap[def.Id] = node;
            result.Add(node);
        }

        //второй проход связывает зависимости когда все ассеты уже существуют
        for (var i = 0; i < defs.Count; i++)
        {
            var def = defs[i];
            var node = createdMap[def.Id];
            var so = new SerializedObject(node);
            var reqsProp = so.FindProperty("requirements");
            var reqCount = def.Requirements != null ? def.Requirements.Length : 0;
            reqsProp.arraySize = reqCount;

            for (var r = 0; r < reqCount; r++)
            {
                var elem = reqsProp.GetArrayElementAtIndex(r);
                createdMap.TryGetValue(def.Requirements[r].reqId, out var reqNode);
                elem.FindPropertyRelative("requiredNode").objectReferenceValue = reqNode;
                elem.FindPropertyRelative("requiredLevel").intValue = def.Requirements[r].reqLevel;
            }

            so.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(node);
        }

        return result;
    }

    private static UpgradeTreeSO BindNodesToTreeAsset(List<UpgradeNodeSO> nodes)
    {
        var manager = UnityEngine.Object.FindFirstObjectByType<UpgradeTreeManager>(FindObjectsInactive.Include);
        UpgradeTreeSO treeAsset = null;

        if (manager != null)
        {
            var mgrSo = new SerializedObject(manager);
            treeAsset = mgrSo.FindProperty("treeConfig").objectReferenceValue as UpgradeTreeSO;
        }

        if (treeAsset == null)
        {
            EnsureFolder(TreeRootPath);
            var path = $"{TreeRootPath}/UpgradeTree_Main.asset";
            treeAsset = AssetDatabase.LoadAssetAtPath<UpgradeTreeSO>(path);
            if (treeAsset == null)
            {
                treeAsset = ScriptableObject.CreateInstance<UpgradeTreeSO>();
                AssetDatabase.CreateAsset(treeAsset, path);
            }
        }

        var treeSo = new SerializedObject(treeAsset);
        var listProp = treeSo.FindProperty("allNodes");
        listProp.arraySize = nodes.Count;
        for (var i = 0; i < nodes.Count; i++)
            listProp.GetArrayElementAtIndex(i).objectReferenceValue = nodes[i];

        treeSo.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(treeAsset);

        if (manager != null)
        {
            var mgrSo = new SerializedObject(manager);
            mgrSo.FindProperty("treeConfig").objectReferenceValue = treeAsset;
            mgrSo.ApplyModifiedPropertiesWithoutUndo();
            EditorUtility.SetDirty(manager);
        }

        return treeAsset;
    }

    private static UpgradeNodeUI SetupUpgradeNodePrefab()
    {
        var existingView = UnityEngine.Object.FindFirstObjectByType<UpgradeTreeView>(FindObjectsInactive.Include);
        string prefabPath = null;

        if (existingView != null)
        {
            var viewSo = new SerializedObject(existingView);
            var existingPrefab = viewSo.FindProperty("nodePrefab").objectReferenceValue as UpgradeNodeUI;
            if (existingPrefab != null)
                prefabPath = AssetDatabase.GetAssetPath(existingPrefab);
        }

        if (string.IsNullOrEmpty(prefabPath))
        {
            EnsureFolder("Assets/Prefabs/UI");
            prefabPath = DefaultNodePrefabPath;
        }

        var font = ResolveFont();
        var isNew = AssetDatabase.LoadAssetAtPath<GameObject>(prefabPath) == null;
        var root = isNew
            ? new GameObject("UpgradeNodePrefab", typeof(RectTransform))
            : PrefabUtility.LoadPrefabContents(prefabPath);

        try
        {
            for (var i = root.transform.childCount - 1; i >= 0; i--)
                UnityEngine.Object.DestroyImmediate(root.transform.GetChild(i).gameObject);

            var rootImg = root.GetComponent<Image>();
            if (rootImg != null)
                UnityEngine.Object.DestroyImmediate(rootImg);

            var rootRt = root.GetComponent<RectTransform>();
            rootRt.anchorMin = new Vector2(0.5f, 0.5f);
            rootRt.anchorMax = new Vector2(0.5f, 0.5f);
            rootRt.pivot = new Vector2(0.5f, 0.5f);
            rootRt.sizeDelta = new Vector2(108f, 108f);
            rootRt.localScale = Vector3.one;

            var canvasGroup = GetOrAdd<CanvasGroup>(root);
            var button = GetOrAdd<Button>(root);
            var nav = button.navigation;
            nav.mode = Navigation.Mode.None;
            button.navigation = nav;
            button.transition = Selectable.Transition.None;

            var selectionFrameRt = CreateRect("SelectionFrame", root.transform);
            Stretch(selectionFrameRt, -4f, -4f, -4f, -4f);
            var selectionImg = selectionFrameRt.gameObject.AddComponent<Image>();
            selectionImg.color = WarmCream;
            selectionImg.raycastTarget = false;
            selectionImg.enabled = false;

            var outerOutlineRt = CreateRect("OuterOutline", root.transform);
            Stretch(outerOutlineRt, -2f, -2f, -2f, -2f);
            var outerOutlineImg = outerOutlineRt.gameObject.AddComponent<Image>();
            outerOutlineImg.color = StoneOutline;
            outerOutlineImg.raycastTarget = false;

            var borderRt = CreateRect("Border", root.transform);
            Stretch(borderRt, 0f, 0f, 0f, 0f);
            var borderImg = borderRt.gameObject.AddComponent<Image>();
            borderImg.color = StoneBorder;
            borderImg.raycastTarget = false;

            var bgRt = CreateRect("Background", root.transform);
            Stretch(bgRt, 2f, 2f, 2f, 2f);
            var bgImg = bgRt.gameObject.AddComponent<Image>();
            bgImg.color = StoneCard;
            bgImg.raycastTarget = true;
            button.targetGraphic = bgImg;

            //тонкая внутренняя рамка вместо яркого значка для ключевых узлов
            var keystoneRt = CreateRect("KeystoneInnerFrame", root.transform);
            Stretch(keystoneRt, 5f, 5f, 5f, 5f);
            var keystoneOutline = keystoneRt.gameObject.AddComponent<Image>();
            keystoneOutline.color = new Color(WarmAmber.r, WarmAmber.g, WarmAmber.b, 0.2f);
            keystoneOutline.raycastTarget = false;
            var keystoneInner = CreateRect("InnerMask", keystoneRt);
            Stretch(keystoneInner, 1f, 1f, 1f, 1f);
            var keystoneInnerImg = keystoneInner.gameObject.AddComponent<Image>();
            keystoneInnerImg.color = StoneCard;
            keystoneInnerImg.raycastTarget = false;
            keystoneRt.gameObject.SetActive(false);

            var iconRt = CreateRect("Icon", root.transform);
            iconRt.anchorMin = new Vector2(0.5f, 0.5f);
            iconRt.anchorMax = new Vector2(0.5f, 0.5f);
            iconRt.anchoredPosition = new Vector2(0f, 14f);
            iconRt.sizeDelta = new Vector2(34f, 34f);
            var iconImg = iconRt.gameObject.AddComponent<Image>();
            iconImg.raycastTarget = false;
            iconImg.preserveAspect = true;
            iconRt.gameObject.SetActive(false);

            var titleText = CreateText("TitleText", root.transform, font, "Узел", 13f, TextAlignmentOptions.Center, WarmCream);
            Stretch(titleText.rectTransform, 8f, 8f, 10f, 30f);
            titleText.enableAutoSizing = true;
            titleText.fontSizeMin = 10f;
            titleText.fontSizeMax = 14f;

            var footerLineRt = CreateRect("FooterDivider", root.transform);
            footerLineRt.anchorMin = new Vector2(0f, 0f);
            footerLineRt.anchorMax = new Vector2(1f, 0f);
            footerLineRt.pivot = new Vector2(0.5f, 0f);
            footerLineRt.offsetMin = new Vector2(12f, 26f);
            footerLineRt.offsetMax = new Vector2(-12f, 27f);
            var footerLineImg = footerLineRt.gameObject.AddComponent<Image>();
            footerLineImg.color = new Color(StoneBorder.r, StoneBorder.g, StoneBorder.b, 0.45f);
            footerLineImg.raycastTarget = false;

            var levelText = CreateText("LevelText", root.transform, font, "0/3", 12f, TextAlignmentOptions.Center, MutedSlate);
            levelText.rectTransform.anchorMin = new Vector2(0f, 0f);
            levelText.rectTransform.anchorMax = new Vector2(0.5f, 0f);
            levelText.rectTransform.offsetMin = new Vector2(6f, 4f);
            levelText.rectTransform.offsetMax = new Vector2(-2f, 24f);

            var costText = CreateText("CostText", root.transform, font, "20", 12f, TextAlignmentOptions.Center, WarmAmber);
            costText.rectTransform.anchorMin = new Vector2(0.5f, 0f);
            costText.rectTransform.anchorMax = new Vector2(1f, 0f);
            costText.rectTransform.offsetMin = new Vector2(2f, 4f);
            costText.rectTransform.offsetMax = new Vector2(-6f, 24f);

            var nodeUi = GetOrAdd<UpgradeNodeUI>(root);
            var nodeSo = new SerializedObject(nodeUi);
            nodeSo.FindProperty("rectTransform").objectReferenceValue = rootRt;
            nodeSo.FindProperty("button").objectReferenceValue = button;
            nodeSo.FindProperty("canvasGroup").objectReferenceValue = canvasGroup;
            nodeSo.FindProperty("backgroundImage").objectReferenceValue = bgImg;
            nodeSo.FindProperty("branchAccentImage").objectReferenceValue = borderImg;
            nodeSo.FindProperty("selectionFrameImage").objectReferenceValue = selectionImg;
            nodeSo.FindProperty("iconImage").objectReferenceValue = iconImg;
            nodeSo.FindProperty("keystoneBadge").objectReferenceValue = keystoneRt.gameObject;
            nodeSo.FindProperty("titleText").objectReferenceValue = titleText;
            nodeSo.FindProperty("levelText").objectReferenceValue = levelText;
            nodeSo.FindProperty("costText").objectReferenceValue = costText;
            nodeSo.ApplyModifiedPropertiesWithoutUndo();

            PrefabUtility.SaveAsPrefabAsset(root, prefabPath);
        }
        finally
        {
            if (isNew)
                UnityEngine.Object.DestroyImmediate(root);
            else
                PrefabUtility.UnloadPrefabContents(root);
        }

        return AssetDatabase.LoadAssetAtPath<UpgradeNodeUI>(prefabPath);
    }

    private static void SetupTreePanelInScene(UpgradeTreeSO treeAsset, UpgradeNodeUI nodePrefab)
    {
        var treeView = UnityEngine.Object.FindFirstObjectByType<UpgradeTreeView>(FindObjectsInactive.Include);
        if (treeView == null)
        {
            Debug.LogWarning("[Stage5SetupTool] На сцене не найден UpgradeTreeView (TreePanel).");
            return;
        }

        var font = ResolveFont();
        var treePanel = treeView.gameObject;
        var treePanelTransform = treePanel.transform;

        var panelImg = treePanel.GetComponent<Image>();
        if (panelImg != null)
            panelImg.color = new Color(0.04f, 0.045f, 0.07f, 0.92f);

        var treeManager = UnityEngine.Object.FindFirstObjectByType<UpgradeTreeManager>(FindObjectsInactive.Include);
        var currencyManager = UnityEngine.Object.FindFirstObjectByType<CurrencyManager>(FindObjectsInactive.Include);

        var existingLines = FindChildRecursive(treePanelTransform, "LinesContainer") as RectTransform;
        var existingNodes = FindChildRecursive(treePanelTransform, "NodesContainer") as RectTransform;

        var viewportTr = treePanelTransform.Find("TreeViewport");
        var viewportRt = viewportTr != null ? viewportTr as RectTransform : CreateRect("TreeViewport", treePanelTransform);
        Stretch(viewportRt, 20f, 380f, 20f, 20f);

        var viewportImg = GetOrAdd<Image>(viewportRt.gameObject);
        viewportImg.color = StoneDark;
        viewportImg.raycastTarget = true;
        GetOrAdd<RectMask2D>(viewportRt.gameObject);
        var viewportCtrl = GetOrAdd<UpgradeTreeViewportController>(viewportRt.gameObject);

        var contentTr = viewportRt.Find("TreeContent");
        var contentRt = contentTr != null ? contentTr as RectTransform : CreateRect("TreeContent", viewportRt);
        CenterRect(contentRt);
        contentRt.sizeDelta = new Vector2(100f, 100f);

        if (existingLines == null)
            existingLines = CreateRect("LinesContainer", contentRt);
        else
            existingLines.SetParent(contentRt, false);

        if (existingNodes == null)
            existingNodes = CreateRect("NodesContainer", contentRt);
        else
            existingNodes.SetParent(contentRt, false);

        CenterRect(existingLines);
        CenterRect(existingNodes);
        existingLines.SetSiblingIndex(0);

        //декоративный маркер центра чтобы 4 ветки визуально сходились к одной точке
        var oldCenterMark = contentRt.Find("CenterAltarMark");
        if (oldCenterMark != null)
            UnityEngine.Object.DestroyImmediate(oldCenterMark.gameObject);

        var centerMarkRt = CreateRect("CenterAltarMark", contentRt);
        CenterRect(centerMarkRt);
        centerMarkRt.sizeDelta = new Vector2(76f, 76f);
        centerMarkRt.localRotation = Quaternion.Euler(0f, 0f, 45f);
        var centerMarkBorder = centerMarkRt.gameObject.AddComponent<Image>();
        centerMarkBorder.color = StoneBorder;
        centerMarkBorder.raycastTarget = false;
        var centerMarkInner = CreateRect("Inner", centerMarkRt);
        Stretch(centerMarkInner, 2f, 2f, 2f, 2f);
        var centerMarkBg = centerMarkInner.gameObject.AddComponent<Image>();
        centerMarkBg.color = StonePanel;
        centerMarkBg.raycastTarget = false;
        var centerLabel = CreateText("Label", centerMarkInner, font, "АЛТАРЬ", 11f, TextAlignmentOptions.Center, MutedSlate);
        Stretch(centerLabel.rectTransform, 0f, 0f, 0f, 0f);
        centerLabel.rectTransform.localRotation = Quaternion.Euler(0f, 0f, -45f);
        centerMarkRt.SetSiblingIndex(1);

        existingNodes.SetSiblingIndex(2);

        var oldCenterBtn = treePanelTransform.Find("CenterViewButton");
        if (oldCenterBtn != null)
            UnityEngine.Object.DestroyImmediate(oldCenterBtn.gameObject);

        var centerButton = CreateStyledButton("CenterViewButton", treePanelTransform, font, "В центр", StoneCard, out var centerLbl);
        centerLbl.fontSize = 14f;
        var centerBtnRt = centerButton.GetComponent<RectTransform>();
        centerBtnRt.anchorMin = new Vector2(0f, 0f);
        centerBtnRt.anchorMax = new Vector2(0f, 0f);
        centerBtnRt.pivot = new Vector2(0f, 0f);
        centerBtnRt.anchoredPosition = new Vector2(36f, 36f);
        centerBtnRt.sizeDelta = new Vector2(110f, 36f);

        var vpSo = new SerializedObject(viewportCtrl);
        vpSo.FindProperty("viewportRect").objectReferenceValue = viewportRt;
        vpSo.FindProperty("contentRect").objectReferenceValue = contentRt;
        vpSo.FindProperty("centerButton").objectReferenceValue = centerButton;
        vpSo.FindProperty("minZoom").floatValue = 0.45f;
        vpSo.FindProperty("maxZoom").floatValue = 1.5f;
        var initZoomProp = vpSo.FindProperty("initialZoom");
        if (initZoomProp != null)
            initZoomProp.floatValue = 0.78f;
        vpSo.FindProperty("maxPanOffset").vector2Value = new Vector2(850f, 750f);
        vpSo.FindProperty("resetOnEnable").boolValue = true;
        vpSo.ApplyModifiedPropertiesWithoutUndo();

        var oldInspector = treePanelTransform.Find("NodeInspectorPanel");
        if (oldInspector != null)
            UnityEngine.Object.DestroyImmediate(oldInspector.gameObject);

        var oldClose = treePanelTransform.Find("CloseButton");
        if (oldClose != null)
            UnityEngine.Object.DestroyImmediate(oldClose.gameObject);

        var inspectorUI = BuildInspectorPanel(treePanelTransform, font, out var closeButton);

        var uiWindow = treePanel.GetComponent<UIWindow>();
        if (uiWindow != null)
        {
            var winSo = new SerializedObject(uiWindow);
            winSo.FindProperty("closeButton").objectReferenceValue = closeButton;
            winSo.ApplyModifiedPropertiesWithoutUndo();
        }

        var viewSo = new SerializedObject(treeView);
        viewSo.FindProperty("treeManager").objectReferenceValue = treeManager;
        viewSo.FindProperty("currencyManager").objectReferenceValue = currencyManager;
        viewSo.FindProperty("inspectorUI").objectReferenceValue = inspectorUI;
        viewSo.FindProperty("linesContainer").objectReferenceValue = existingLines;
        viewSo.FindProperty("nodesContainer").objectReferenceValue = existingNodes;
        viewSo.FindProperty("nodePrefab").objectReferenceValue = nodePrefab;
        viewSo.FindProperty("lineThickness").floatValue = 4f;
        viewSo.FindProperty("lineLockedColor").colorValue = new Color(0.22f, 0.23f, 0.3f, 0.65f);
        viewSo.FindProperty("lineAvailableColor").colorValue = new Color(0.55f, 0.56f, 0.65f, 0.85f);
        viewSo.FindProperty("flameBranchColor").colorValue = WarmAmber;
        viewSo.FindProperty("stealthBranchColor").colorValue = WarmAmber;
        viewSo.FindProperty("sensesBranchColor").colorValue = WarmAmber;
        viewSo.FindProperty("suppliesBranchColor").colorValue = WarmAmber;
        viewSo.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(treePanel);
    }

    private static UpgradeNodeInspectorUI BuildInspectorPanel(
        Transform parent,
        TMP_FontAsset font,
        out Button closeButton)
    {
        var panelRt = CreateRect("NodeInspectorPanel", parent);
        panelRt.anchorMin = new Vector2(1f, 0f);
        panelRt.anchorMax = new Vector2(1f, 1f);
        panelRt.pivot = new Vector2(1f, 0.5f);
        panelRt.offsetMin = new Vector2(-360f, 20f);
        panelRt.offsetMax = new Vector2(-20f, -20f);

        var outerImg = panelRt.gameObject.AddComponent<Image>();
        outerImg.color = StoneBorder;

        var innerRt = CreateRect("PanelBody", panelRt);
        Stretch(innerRt, 2f, 2f, 2f, 2f);
        var bodyImg = innerRt.gameObject.AddComponent<Image>();
        bodyImg.color = StonePanel;

        //шапка карточки: баланс валюты по центру и спокойная кнопка закрытия справа
        var headerRt = CreateRect("HeaderBar", innerRt);
        headerRt.anchorMin = new Vector2(0f, 1f);
        headerRt.anchorMax = new Vector2(1f, 1f);
        headerRt.pivot = new Vector2(0.5f, 1f);
        headerRt.anchoredPosition = Vector2.zero;
        headerRt.sizeDelta = new Vector2(0f, 56f);

        var balanceText = CreateText("BalanceText", headerRt, font, "Янтарь: 0", 16f, TextAlignmentOptions.Center, WarmAmber);
        Stretch(balanceText.rectTransform, 48f, 48f, 0f, 0f);

        closeButton = CreateStyledButton("CloseButton", headerRt, font, "×", StoneCard, out var closeLbl);
        closeLbl.fontSize = 22f;
        var closeRt = closeButton.GetComponent<RectTransform>();
        closeRt.anchorMin = new Vector2(1f, 0.5f);
        closeRt.anchorMax = new Vector2(1f, 0.5f);
        closeRt.pivot = new Vector2(1f, 0.5f);
        closeRt.anchoredPosition = new Vector2(-12f, 0f);
        closeRt.sizeDelta = new Vector2(34f, 34f);

        var headerLine = CreateRect("HeaderDivider", innerRt);
        headerLine.anchorMin = new Vector2(0f, 1f);
        headerLine.anchorMax = new Vector2(1f, 1f);
        headerLine.pivot = new Vector2(0.5f, 1f);
        headerLine.offsetMin = new Vector2(20f, -57f);
        headerLine.offsetMax = new Vector2(-20f, -56f);
        var headerLineImg = headerLine.gameObject.AddComponent<Image>();
        headerLineImg.color = new Color(StoneBorder.r, StoneBorder.g, StoneBorder.b, 0.55f);
        headerLineImg.raycastTarget = false;

        var emptyRt = CreateRect("EmptyState", innerRt);
        Stretch(emptyRt, 28f, 28f, 68f, 28f);
        var emptyText = CreateText(
            "HintText",
            emptyRt,
            font,
            "Выберите узел на схеме,\nчтобы посмотреть эффекты",
            16f,
            TextAlignmentOptions.Center,
            MutedSlate);
        Stretch(emptyText.rectTransform, 0f, 0f, 0f, 0f);

        var contentRt = CreateRect("Content", innerRt);
        Stretch(contentRt, 28f, 28f, 68f, 28f);
        var layout = contentRt.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var branchText = CreateText("BranchText", contentRt, font, "ПЛАМЯ", 12f, TextAlignmentOptions.Center, MutedSlate);
        branchText.characterSpacing = 4f;
        branchText.gameObject.AddComponent<LayoutElement>().preferredHeight = 18f;

        var titleText = CreateText("TitleText", contentRt, font, "Запас масла", 24f, TextAlignmentOptions.Center, WarmCream);
        titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 34f;

        var keystoneTag = CreateText("KeystoneTag", contentRt, font, "Ключевой узел", 13f, TextAlignmentOptions.Center, WarmAmber);
        keystoneTag.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

        var dividerWrap = CreateRect("DividerWrap", contentRt);
        dividerWrap.gameObject.AddComponent<LayoutElement>().preferredHeight = 2f;
        var dividerBar = CreateRect("DividerLine", dividerWrap);
        dividerBar.anchorMin = new Vector2(0.5f, 0.5f);
        dividerBar.anchorMax = new Vector2(0.5f, 0.5f);
        dividerBar.sizeDelta = new Vector2(140f, 1f);
        var dividerImg = dividerBar.gameObject.AddComponent<Image>();
        dividerImg.color = StoneBorder;
        dividerImg.raycastTarget = false;

        var iconRt = CreateRect("Icon", contentRt);
        var iconImg = iconRt.gameObject.AddComponent<Image>();
        iconImg.preserveAspect = true;
        iconImg.raycastTarget = false;
        iconRt.gameObject.AddComponent<LayoutElement>().preferredHeight = 52f;
        iconRt.gameObject.SetActive(false);

        var levelText = CreateText("LevelText", contentRt, font, "Уровень 0 / 3", 15f, TextAlignmentOptions.Center, MutedSlate);
        levelText.gameObject.AddComponent<LayoutElement>().preferredHeight = 22f;

        var descText = CreateText("DescriptionText", contentRt, font, "Описание узла", 15f, TextAlignmentOptions.Center, WarmCream);
        descText.lineSpacing = 6f;
        descText.gameObject.AddComponent<LayoutElement>().minHeight = 46f;

        var effectBoxRt = CreateRect("EffectBox", contentRt);
        var effectBoxBorder = effectBoxRt.gameObject.AddComponent<Image>();
        effectBoxBorder.color = new Color(StoneBorder.r, StoneBorder.g, StoneBorder.b, 0.65f);
        var effectBoxLe = effectBoxRt.gameObject.AddComponent<LayoutElement>();
        effectBoxLe.minHeight = 58f;
        var effectBoxLayout = effectBoxRt.gameObject.AddComponent<VerticalLayoutGroup>();
        effectBoxLayout.padding = new RectOffset(1, 1, 1, 1);
        effectBoxLayout.childControlWidth = true;
        effectBoxLayout.childControlHeight = true;
        effectBoxLayout.childForceExpandWidth = true;
        effectBoxLayout.childForceExpandHeight = true;

        var effectInnerRt = CreateRect("EffectInner", effectBoxRt);
        var effectInnerBg = effectInnerRt.gameObject.AddComponent<Image>();
        effectInnerBg.color = StoneInset;
        var effectInnerLayout = effectInnerRt.gameObject.AddComponent<VerticalLayoutGroup>();
        effectInnerLayout.padding = new RectOffset(12, 12, 12, 12);
        effectInnerLayout.childAlignment = TextAnchor.MiddleCenter;
        effectInnerLayout.childControlWidth = true;
        effectInnerLayout.childControlHeight = true;

        var effectsText = CreateText("EffectsText", effectInnerRt, font, "+5 ед.", 15f, TextAlignmentOptions.Center, WarmAmber);
        effectsText.lineSpacing = 4f;

        var costText = CreateText("CostText", contentRt, font, "20 Янтаря", 18f, TextAlignmentOptions.Center, WarmCream);
        costText.gameObject.AddComponent<LayoutElement>().preferredHeight = 26f;

        var statusText = CreateText("StatusText", contentRt, font, "Недостаточно ресурсов", 13f, TextAlignmentOptions.Center, MutedSlate);
        statusText.gameObject.AddComponent<LayoutElement>().preferredHeight = 20f;

        var upgradeButton = CreateStyledButton("UpgradeButton", contentRt, font, "Улучшить", new Color(0.66f, 0.5f, 0.24f, 1f), out var upgradeBtnLabel);
        upgradeBtnLabel.fontSize = 17f;
        upgradeButton.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
        var upgradeBtnBg = upgradeButton.targetGraphic as Image;

        var inspector = panelRt.gameObject.AddComponent<UpgradeNodeInspectorUI>();
        var so = new SerializedObject(inspector);
        so.FindProperty("contentRoot").objectReferenceValue = contentRt.gameObject;
        so.FindProperty("emptyStateRoot").objectReferenceValue = emptyRt.gameObject;
        so.FindProperty("iconImage").objectReferenceValue = iconImg;
        so.FindProperty("branchAccentImage").objectReferenceValue = dividerImg;
        so.FindProperty("balanceText").objectReferenceValue = balanceText;
        so.FindProperty("branchText").objectReferenceValue = branchText;
        so.FindProperty("titleText").objectReferenceValue = titleText;
        so.FindProperty("keystoneTag").objectReferenceValue = keystoneTag.gameObject;
        so.FindProperty("levelText").objectReferenceValue = levelText;
        so.FindProperty("descriptionText").objectReferenceValue = descText;
        so.FindProperty("effectsText").objectReferenceValue = effectsText;
        so.FindProperty("costText").objectReferenceValue = costText;
        so.FindProperty("statusText").objectReferenceValue = statusText;
        so.FindProperty("upgradeButton").objectReferenceValue = upgradeButton;
        so.FindProperty("upgradeButtonImage").objectReferenceValue = upgradeBtnBg;
        so.FindProperty("upgradeButtonLabel").objectReferenceValue = upgradeBtnLabel;
        so.ApplyModifiedPropertiesWithoutUndo();

        contentRt.gameObject.SetActive(false);
        return inspector;
    }

    private static void FixRunResultUIInScene()
    {
        var oldRunResult = UnityEngine.Object.FindFirstObjectByType<RunResultUI>(FindObjectsInactive.Include);
        if (oldRunResult == null)
            return;

        if (oldRunResult.gameObject.activeInHierarchy && oldRunResult.GetComponent<UIWindow>() == null)
        {
            RebuildRunResultPanel(oldRunResult);
            return;
        }

        GameObject targetHost = null;
        if (oldRunResult.transform.parent != null && oldRunResult.transform.parent.gameObject.activeInHierarchy)
            targetHost = oldRunResult.transform.parent.gameObject;

        if (targetHost == null)
        {
            var winMgr = UnityEngine.Object.FindFirstObjectByType<UIWindowManager>(FindObjectsInactive.Include);
            if (winMgr != null)
                targetHost = winMgr.gameObject;
        }

        if (targetHost == null || targetHost == oldRunResult.gameObject) return;

        var newRunResult = targetHost.GetComponent<RunResultUI>();
        if (newRunResult == null)
            newRunResult = targetHost.AddComponent<RunResultUI>();

        var src = new SerializedObject(oldRunResult);
        var dst = new SerializedObject(newRunResult);

        CopyProperty(src, dst, "loopManager");
        CopyProperty(src, dst, "windowManager");
        CopyProperty(src, dst, "resultWindowId");
        CopyProperty(src, dst, "accentImage");
        CopyProperty(src, dst, "titleText");
        CopyProperty(src, dst, "subtitleText");
        CopyProperty(src, dst, "statsText");
        CopyProperty(src, dst, "clearedColor");
        CopyProperty(src, dst, "extractedColor");
        CopyProperty(src, dst, "emergencyColor");
        CopyProperty(src, dst, "defeatColor");

        dst.ApplyModifiedPropertiesWithoutUndo();
        EditorUtility.SetDirty(targetHost);

        var oldObj = oldRunResult.gameObject;
        UnityEngine.Object.DestroyImmediate(oldRunResult);
        EditorUtility.SetDirty(oldObj);

        RebuildRunResultPanel(newRunResult);
    }

    private static void RebuildRunResultPanel(RunResultUI runResult)
    {
        if (runResult == null) return;

        UIWindow resultWindow = null;
        var allWindows = UnityEngine.Object.FindObjectsByType<UIWindow>(FindObjectsInactive.Include, FindObjectsSortMode.None);
        for (var i = 0; i < allWindows.Length; i++)
        {
            if (allWindows[i].WindowId == WindowId.RunResult)
            {
                resultWindow = allWindows[i];
                break;
            }
        }

        if (resultWindow == null) return;

        var font = ResolveFont();
        var panelRt = resultWindow.GetComponent<RectTransform>();
        Stretch(panelRt, 0f, 0f, 0f, 0f);

        var backdropImg = resultWindow.GetComponent<Image>();
        if (backdropImg != null)
        {
            backdropImg.sprite = null;
            backdropImg.color = new Color(0.03f, 0.035f, 0.055f, 0.72f);
        }

        for (var i = panelRt.childCount - 1; i >= 0; i--)
            UnityEngine.Object.DestroyImmediate(panelRt.GetChild(i).gameObject);

        var cardRt = CreateRect("Card", panelRt);
        CenterRect(cardRt);
        cardRt.sizeDelta = new Vector2(520f, 340f);
        var cardBorder = cardRt.gameObject.AddComponent<Image>();
        cardBorder.color = StoneBorder;

        var bodyRt = CreateRect("Body", cardRt);
        Stretch(bodyRt, 2f, 2f, 2f, 2f);
        var bodyImg = bodyRt.gameObject.AddComponent<Image>();
        bodyImg.color = StonePanel;

        var accentRt = CreateRect("AccentBar", bodyRt);
        accentRt.anchorMin = new Vector2(0f, 1f);
        accentRt.anchorMax = new Vector2(1f, 1f);
        accentRt.pivot = new Vector2(0.5f, 1f);
        accentRt.anchoredPosition = Vector2.zero;
        accentRt.sizeDelta = new Vector2(0f, 4f);
        var accentImg = accentRt.gameObject.AddComponent<Image>();
        accentImg.color = WarmAmber;
        accentImg.raycastTarget = false;

        var contentRt = CreateRect("Content", bodyRt);
        Stretch(contentRt, 32f, 32f, 28f, 28f);
        var layout = contentRt.gameObject.AddComponent<VerticalLayoutGroup>();
        layout.spacing = 14f;
        layout.childAlignment = TextAnchor.MiddleCenter;
        layout.childControlWidth = true;
        layout.childControlHeight = true;
        layout.childForceExpandWidth = true;
        layout.childForceExpandHeight = false;

        var titleText = CreateText("TitleText", contentRt, font, "ВЫЛАЗКА ЗАВЕРШЕНА", 28f, TextAlignmentOptions.Center, WarmCream);
        titleText.gameObject.AddComponent<LayoutElement>().preferredHeight = 40f;

        var subtitleText = CreateText("SubtitleText", contentRt, font, "Описание исхода", 16f, TextAlignmentOptions.Center, MutedSlate);
        subtitleText.gameObject.AddComponent<LayoutElement>().minHeight = 44f;

        var statsText = CreateText("StatsText", contentRt, font, "Янтарь: +0", 19f, TextAlignmentOptions.Center, WarmCream);
        statsText.lineSpacing = 6f;
        statsText.gameObject.AddComponent<LayoutElement>().minHeight = 84f;

        var btnWrap = CreateRect("ButtonWrap", contentRt);
        btnWrap.gameObject.AddComponent<LayoutElement>().preferredHeight = 44f;
        var continueBtn = CreateStyledButton("ContinueButton", btnWrap, font, "На Остров", StoneCard, out var btnLabel);
        btnLabel.fontSize = 17f;
        var btnRt = continueBtn.GetComponent<RectTransform>();
        CenterRect(btnRt);
        btnRt.sizeDelta = new Vector2(190f, 42f);

        var winSo = new SerializedObject(resultWindow);
        winSo.FindProperty("closeButton").objectReferenceValue = continueBtn;
        winSo.ApplyModifiedPropertiesWithoutUndo();

        var rrSo = new SerializedObject(runResult);
        rrSo.FindProperty("accentImage").objectReferenceValue = accentImg;
        rrSo.FindProperty("titleText").objectReferenceValue = titleText;
        rrSo.FindProperty("subtitleText").objectReferenceValue = subtitleText;
        rrSo.FindProperty("statsText").objectReferenceValue = statsText;
        rrSo.ApplyModifiedPropertiesWithoutUndo();

        EditorUtility.SetDirty(resultWindow.gameObject);
        EditorUtility.SetDirty(runResult.gameObject);
    }

    private static void FixHudAndOverlaysInScene()
    {
        var feedback = UnityEngine.Object.FindFirstObjectByType<DamageFeedbackUI>(FindObjectsInactive.Include);
        if (feedback != null)
        {
            var so = new SerializedObject(feedback);
            var overlayProp = so.FindProperty("overlayImage");
            var sixthProp = so.FindProperty("sixthSenseOverlayImage");

            var overlayImg = overlayProp.objectReferenceValue as Image;
            if (overlayImg != null)
            {
                //сам объект активен, но Image выключен до момента удара/низкого масла чтобы не мешать на Острове и в редакторе
                overlayImg.gameObject.SetActive(true);
                overlayImg.enabled = false;
                overlayImg.raycastTarget = false;
                EditorUtility.SetDirty(overlayImg.gameObject);
                EditorUtility.SetDirty(overlayImg);
            }

            if (sixthProp.objectReferenceValue != null && sixthProp.objectReferenceValue == overlayProp.objectReferenceValue)
            {
                sixthProp.objectReferenceValue = null;
                so.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(feedback);
            }
        }

        //поправляем нижний StatusText чтобы не обрезался и читался поверх скал
        var hudView = UnityEngine.Object.FindFirstObjectByType<GameHudView>(FindObjectsInactive.Include);
        if (hudView != null)
        {
            var duplicateOverlay = hudView.transform.Find("DamageOverlay (1)");
            if (duplicateOverlay != null)
            {
                UnityEngine.Object.DestroyImmediate(duplicateOverlay.gameObject);
                EditorUtility.SetDirty(hudView.gameObject);
            }

            var hudSo = new SerializedObject(hudView);
            var oilSlider = hudSo.FindProperty("oilSlider").objectReferenceValue as Slider;
            var nightmareOnlyProp = hudSo.FindProperty("nightmareOnlyRoot");
            if (nightmareOnlyProp.objectReferenceValue == null && oilSlider != null)
            {
                nightmareOnlyProp.objectReferenceValue = oilSlider.gameObject;
                hudSo.ApplyModifiedPropertiesWithoutUndo();
                EditorUtility.SetDirty(hudView);
            }
        }
    }

    private static void SetupEnemyPrefabs()
    {
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        var mat = ResolveUnlitSpriteMaterial();

        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentInChildren<NightmareEnemy>(true) == null) continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var enemy = root.GetComponentInChildren<NightmareEnemy>(true);
                if (enemy == null) continue;

                var so = new SerializedObject(enemy);
                var trailProp = so.FindProperty("trailEffect");
                if (trailProp.objectReferenceValue != null) continue;

                var existing = enemy.GetComponentInChildren<EnemyTrailEffect>(true);
                if (existing == null)
                {
                    var trailObj = new GameObject("Trail");
                    trailObj.transform.SetParent(enemy.transform, false);
                    trailObj.transform.localPosition = Vector3.zero;

                    var tr = trailObj.AddComponent<TrailRenderer>();
                    tr.time = 1.5f;
                    tr.minVertexDistance = 0.08f;
                    tr.startWidth = 0.36f;
                    tr.endWidth = 0.02f;
                    tr.material = mat;
                    tr.emitting = false;
                    tr.enabled = false;

                    var grad = new Gradient();
                    grad.SetKeys(
                        new[] { new GradientColorKey(new Color(0.75f, 0.45f, 1f), 0f), new GradientColorKey(new Color(0.45f, 0.2f, 0.85f), 1f) },
                        new[] { new GradientAlphaKey(0.75f, 0f), new GradientAlphaKey(0f, 1f) });
                    tr.colorGradient = grad;

                    var bodySr = so.FindProperty("bodyRenderer").objectReferenceValue as SpriteRenderer;
                    if (bodySr != null)
                    {
                        tr.sortingLayerID = bodySr.sortingLayerID;
                        tr.sortingOrder = bodySr.sortingOrder - 1;
                    }

                    existing = trailObj.AddComponent<EnemyTrailEffect>();
                    var effSo = new SerializedObject(existing);
                    effSo.FindProperty("trailRenderer").objectReferenceValue = tr;
                    effSo.ApplyModifiedPropertiesWithoutUndo();
                }

                trailProp.objectReferenceValue = existing;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    private static void SetupAmberPrefabs()
    {
        var guids = AssetDatabase.FindAssets("t:Prefab", new[] { "Assets" });
        var mat = ResolveUnlitSpriteMaterial();
        var knobSprite = AssetDatabase.GetBuiltinExtraResource<Sprite>("UI/Skin/Knob.psd");

        for (var i = 0; i < guids.Length; i++)
        {
            var path = AssetDatabase.GUIDToAssetPath(guids[i]);
            var asset = AssetDatabase.LoadAssetAtPath<GameObject>(path);
            if (asset == null || asset.GetComponentInChildren<AmberPickup>(true) == null) continue;

            var root = PrefabUtility.LoadPrefabContents(path);
            try
            {
                var pickup = root.GetComponentInChildren<AmberPickup>(true);
                if (pickup == null) continue;

                var so = new SerializedObject(pickup);
                var indProp = so.FindProperty("senseIndicator");
                if (indProp.objectReferenceValue != null) continue;

                var existing = pickup.GetComponentInChildren<AmberSenseIndicator>(true);
                if (existing == null)
                {
                    var glowObj = new GameObject("SenseGlow");
                    glowObj.transform.SetParent(pickup.transform, false);
                    glowObj.transform.localPosition = Vector3.zero;
                    glowObj.transform.localScale = Vector3.one * 1.6f;

                    var baseSr = pickup.GetComponentInChildren<SpriteRenderer>(true);
                    var glowSr = glowObj.AddComponent<SpriteRenderer>();
                    glowSr.sprite = knobSprite != null ? knobSprite : (baseSr != null ? baseSr.sprite : null);
                    glowSr.material = mat;
                    glowSr.color = new Color(1f, 0.82f, 0.28f, 0.85f);
                    glowSr.enabled = false;

                    if (baseSr != null)
                    {
                        glowSr.sortingLayerID = baseSr.sortingLayerID;
                        glowSr.sortingOrder = baseSr.sortingOrder + 1;
                    }

                    existing = glowObj.AddComponent<AmberSenseIndicator>();
                    var indSo = new SerializedObject(existing);
                    indSo.FindProperty("markerRenderer").objectReferenceValue = glowSr;
                    indSo.ApplyModifiedPropertiesWithoutUndo();
                }

                indProp.objectReferenceValue = existing;
                so.ApplyModifiedPropertiesWithoutUndo();
                PrefabUtility.SaveAsPrefabAsset(root, path);
            }
            finally
            {
                PrefabUtility.UnloadPrefabContents(root);
            }
        }
    }

    private static List<NodeDef> BuildNodeDefinitions()
    {
        return new List<NodeDef>
        {
            new NodeDef
            {
                Id = "11", FileName = "11_OilCapacity", Title = "Запас масла",
                Description = "Увеличивает максимальный объём колбы фонаря.",
                Branch = UpgradeBranchType.Flame, MaxLevel = 3, Costs = new[] { 20, 40, 70 },
                Radius = 160f, Angle = 45f,
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.MaxOil, Operation = StatModifierOperation.Additive, Values = new[] { 5f, 10f, 15f }, Suffix = " ед." }
                }
            },
            new NodeDef
            {
                Id = "12", FileName = "12_LongBurn", Title = "Дальний розжиг",
                Description = "Увеличивает дальность выжигания Чёрного Корня светом фонаря.",
                Branch = UpgradeBranchType.Flame, MaxLevel = 3, Costs = new[] { 30, 55, 90 },
                Radius = 320f, Angle = 25f, Requirements = new[] { ("11", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.RootBurnRange, Operation = StatModifierOperation.Percent, Values = new[] { 0.05f, 0.10f, 0.15f } }
                }
            },
            new NodeDef
            {
                Id = "13", FileName = "13_WickEconomy", Title = "Экономный фитиль",
                Description = "Снижает постоянный расход масла в Кошмаре.",
                Branch = UpgradeBranchType.Flame, MaxLevel = 3, Costs = new[] { 30, 55, 90 },
                Radius = 320f, Angle = 65f, Requirements = new[] { ("11", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.OilDrainReduction, Operation = StatModifierOperation.Percent, Values = new[] { 0.05f, 0.10f, 0.15f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "14", FileName = "14_SturdyFlask", Title = "Крепкая колба",
                Description = "Уменьшает потерю масла при получении удара от врагов.",
                Branch = UpgradeBranchType.Flame, MaxLevel = 3, Costs = new[] { 45, 80, 125 },
                Radius = 480f, Angle = 27f, Requirements = new[] { ("12", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.OilDamageReduction, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "15", FileName = "15_HotBeam", Title = "Жаркий луч",
                Description = "Повышает эффективность раздутия пламени: быстрее выжигает Корень и тратит меньше масла.",
                Branch = UpgradeBranchType.Flame, MaxLevel = 1, Costs = new[] { 90 },
                Radius = 480f, Angle = 63f, Requirements = new[] { ("13", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.RootBurnOilCost, Operation = StatModifierOperation.Percent, Values = new[] { 0.50f }, Label = "Эффективность раздутия" }
                }
            },
            new NodeDef
            {
                Id = "16", FileName = "16_LightPulse", Title = "Световой импульс",
                Description = "При погоне и запасе масла не выше 15% фонарь вспыхивает и оглушает врагов в круге света.",
                Branch = UpgradeBranchType.Flame, IsKeystone = true, MaxLevel = 1, Costs = new[] { 140 },
                Radius = 640f, Angle = 45f, Requirements = new[] { ("14", 1), ("15", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.LowOilPulseStunDuration, Operation = StatModifierOperation.OverrideOrFlag, Values = new[] { 2f }, Suffix = " сек." }
                }
            },
            new NodeDef
            {
                Id = "21", FileName = "21_SoftStep", Title = "Мягкая поступь",
                Description = "Снижает радиус шума от шагов персонажа.",
                Branch = UpgradeBranchType.Stealth, MaxLevel = 3, Costs = new[] { 20, 40, 70 },
                Radius = 160f, Angle = 135f,
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.StealthNoiseReduction, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "22", FileName = "22_LowProfile", Title = "Незаметность",
                Description = "Замедляет заполнение шкалы обнаружения у врагов.",
                Branch = UpgradeBranchType.Stealth, MaxLevel = 3, Costs = new[] { 30, 55, 90 },
                Radius = 320f, Angle = 115f, Requirements = new[] { ("21", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.EnemyDetectionRateReduction, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "23", FileName = "23_LightFeet", Title = "Лёгкие ноги",
                Description = "Увеличивает базовую скорость ходьбы и бега.",
                Branch = UpgradeBranchType.Stealth, MaxLevel = 3, Costs = new[] { 30, 55, 90 },
                Radius = 320f, Angle = 155f, Requirements = new[] { ("21", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.MoveSpeed, Operation = StatModifierOperation.Percent, Values = new[] { 0.03f, 0.06f, 0.10f } }
                }
            },
            new NodeDef
            {
                Id = "24", FileName = "24_SilentHideout", Title = "Тихое укрытие",
                Description = "Полностью убирает шум при входе в укрытие и выходе из него.",
                Branch = UpgradeBranchType.Stealth, MaxLevel = 1, Costs = new[] { 75 },
                Radius = 480f, Angle = 117f, Requirements = new[] { ("22", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.SilentHideout, Operation = StatModifierOperation.OverrideOrFlag, Values = new[] { 1f }, CustomDisplay = new[] { "Без шума" } }
                }
            },
            new NodeDef
            {
                Id = "25", FileName = "25_Evasion", Title = "Ускользание",
                Description = "Сокращает время, которое враги тратят на поиск потерянного игрока.",
                Branch = UpgradeBranchType.Stealth, MaxLevel = 3, Costs = new[] { 45, 80, 125 },
                Radius = 480f, Angle = 153f, Requirements = new[] { ("23", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.EnemySearchDurationReduction, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "26", FileName = "26_CatStep", Title = "Кошачий шаг",
                Description = "Ускоряет передвижение в приседе и дополнительно снижает его шум.",
                Branch = UpgradeBranchType.Stealth, IsKeystone = true, MaxLevel = 1, Costs = new[] { 140 },
                Radius = 640f, Angle = 135f, Requirements = new[] { ("24", 1), ("25", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.CrouchSpeedBonus, Operation = StatModifierOperation.Percent, Values = new[] { 0.20f } },
                    new ModifierDef { StatType = StatType.CrouchNoiseReduction, Operation = StatModifierOperation.Percent, Values = new[] { 0.25f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "31", FileName = "31_NightVision", Title = "Ночное зрение",
                Description = "Расширяет круг видимости фонаря во всех режимах.",
                Branch = UpgradeBranchType.Senses, MaxLevel = 3, Costs = new[] { 20, 40, 70 },
                Radius = 160f, Angle = 225f,
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.VisionRadiusBonus, Operation = StatModifierOperation.Percent, Values = new[] { 0.05f, 0.10f, 0.15f } }
                }
            },
            new NodeDef
            {
                Id = "32", FileName = "32_KeenHearing", Title = "Острый слух",
                Description = "Увеличивает дальность слышимости шагов врагов в темноте.",
                Branch = UpgradeBranchType.Senses, MaxLevel = 3, Costs = new[] { 30, 55, 90 },
                Radius = 320f, Angle = 205f, Requirements = new[] { ("31", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.EnemyFootstepHearingBonus, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f } }
                }
            },
            new NodeDef
            {
                Id = "33", FileName = "33_Afterimage", Title = "Остаточный образ",
                Description = "Движущиеся враги оставляют за собой слабый светящийся след.",
                Branch = UpgradeBranchType.Senses, MaxLevel = 3, Costs = new[] { 35, 65, 100 },
                Radius = 320f, Angle = 245f, Requirements = new[] { ("31", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.EnemyTrailDuration, Operation = StatModifierOperation.OverrideOrFlag, Values = new[] { 1f, 1.5f, 2f }, Suffix = " сек." }
                }
            },
            new NodeDef
            {
                Id = "34", FileName = "34_AmberSense", Title = "Янтарное чутьё",
                Description = "Подсвечивает сгустки янтаря чуть за пределами круга света фонаря.",
                Branch = UpgradeBranchType.Senses, MaxLevel = 3, Costs = new[] { 45, 80, 125 },
                Radius = 480f, Angle = 207f, Requirements = new[] { ("32", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.AmberSenseExtraRadius, Operation = StatModifierOperation.Additive, Values = new[] { 0.5f, 1f, 1.5f }, Suffix = " м" }
                }
            },
            new NodeDef
            {
                Id = "35", FileName = "35_HideoutMemory", Title = "Память укрытий",
                Description = "Подсвечивает ранее обнаруженные укрытия на расстоянии до 6 метров.",
                Branch = UpgradeBranchType.Senses, MaxLevel = 1, Costs = new[] { 80 },
                Radius = 480f, Angle = 243f, Requirements = new[] { ("33", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.HideoutMemoryRadius, Operation = StatModifierOperation.OverrideOrFlag, Values = new[] { 6f }, Suffix = " м" }
                }
            },
            new NodeDef
            {
                Id = "36", FileName = "36_SixthSense", Title = "Шестое чувство",
                Description = "Посылает тревожную красную волну по краям экрана в момент обнаружения врагом.",
                Branch = UpgradeBranchType.Senses, IsKeystone = true, MaxLevel = 1, Costs = new[] { 140 },
                Radius = 640f, Angle = 225f, Requirements = new[] { ("34", 1), ("35", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.SixthSense, Operation = StatModifierOperation.OverrideOrFlag, Values = new[] { 1f }, CustomDisplay = new[] { "Активно" } }
                }
            },
            new NodeDef
            {
                Id = "41", FileName = "41_RoomyBackpack", Title = "Вместительный рюкзак",
                Description = "Повышает ранг рюкзака и открывает дополнительные ряды клеток.",
                Branch = UpgradeBranchType.Supplies, MaxLevel = 3, Costs = new[] { 35, 70, 115 },
                Radius = 160f, Angle = 315f,
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.BackpackRank, Operation = StatModifierOperation.Additive, Values = new[] { 1f, 2f, 3f }, CustomDisplay = new[] { "33 клетки", "38 клеток", "43 клетки" } }
                }
            },
            new NodeDef
            {
                Id = "42", FileName = "42_GoodBargain", Title = "Выгодный торг",
                Description = "Даёт постоянную скидку на расходники и оптические модули в Магазине.",
                Branch = UpgradeBranchType.Supplies, MaxLevel = 1, Costs = new[] { 60 },
                Radius = 320f, Angle = 295f, Requirements = new[] { ("41", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.ShopDiscount, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f }, Negative = true }
                }
            },
            new NodeDef
            {
                Id = "43", FileName = "43_Collector", Title = "Сборщик",
                Description = "Увеличивает радиус магнитного подбора янтаря.",
                Branch = UpgradeBranchType.Supplies, MaxLevel = 3, Costs = new[] { 25, 50, 85 },
                Radius = 320f, Angle = 335f, Requirements = new[] { ("41", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.CollectRadius, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f } }
                }
            },
            new NodeDef
            {
                Id = "44", FileName = "44_DoubleBottom", Title = "Двойное дно",
                Description = "Сохраняет часть собранного янтаря даже при гибели в Кошмаре.",
                Branch = UpgradeBranchType.Supplies, MaxLevel = 3, Costs = new[] { 45, 80, 125 },
                Radius = 480f, Angle = 297f, Requirements = new[] { ("42", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.DeathAmberKeepRatio, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.15f, 0.20f } }
                }
            },
            new NodeDef
            {
                Id = "45", FileName = "45_Thrift", Title = "Бережливость",
                Description = "Увеличивает количество масла, восстанавливаемое флаконами с хотбара.",
                Branch = UpgradeBranchType.Supplies, MaxLevel = 3, Costs = new[] { 40, 75, 115 },
                Radius = 480f, Angle = 333f, Requirements = new[] { ("43", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.ConsumableOilRestoreBonus, Operation = StatModifierOperation.Percent, Values = new[] { 0.10f, 0.20f, 0.30f } }
                }
            },
            new NodeDef
            {
                Id = "46", FileName = "46_StormReserve", Title = "Штормовой запас",
                Description = "Первый использованный во время Шторма расходник не тратится.",
                Branch = UpgradeBranchType.Supplies, IsKeystone = true, MaxLevel = 1, Costs = new[] { 140 },
                Radius = 640f, Angle = 315f, Requirements = new[] { ("44", 1), ("45", 1) },
                Modifiers = new[]
                {
                    new ModifierDef { StatType = StatType.StormConsumableSaveCharges, Operation = StatModifierOperation.OverrideOrFlag, Values = new[] { 1f }, CustomDisplay = new[] { "1 раз за шторм" } }
                }
            }
        };
    }

    private static string GetBranchFolder(UpgradeBranchType branch)
    {
        return branch switch
        {
            UpgradeBranchType.Flame => "01_Flame",
            UpgradeBranchType.Stealth => "02_Stealth",
            UpgradeBranchType.Senses => "03_Senses",
            UpgradeBranchType.Supplies => "04_Supplies",
            _ => "Other"
        };
    }

    private static Material ResolveUnlitSpriteMaterial()
    {
        var builtin = AssetDatabase.GetBuiltinExtraResource<Material>("Sprites-Default.mat");
        if (builtin != null) return builtin;

        EnsureFolder(TreeRootPath);
        var path = $"{TreeRootPath}/Mat_UnlitEffect.mat";
        var mat = AssetDatabase.LoadAssetAtPath<Material>(path);
        if (mat != null) return mat;

        var shader = Shader.Find("Universal Render Pipeline/2D/Sprite-Unlit-Default") ?? Shader.Find("Sprites/Default");
        mat = new Material(shader);
        AssetDatabase.CreateAsset(mat, path);
        return mat;
    }

    private static TMP_FontAsset ResolveFont()
    {
        if (TMP_Settings.defaultFontAsset != null)
            return TMP_Settings.defaultFontAsset;

        var guids = AssetDatabase.FindAssets("t:TMP_FontAsset");
        if (guids.Length > 0)
            return AssetDatabase.LoadAssetAtPath<TMP_FontAsset>(AssetDatabase.GUIDToAssetPath(guids[0]));

        return null;
    }

    private static void EnsureFolder(string assetPath)
    {
        var parts = assetPath.Split('/');
        var current = parts[0];
        for (var i = 1; i < parts.Length; i++)
        {
            var next = $"{current}/{parts[i]}";
            if (!AssetDatabase.IsValidFolder(next))
                AssetDatabase.CreateFolder(current, parts[i]);
            current = next;
        }
    }

    private static RectTransform CreateRect(string name, Transform parent)
    {
        var obj = new GameObject(name, typeof(RectTransform));
        obj.layer = LayerMask.NameToLayer("UI");
        obj.transform.SetParent(parent, false);
        return obj.GetComponent<RectTransform>();
    }

    private static TextMeshProUGUI CreateText(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string content,
        float fontSize,
        TextAlignmentOptions alignment,
        Color color)
    {
        var rt = CreateRect(name, parent);
        var tmp = rt.gameObject.AddComponent<TextMeshProUGUI>();
        tmp.text = content;
        tmp.fontSize = fontSize;
        tmp.alignment = alignment;
        tmp.color = color;
        tmp.raycastTarget = false;
        tmp.textWrappingMode = TextWrappingModes.Normal;
        if (font != null)
            tmp.font = font;
        return tmp;
    }

    private static Button CreateStyledButton(
        string name,
        Transform parent,
        TMP_FontAsset font,
        string label,
        Color bgColor,
        out TMP_Text labelText)
    {
        var rt = CreateRect(name, parent);
        var borderImg = rt.gameObject.AddComponent<Image>();
        borderImg.color = StoneBorder;

        var innerRt = CreateRect("Fill", rt);
        Stretch(innerRt, 1f, 1f, 1f, 1f);
        var bgImg = innerRt.gameObject.AddComponent<Image>();
        bgImg.color = bgColor;

        var btn = rt.gameObject.AddComponent<Button>();
        btn.targetGraphic = bgImg;
        var nav = btn.navigation;
        nav.mode = Navigation.Mode.None;
        btn.navigation = nav;

        var colors = btn.colors;
        colors.normalColor = Color.white;
        colors.highlightedColor = new Color(1.08f, 1.08f, 1.08f, 1f);
        colors.pressedColor = new Color(0.88f, 0.88f, 0.88f, 1f);
        colors.disabledColor = Color.white;
        btn.colors = colors;

        labelText = CreateText("Label", innerRt, font, label, 15f, TextAlignmentOptions.Center, WarmCream);
        Stretch(labelText.rectTransform, 6f, 6f, 2f, 2f);
        return btn;
    }

    private static void Stretch(RectTransform rt, float left, float right, float top, float bottom)
    {
        rt.anchorMin = Vector2.zero;
        rt.anchorMax = Vector2.one;
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.offsetMin = new Vector2(left, bottom);
        rt.offsetMax = new Vector2(-right, -top);
        rt.localScale = Vector3.one;
    }

    private static void CenterRect(RectTransform rt)
    {
        rt.anchorMin = new Vector2(0.5f, 0.5f);
        rt.anchorMax = new Vector2(0.5f, 0.5f);
        rt.pivot = new Vector2(0.5f, 0.5f);
        rt.anchoredPosition = Vector2.zero;
        rt.localScale = Vector3.one;
    }

    private static Transform FindChildRecursive(Transform root, string targetName)
    {
        for (var i = 0; i < root.childCount; i++)
        {
            var child = root.GetChild(i);
            if (child.name == targetName) return child;

            var nested = FindChildRecursive(child, targetName);
            if (nested != null) return nested;
        }

        return null;
    }

    private static T GetOrAdd<T>(GameObject obj) where T : Component
    {
        var existing = obj.GetComponent<T>();
        return existing != null ? existing : obj.AddComponent<T>();
    }

    private static void CopyProperty(SerializedObject src, SerializedObject dst, string propName)
    {
        var s = src.FindProperty(propName);
        var d = dst.FindProperty(propName);
        if (s == null || d == null) return;

        switch (s.propertyType)
        {
            case SerializedPropertyType.ObjectReference:
                d.objectReferenceValue = s.objectReferenceValue;
                break;
            case SerializedPropertyType.Enum:
                d.enumValueIndex = s.enumValueIndex;
                break;
            case SerializedPropertyType.Color:
                d.colorValue = s.colorValue;
                break;
            case SerializedPropertyType.Integer:
                d.intValue = s.intValue;
                break;
            case SerializedPropertyType.Float:
                d.floatValue = s.floatValue;
                break;
            case SerializedPropertyType.Boolean:
                d.boolValue = s.boolValue;
                break;
            case SerializedPropertyType.String:
                d.stringValue = s.stringValue;
                break;
        }
    }
}