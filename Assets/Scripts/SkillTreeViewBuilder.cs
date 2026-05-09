using System;
using TMPro;
using UnityEngine;
using UnityEngine.UI;

public class SkillTreeViewBuilder
{
    private Transform gridParent;
    private GameObject[] nodeUIObjects;
    private SkillTreeNode[,] currentNodes;
    private SkillTreeNode selectedNode;
    private GameSceneUIStyler.SkillTreePanelRefs uiRefs;

    public SkillTreeViewBuilder(Transform gridParent)
    {
        this.gridParent = gridParent;
    }

    public void SetUIRefs(GameSceneUIStyler.SkillTreePanelRefs refs)
    {
        this.uiRefs = refs;
    }

    public void BuildGrid(int width, int height, SkillTreeNode[,] nodes, Action<SkillTreeNode> onNodeSelected)
    {
        currentNodes = nodes;
        selectedNode = null;
        if (nodeUIObjects != null) { foreach (var go in nodeUIObjects) { GameObject.Destroy(go); } }
        nodeUIObjects = new GameObject[width * height];

        if (uiRefs.nodePrefab == null)
        {
            Debug.LogError("Missing skill node prefab. Assign it in Skill Tree > Node Customization.");
            return;
        }

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                int idx = y * width + x;
                
                // --- ĐÃ FIX: Dập khuôn (Instantiate) từ Prefab bạn đã thiết kế ---
                GameObject go = GameObject.Instantiate(uiRefs.nodePrefab, gridParent);
                go.name = $"Node_{x}_{y}";
                
                // Lấy các component có sẵn trong khuôn của bạn
                Image img = go.GetComponent<Image>();
                Button btn = go.GetComponent<Button>();
                ItemSlotFrameVisual frameVisual = go.GetComponent<ItemSlotFrameVisual>();
                TextMeshProUGUI tmp = go.GetComponentInChildren<TextMeshProUGUI>();
                
                SkillTreeNode node = nodes[x, y];
                
                if (btn != null)
                {
                    ApplyButtonMotion(btn, false);
                    btn.onClick.RemoveAllListeners();
                    btn.onClick.AddListener(() => { onNodeSelected(node); });
                }

                ConfigureNodeTooltip(go, node);
                
                nodeUIObjects[idx] = go;

                // Chỉ thay đổi Text bên trong (nếu bạn có gắn TextMeshPro vào khuôn)
                if (node.Config != null && tmp != null)
                {
                    tmp.text = GetShortStatName(node.Config.statType);
                }
                else if (tmp != null)
                {
                    tmp.text = ""; 
                }

                frameVisual?.ApplySelectedState(false);
            }
        }
        RefreshNodes(0, 0, 0); 
    }

    public void RefreshNodes(int currentPoints, int currentGold, int upgradeCost)
    {
        if (currentNodes == null || nodeUIObjects == null) return;
        int width = currentNodes.GetLength(0);
        int height = currentNodes.GetLength(1);

        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                SkillTreeNode node = currentNodes[x, y];
                GameObject go = nodeUIObjects[y * width + x];
                if (go == null) continue;

                Image img = go.GetComponent<Image>();
                Button btn = go.GetComponent<Button>();
                ItemSlotFrameVisual frameVisual = go.GetComponent<ItemSlotFrameVisual>();
                bool hasCustomFrameForState = frameVisual != null && frameVisual.ApplySelectedState(node == selectedNode);
                bool isReachable = node.Config != null && IsAdjacentToUnlocked(node, width, height);
                frameVisual?.ApplySkillNodeReachabilityState(node.IsUnlocked, isReachable);

                // Nếu khuôn của bạn có component Image thì code mới đổi màu
                if (img != null && btn != null)
                {
                    if (node.IsUnlocked)
                    {
                        if (!hasCustomFrameForState) img.color = Color.yellow;
                        btn.interactable = false; 
                    }
                    else if (isReachable)
                    {
                        bool canAfford = (currentPoints > 0 && currentGold >= upgradeCost);
                        if (!hasCustomFrameForState) img.color = canAfford ? Color.green : Color.white;
                        btn.interactable = true; 
                    }
                    else
                    {
                        if (!hasCustomFrameForState) img.color = new Color(0.3f, 0.3f, 0.3f); 
                        btn.interactable = false; 
                    }

                }
            }
        }
    }

    public void SetSelectedNode(SkillTreeNode node)
    {
        selectedNode = node;
        RefreshNodeSelectionVisuals();
    }

    public void ClearSelection()
    {
        selectedNode = null;
        RefreshNodeSelectionVisuals();
    }

    private void RefreshNodeSelectionVisuals()
    {
        if (currentNodes == null || nodeUIObjects == null) return;

        int width = currentNodes.GetLength(0);
        int height = currentNodes.GetLength(1);
        for (int y = 0; y < height; y++)
        {
            for (int x = 0; x < width; x++)
            {
                GameObject go = nodeUIObjects[y * width + x];
                ItemSlotFrameVisual frameVisual = go != null ? go.GetComponent<ItemSlotFrameVisual>() : null;
                frameVisual?.ApplySelectedState(currentNodes[x, y] == selectedNode);
            }
        }
    }

    private bool IsAdjacentToUnlocked(SkillTreeNode node, int width, int height)
    {
        int x = node.X; int y = node.Y;
        if (x > 0 && currentNodes[x - 1, y].IsUnlocked) return true;
        if (x < width - 1 && currentNodes[x + 1, y].IsUnlocked) return true;
        if (y > 0 && currentNodes[x, y - 1].IsUnlocked) return true;
        if (y < height - 1 && currentNodes[x, y + 1].IsUnlocked) return true;
        return false;
    }

    private string GetShortStatName(StatUpgradeType stat)
    {
        return stat switch
        {
            StatUpgradeType.MaxHP => "HP",
            StatUpgradeType.Attack => "ATK",
            StatUpgradeType.Armor => "DEF",
            StatUpgradeType.ArmorPenetration => "PEN",
            StatUpgradeType.Speed => "SPD",
            StatUpgradeType.CritChance => "CRT%",
            StatUpgradeType.CritDamage => "CDMG",
            StatUpgradeType.DoubleAttackRate => "DBL%",
            StatUpgradeType.DodgeRate => "EVA%",
            StatUpgradeType.Accuracy => "ACC%",
            StatUpgradeType.EffectResistance => "RES%",
            _ => stat.ToString()
        };
    }

    public void HideDetailPanel()
    {
        if (uiRefs != null && uiRefs.detailGroup != null)
        {
            SetGroupVisible(uiRefs.detailGroup, false);
        }
    }

    public void ShowDetailPanel(SkillTreeNode node, int currentPoints, int goldCost, int currentGold, Action onUpgradeClicked)
    {
        if (uiRefs == null || uiRefs.detailGroup == null) return;

        SetGroupVisible(uiRefs.detailGroup, true);

        if (uiRefs.selectedNodeNameText != null)
        {
            uiRefs.selectedNodeNameText.text = $"Skill: {node.Config.statType}";
        }

        if (uiRefs.selectedNodeDescText != null)
        {
            string amtStr = FormatUpgradeAmount(node.Config);
            string goldColor = currentGold >= goldCost ? "#7A4A00" : "#7A0000";
            uiRefs.selectedNodeDescText.text = $"{amtStr} permanent\nCost: 1 SP + <color={goldColor}>{goldCost} Gold</color>";
        }

        ConfigureSelectedNodeTooltip(node, goldCost, currentGold);

        if (uiRefs.upgradeButton != null)
        {
            ApplyButtonMotion(uiRefs.upgradeButton, true);
            uiRefs.upgradeButton.onClick.RemoveAllListeners();
            uiRefs.upgradeButton.onClick.AddListener(() => onUpgradeClicked());
            
            bool canAfford = currentPoints > 0 && currentGold >= goldCost;
            uiRefs.upgradeButton.interactable = canAfford;
            
            var btnText = uiRefs.upgradeButton.GetComponentInChildren<TextMeshProUGUI>();
            if (btnText != null)
            {
                if (currentPoints <= 0) btnText.text = "Not Enough SP";
                else if (currentGold < goldCost) btnText.text = "Need Gold";
                else btnText.text = "Upgrade";
            }
        }
    }

    private string FormatUpgradeAmount(SkillNodeConfig config)
    {
        if (config.statType == StatUpgradeType.CritChance || 
            config.statType == StatUpgradeType.DoubleAttackRate || 
            config.statType == StatUpgradeType.DodgeRate || 
            config.statType == StatUpgradeType.Accuracy ||
            config.statType == StatUpgradeType.CritDamage ||
            config.statType == StatUpgradeType.EffectResistance) 
        {
            return $"+{Mathf.RoundToInt(config.amount * 100)}%";
        }

        return GameTextFormatter.FormatSignedWhole(config.amount);
    }

    private void ConfigureNodeTooltip(GameObject nodeObject, SkillTreeNode node)
    {
        if (nodeObject == null || node == null || node.Config == null) return;

        HoverTooltipTarget tooltip = nodeObject.GetComponent<HoverTooltipTarget>() ?? nodeObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() =>
        {
            UpgradeOption pseudoOption = new UpgradeOption
            {
                statType = node.Config.statType,
                amount = node.Config.amount
            };

            string title = UpgradeOptionMetadata.BuildDisplayName(pseudoOption);
            string body = $"{UpgradeOptionMetadata.BuildDescription(pseudoOption)}\n\n{GlossaryDatabase.GetStatTooltip(node.Config.statType).Body}";
            return new TooltipContent(title, body);
        });
    }

    private void ConfigureSelectedNodeTooltip(SkillTreeNode node, int goldCost, int currentGold)
    {
        if (node == null || node.Config == null) return;

        ConfigureNodeDetailTooltip(uiRefs.selectedNodeNameText, node, goldCost, currentGold);
        ConfigureNodeDetailTooltip(uiRefs.selectedNodeDescText, node, goldCost, currentGold);
    }

    private void ConfigureNodeDetailTooltip(Graphic target, SkillTreeNode node, int goldCost, int currentGold)
    {
        if (target == null || node == null || node.Config == null) return;

        target.raycastTarget = true;
        HoverTooltipTarget tooltip = target.gameObject.GetComponent<HoverTooltipTarget>() ?? target.gameObject.AddComponent<HoverTooltipTarget>();
        tooltip.SetResolver(() =>
        {
            UpgradeOption pseudoOption = new UpgradeOption
            {
                statType = node.Config.statType,
                amount = node.Config.amount
            };

            string title = UpgradeOptionMetadata.BuildDisplayName(pseudoOption);
            string body = $"{UpgradeOptionMetadata.BuildDescription(pseudoOption)}\n{GlossaryDatabase.GetStatTooltip(node.Config.statType).Body}\n\nCost: 1 SP + {goldCost} Gold\nGold: {currentGold}";
            return new TooltipContent(title, body);
        });
    }

    private void ApplyButtonMotion(Button button, bool allowColorTransition)
    {
        ButtonChildGraphicState.Ensure(button, !allowColorTransition);
    }

    private void SetGroupVisible(GameObject group, bool isVisible)
    {
        if (group == null) return;

        SmoothPanelMotion motion = group.GetComponent<SmoothPanelMotion>();
        if (motion != null)
        {
            if (isVisible) motion.Show();
            else motion.Hide();
            return;
        }

        group.SetActive(isVisible);
    }
}
