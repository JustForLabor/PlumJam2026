namespace Game.Layout
{
    /// <summary>앵커가 대상을 영역에 맞추는 방식. 씬·프리팹에 숫자로 저장되므로 기존 숫자는 바꾸지 말고 새 값은 끝에만 추가한다.</summary>
    public enum AnchorFit
    {
        /// <summary>위치만 맞추고 크기는 그대로.</summary>
        KeepSize = 0,

        /// <summary>영역을 가로·세로 따로 꽉 채움(비율 무시).</summary>
        Stretch = 1,

        /// <summary>비율 유지, 영역 안에 전부 들어가게.</summary>
        Contain = 2,

        /// <summary>비율 유지, 영역을 빈틈없이 덮게(넘치는 부분은 잘림).</summary>
        Cover = 3
    }
}
