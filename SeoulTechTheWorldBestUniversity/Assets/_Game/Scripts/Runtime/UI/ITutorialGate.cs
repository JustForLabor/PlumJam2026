namespace Game.UI
{
    /// <summary>안내 확인 여부의 저장 계약. 화면 구현과 별개이며 MetaService가 제공한다.</summary>
    public interface ITutorialGate
    {
        bool ShouldShow { get; }
        void MarkSeen();
    }
}
