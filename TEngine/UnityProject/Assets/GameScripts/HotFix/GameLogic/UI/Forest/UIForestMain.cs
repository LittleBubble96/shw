using ForestMap;

namespace GameLogic
{
    [Window(UILayer.UI, location: "UIForestMain")]
    public sealed class UIForestMain : UIWindow
    {
        ForestHudView m_view;
        protected override void ScriptGenerator() => m_view = gameObject.GetComponent<ForestHudView>();
        protected override void OnRefresh() => m_view.Bind((ForestLevel)UserDatas[0]);
        protected override void OnClose()
        {
            if (m_view) m_view.Unbind();
            base.OnClose();
        }
    }
}
