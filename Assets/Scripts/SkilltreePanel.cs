using System;
using System.Collections.Generic;
using UnityEngine;

public class SkilltreePanel
{
    private SkillTreeViewBuilder viewBuilder;
    private GameFlowView gameFlowView;
    private Action<UpgradeOption> applyUpgrade;
    private Action resetSkillUpgrades;
    private Action<string> updateUi;
    private Func<CharacterClassConfig> getCurrentClass;
    
    private Func<int> getCoins;
    private Func<int, bool> trySpendCoins;

    public int Points { get; private set; } = 0;
    
    private SkillTreeNode selectedNode;
    private SkillTreeNode[,] nodes;
    private int treeWidth;
    private int treeHeight;

    public SkilltreePanel(
        SkillTreeViewBuilder viewBuilder, GameFlowView gameFlowView, 
        Action<UpgradeOption> applyUpgrade, Action resetSkillUpgrades, 
        Action<string> updateUi, Func<CharacterClassConfig> getCurrentClass,
        Func<int> getCoins, Func<int, bool> trySpendCoins) 
    {
        this.viewBuilder = viewBuilder;
        this.gameFlowView = gameFlowView;
        this.applyUpgrade = applyUpgrade;
        this.resetSkillUpgrades = resetSkillUpgrades;
        this.updateUi = updateUi;
        this.getCurrentClass = getCurrentClass;
        this.getCoins = getCoins;
        this.trySpendCoins = trySpendCoins;
        
        this.viewBuilder.HideDetailPanel();
    }

    public void AddPoints(int a) 
    { 
        Points += a; 
        updateUi($"Gained {a} Skill Points!"); 
        UpdateInfoText();
        viewBuilder.RefreshNodes(Points, getCoins(), CalculateUpgradeCost());
    }

    // --- MỚI: Hàm đếm số lượng Node đã mở khóa (không tính Node Gốc) ---
    private int GetUnlockedNodeCount()
    {
        int count = 0;
        if (nodes != null) {
            foreach (var node in nodes) {
                if (node.IsUnlocked) count++;
            }
        }
        return Mathf.Max(0, count - 1); 
    }

    // Tính giá Mở khóa Node tiếp theo (50 -> 100 -> 150...)
    private int CalculateUpgradeCost()
    {
        int unlockedCount = GetUnlockedNodeCount();
        int baseCost = 50;
        int increment = 50; 
        return baseCost + (unlockedCount * increment);
    }

    // --- MỚI: Tính giá Tẩy điểm (75 vàng x Số Node đã mở) ---
    private int CalculateResetCost()
    {
        return GetUnlockedNodeCount() * 75;
    }
    
    // --- ĐÃ SỬA LẠI LOGIC TẨY ĐIỂM HOÀN TOÀN MỚI ---
    public void ResetSkills(Func<int, bool> spendCoins) 
    { 
        int unlockedCount = GetUnlockedNodeCount();

        // 1. Kiểm tra: Chưa nâng gì thì không cho reset
        if (unlockedCount == 0)
        {
            updateUi("<color=#7A4A00>You haven't upgraded any skills yet!</color>");
            return;
        }

        int resetCost = CalculateResetCost();

        // 2. Thu tiền Tẩy điểm
        if (spendCoins(resetCost)) 
        { 
            // Trả lại toàn bộ SP
            Points += unlockedCount; 
            
            // Xóa sạch chỉ số đã cộng vào Player (Bên Combat)
            resetSkillUpgrades(); 
            
            // Tắt trạng thái mở khóa của tất cả các Node (Chừa lại Node Gốc ở giữa)
            int centerX = treeWidth / 2;
            int centerY = treeHeight / 2;
            for (int x = 0; x < treeWidth; x++)
            {
                for (int y = 0; y < treeHeight; y++)
                {
                    if (x == centerX && y == centerY) continue; // Bỏ qua node Gốc
                    if (nodes[x, y] != null) nodes[x, y].IsUnlocked = false;
                }
            }

            selectedNode = null;
            viewBuilder.ClearSelection();
            viewBuilder.HideDetailPanel();
            
            updateUi($"Skills Reset! Refunded {unlockedCount} SP for {resetCost} Gold."); 
            
            // Cập nhật lại UI
            UpdateInfoText();
            viewBuilder.RefreshNodes(Points, getCoins(), CalculateUpgradeCost());
        } 
        else 
        {
            updateUi($"<color=#7A0000>Not enough Gold! Need {resetCost}G to reset.</color>");
        }
    }

    public void Reset(int width, int height)
    {
        treeWidth = width;
        treeHeight = height;
        nodes = new SkillTreeNode[width, height];
        selectedNode = null;
        viewBuilder.ClearSelection();
        viewBuilder.HideDetailPanel();

        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                nodes[x, y] = new SkillTreeNode { X = x, Y = y, IsUnlocked = false, Config = null };
            }
        }
        
        int centerX = width / 2;
        int centerY = height / 2;
        nodes[centerX, centerY].IsUnlocked = true; 

        CharacterClassConfig cls = getCurrentClass();
        if (cls != null && cls.skillTreeConfig != null && cls.skillTreeConfig.Length > 0)
        {
            for (int r = 1; r <= Mathf.Max(width, height); r++)
            {
                for (int dx = -r; dx <= r; dx++)
                {
                    for (int dy = -r; dy <= r; dy++)
                    {
                        if (Mathf.Abs(dx) == r || Mathf.Abs(dy) == r)
                        {
                            int cx = centerX + dx;
                            int cy = centerY + dy;
                            if (cx >= 0 && cx < width && cy >= 0 && cy < height)
                            {
                                nodes[cx, cy].Config = RollRandomSkillNode(cls.skillTreeConfig);
                            }
                        }
                    }
                }
            }
        }

        viewBuilder.BuildGrid(width, height, nodes, OnNodeSelected);
        UpdateInfoText();
    }

    private SkillNodeConfig RollRandomSkillNode(SkillNodeConfig[] pool)
    {
        if (pool == null || pool.Length == 0) return null;
        int totalWeight = 0;
        foreach (var node in pool) totalWeight += node.weight;
        int randomVal = UnityEngine.Random.Range(0, totalWeight);
        int currentWeight = 0;
        foreach (var node in pool)
        {
            currentWeight += node.weight;
            if (randomVal <= currentWeight) return node;
        }
        return pool[0]; 
    }

    private void OnNodeSelected(SkillTreeNode node)
    {
        if (node == null || node.Config == null || node.IsUnlocked) return;
        if (IsAdjacentToUnlocked(node))
        {
            selectedNode = node;
            viewBuilder.SetSelectedNode(selectedNode);
            int cost = CalculateUpgradeCost();
            viewBuilder.ShowDetailPanel(node, Points, cost, getCoins(), OnUpgradeButtonClicked);
        }
    }

    private void OnUpgradeButtonClicked()
    {
        if (selectedNode == null || Points <= 0) return;

        int cost = CalculateUpgradeCost();

        if (getCoins() < cost)
        {
            updateUi("<color=#7A0000>Not enough Gold!</color>");
            return;
        }

        if (trySpendCoins(cost))
        {
            Points--;
            selectedNode.IsUnlocked = true;
            
            UpgradeOption opt = new UpgradeOption { statType = selectedNode.Config.statType, amount = selectedNode.Config.amount };
            UpgradeOptionMetadata.Decorate(opt);
            applyUpgrade(opt);
            
            updateUi($"Skill Unlocked: {opt.displayName} {UpgradeOptionMetadata.FormatAmount(opt)} (-{cost} Gold)");
            
            selectedNode = null; 
            viewBuilder.ClearSelection();
            viewBuilder.HideDetailPanel(); 
            
            UpdateInfoText();
            viewBuilder.RefreshNodes(Points, getCoins(), CalculateUpgradeCost());
        }
    }

    private bool IsAdjacentToUnlocked(SkillTreeNode node)
    {
        int x = node.X; int y = node.Y;
        if (x > 0 && nodes[x - 1, y].IsUnlocked) return true;
        if (x < treeWidth - 1 && nodes[x + 1, y].IsUnlocked) return true;
        if (y > 0 && nodes[x, y - 1].IsUnlocked) return true;
        if (y < treeHeight - 1 && nodes[x, y + 1].IsUnlocked) return true;
        return false;
    }

    public void Open()
    {
        gameFlowView.ShowSkillTree();
        selectedNode = null;
        viewBuilder.ClearSelection();
        viewBuilder.HideDetailPanel();
        UpdateInfoText();
        viewBuilder.RefreshNodes(Points, getCoins(), CalculateUpgradeCost());
    }
    
    public void Close() { gameFlowView.HideSkillTree(); }
    
    // --- ĐÃ CẬP NHẬT: Hiển thị thêm chi phí Tẩy điểm trên Bảng thông tin ---
    private void UpdateInfoText() 
    { 
        int nextCost = CalculateUpgradeCost();
        int resetCost = CalculateResetCost();
        
        // Đã thêm chữ màu xanh lá thông báo cách nhận SP
        gameFlowView.SetSkillTreeInfo($"Available SP: {Points} <color=#0B5D1E>(Earn 1 SP every 5 Levels)</color>\nNext Node: <color=#7A4A00>{nextCost}G</color> | Reset Skills: <color=#7A0000>{resetCost}G</color>");
    }

    public List<SaveManager.SavedSkillNode> GetSavedData()
    {
        var list = new List<SaveManager.SavedSkillNode>();
        if (nodes == null) return list;
        
        for (int x = 0; x < treeWidth; x++)
        {
            for (int y = 0; y < treeHeight; y++)
            {
                var n = nodes[x, y];
                var s = new SaveManager.SavedSkillNode { x = x, y = y, isUnlocked = n.IsUnlocked, hasConfig = n.Config != null };
                if (n.Config != null)
                {
                    s.statType = n.Config.statType;
                    s.amount = n.Config.amount;
                }
                list.Add(s);
            }
        }
        return list;
    }

    public void LoadSavedData(List<SaveManager.SavedSkillNode> savedTree, int width, int height, int savedPoints)
    {
        treeWidth = width; 
        treeHeight = height;
        Points = savedPoints;
        selectedNode = null;
        viewBuilder.ClearSelection();
        
        resetSkillUpgrades(); 
        viewBuilder.HideDetailPanel();

        if (savedTree == null || savedTree.Count == 0) {
            Reset(width, height);
            return;
        }

        nodes = new SkillTreeNode[width, height];
        for (int x = 0; x < width; x++)
        {
            for (int y = 0; y < height; y++)
            {
                nodes[x, y] = new SkillTreeNode { X = x, Y = y, IsUnlocked = false, Config = null };
            }
        }

        foreach (var s in savedTree)
        {
            if (s.x >= 0 && s.x < width && s.y >= 0 && s.y < height)
            {
                nodes[s.x, s.y].IsUnlocked = s.isUnlocked;
                if (s.hasConfig)
                {
                    nodes[s.x, s.y].Config = new SkillNodeConfig { statType = s.statType, amount = s.amount };
                    if (s.isUnlocked)
                    {
                        applyUpgrade(new UpgradeOption { statType = s.statType, amount = s.amount });
                    }
                }
            }
        }

        viewBuilder.BuildGrid(width, height, nodes, OnNodeSelected);
        UpdateInfoText();
    }
}
