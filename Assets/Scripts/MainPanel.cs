using System.Collections.Generic;

public class MainPanel
{
    private readonly GameFlowView gameFlowView;
    private GameState previousStateBeforeSkillTree = GameState.Combat;

    public MainPanel(GameFlowView gameFlowView)
    {
        this.gameFlowView = gameFlowView;
        CurrentState = GameState.MainMenu;
    }

    public GameState CurrentState { get; private set; }

    public bool IsCombatPaused => CurrentState == GameState.LevelUpChoice || CurrentState == GameState.SkillTree;

    public void EnterMenu()
    {
        CurrentState = GameState.MainMenu;
        gameFlowView.ShowMenu();
    }

    public void ShowCombat()
    {
        CurrentState = GameState.Combat;
        gameFlowView.ShowCombat();
    }

    public void ShowUpgradeChoices(IReadOnlyList<UpgradeOption> upgrades)
    {
        CurrentState = GameState.LevelUpChoice;
        gameFlowView.ShowUpgradeChoices(upgrades);
    }

    public void ShowChoicePanel(string title, string body, IReadOnlyList<ChoicePanelOption> choices)
    {
        CurrentState = GameState.LevelUpChoice;
        gameFlowView.ShowChoicePanel(title, body, choices);
    }

    public void CompleteUpgradeChoice()
    {
        gameFlowView.HidePopup();
        CurrentState = GameState.Combat;
    }

    public void OpenSkillTree()
    {
        previousStateBeforeSkillTree = CurrentState;
        CurrentState = GameState.SkillTree;
        gameFlowView.ShowSkillTree();
    }

    public void CloseSkillTree()
    {
        gameFlowView.HideSkillTree();
        CurrentState = previousStateBeforeSkillTree == GameState.LevelUpChoice
            ? GameState.LevelUpChoice
            : GameState.Combat;
    }
}
