using System;

[Serializable]
public class SkillTreeNode
{
    // Tọa độ trên lưới
    public int X;
    public int Y;
    
    // Trạng thái đã được cộng điểm hay chưa
    public bool IsUnlocked;
    
    // Chứa thông tin chỉ số (Máu, ATK, Crit...)
    public SkillNodeConfig Config;
}